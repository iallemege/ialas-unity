using System.Collections.Generic;
using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Analog 6-DoF aero on a Rigidbody. Unity PhysX integrates EOM.
    /// +de / +Cm nose-up. +da / +Cl right roll (negative ωz).
    /// Body: Z forward, X right, Y up.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FixedWingCraft : MonoBehaviour
    {
        public AnalogId analog = AnalogId.G39;
        public AirframeKind kind = AirframeKind.Gripen;
        public float S = 30f;
        public float span = 8.4f;
        public float length = 14.1f;
        public float takeoffSpeed = 70f;
        [Range(0f, 1f)]
        public float sweep;
        [Range(0f, 1f)]
        public float flap;
        [Range(0f, 1f)]
        public float duct;
        public bool gearDown = true;
        public float throttle;
        public float maxThrust = 90000f;

        public float LastAlpha;
        public float LastBeta;
        public float LastCL;
        public float LastCD;
        public float LastVt;
        public float LastNz;
        public string LastSrc = "";
        public bool Wow;

        private Rigidbody _rb;
        private GearContact _gear;
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>(8);
        private float _c;
        private float _aLag;
        private float _aPrev;
        private bool _haveAPrev;
        private bool _stalled;
        private bool _airborne;
        private float _airMix;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = true;
            _rb.drag = 0f;
            _rb.angularDrag = 0f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _gear = GetComponent<GearContact>();
            _c = S / Mathf.Max(span, 1f);
            Collect();
        }

        private void OnEnable()
        {
            FwFcs.Reset();
        }

        private void FixedUpdate()
        {
            Tick();
        }

        private void Collect()
        {
            _bodies.Clear();
            Rigidbody[] all = GetComponentsInChildren<Rigidbody>(true);
            int i;
            for (i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !all[i].isKinematic)
                    _bodies.Add(all[i]);
            }
            if (_bodies.Count == 0 && _rb != null)
                _bodies.Add(_rb);
        }

        private void Tick()
        {
            if (_rb == null)
                return;
            Transform xf = transform;
            AirState air = Atmosphere.Sample(xf.position);
            float rho = air.Density > 0.2f ? air.Density : 1.225f;
            float mass;
            float Ixx;
            float Iyy;
            float Izz;
            Vector3 cg;
            MassBalance.Compute(_bodies, xf, span, length, out mass, out Ixx, out Iyy, out Izz, out cg);
            AnalogBook book = AnalogCatalog.Book(analog);
            TakeoffPolar.Refresh(mass, S, rho, takeoffSpeed, kind, book, sweep);

            Vector3 vRel = _rb.velocity - air.Wind;
            float V = vRel.magnitude;
            LastVt = V;
            Wow = _gear != null && _gear.Wow;
            float ralt = xf.position.y;
            if (_gear != null)
                ralt = _gear.RadarAlt;

            Vector3 fwd = xf.forward;
            Vector3 up = xf.up;
            Vector3 right = xf.right;
            float u = Vector3.Dot(vRel, fwd);
            float v = Vector3.Dot(vRel, right);
            float w = Vector3.Dot(vRel, up);
            float alpha = 0f;
            float beta = 0f;
            if (V > 1f)
            {
                alpha = Mathf.Atan2(-w, Mathf.Max(u, 4f));
                beta = Mathf.Asin(Mathf.Clamp(v / V, -0.95f, 0.95f));
            }
            if (AnalogCatalog.UsesHover(kind) && V < 22f)
            {
                float aw = Mathf.Clamp01((V - 8f) / 14f);
                alpha *= aw;
                beta *= aw;
            }

            float aSound = air.SoundSpeed > 50f ? air.SoundSpeed : 340f;
            float mach = V / aSound;
            float dt = Time.fixedDeltaTime;
            if (dt < 0.001f)
                dt = 0.02f;
            float tau = Mathf.Clamp(1.4f * _c / (2f * Mathf.Max(V, 8f)), 0.03f, 0.10f);
            _aLag = Mathf.Lerp(_aLag, alpha, 1f - Mathf.Exp(-dt / tau));
            float adot = 0f;
            if (_haveAPrev)
                adot = (alpha - _aPrev) / dt;
            _aPrev = alpha;
            _haveAPrev = true;
            adot = Mathf.Clamp(adot, -1.2f, 1.2f);

            float aDeg = alpha * Mathf.Rad2Deg;
            LastAlpha = aDeg;
            LastBeta = beta * Mathf.Rad2Deg;
            float stall = AnalogBook.LerpStall(book, sweep);
            if (PlantTune.SkipStall(kind, V, duct))
                _stalled = false;
            else
            {
                if (!_stalled && Mathf.Abs(aDeg) > stall)
                    _stalled = true;
                if (_stalled && Mathf.Abs(aDeg) < stall - 3.2f)
                    _stalled = false;
            }

            Vector3 wLoc = xf.InverseTransformDirection(_rb.angularVelocity);
            CraftInput inp = CraftInput.Current;
            float stickP = inp != null ? inp.Pitch : 0f;
            float stickR = inp != null ? inp.Roll : 0f;
            float stickY = inp != null ? inp.Yaw : 0f;
            if (inp != null)
            {
                throttle = inp.Throttle;
                if (inp.GearToggle)
                    gearDown = !gearDown;
                flap = inp.Flap;
            }

            float hover;
            float wingMix;
            PlantTune.HoverMix(kind, V, duct, out hover, out wingMix);
            FwFcs.Law(kind, wLoc, stickP, stickR, stickY, V, ralt, gearDown, Wow,
                hover, aDeg, LastBeta, throttle);
            float dgCmd = gearDown ? 1f : 0f;
            float sbCmd = inp != null ? inp.Brake : 0f;
            FwFcs.Step(FwFcs.DeCmd, FwFcs.DaCmd, FwFcs.DrCmd, dgCmd, sbCmd, dt);

            float p = wLoc.z;
            float qRate = wLoc.x;
            float r = wLoc.y;
            float Vrate = V;
            if (AnalogCatalog.UsesHover(kind) && Vrate < 22f)
                Vrate = 22f;
            if (Vrate < 8f)
                Vrate = 8f;
            float phat = p * span / (2f * Vrate);
            float qhat = -qRate * _c / (2f * Vrate);
            float rhat = r * span / (2f * Vrate);
            float ahat = adot * _c / (2f * Vrate);

            StepAirborne(Wow, ralt, V, dt);

            float CL;
            float CD;
            float CY;
            float Clat;
            float Cm;
            float Cn;
            float CDi;
            float CLa;
            float ge;
            AeroBuildup.Run(
                book, _aLag, beta, mach, aDeg, _stalled,
                phat, qhat, rhat, ahat,
                FwFcs.De, FwFcs.Da, FwFcs.Dr, FwFcs.Dg, FwFcs.Sb,
                sweep, flap, duct, ralt, span, TakeoffPolar.CLshift,
                out CL, out CD, out CY, out Clat, out Cm, out Cn,
                out CDi, out CLa, out ge);
            PlantTune.Aero(kind, _aLag, beta, mach, aDeg, _stalled,
                FwFcs.De, FwFcs.Da, FwFcs.Dr, FwFcs.Dg, FwFcs.Sb,
                phat, qhat, rhat, duct, V, throttle,
                ref CL, ref CD, ref CY, ref Clat, ref Cm, ref Cn);

            float upright = Vector3.Dot(up, Vector3.up);
            if (upright < 0.15f)
            {
                float inv = Mathf.Clamp01(-upright);
                float cl0 = book != null ? book.CL0 : 0.16f;
                CL -= (TakeoffPolar.CLshift + cl0) * inv;
            }
            float stallDump = book != null ? book.StallDeg : 18f;
            if (!AnalogCatalog.UsesHover(kind) && Mathf.Abs(aDeg) > stallDump)
            {
                float dump = 1f - Mathf.Clamp01((Mathf.Abs(aDeg) - stallDump) / 10f);
                if (dump < 0.10f)
                    dump = 0.10f;
                CL *= dump;
                Cm -= 0.04f * Mathf.Sign(aDeg);
            }

            float qbar = 0.5f * rho * V * V;
            float scale = AeroSettings.ForceScale;
            if (scale < 0.3f)
                scale = 0.3f;
            if (scale > 1.6f)
                scale = 1.6f;
            float L = qbar * S * CL * scale;
            float D = qbar * S * CD * scale;
            float Y = qbar * S * CY * scale;
            Vector3 F = WindForce(vRel, right, up, L, D, Y);
            if (float.IsNaN(F.x))
                return;

            float Lm = qbar * S * span * Clat * scale;
            float Mm = qbar * S * _c * Cm * scale;
            float Nm = qbar * S * span * Cn * scale;

            float fadeStart = book != null ? book.FadeStart : PlantTune.FadeStart(kind);
            if (Mathf.Abs(aDeg) > fadeStart && !AnalogCatalog.UsesHover(kind))
            {
                float fade = 1f - Mathf.Clamp01((Mathf.Abs(aDeg) - fadeStart) / 12f);
                if (fade < 0.12f)
                    fade = 0.12f;
                L *= fade;
                F = WindForce(vRel, right, up, L, D, Y);
            }

            if (AnalogCatalog.UsesHover(kind))
            {
                L *= wingMix;
                D = D + 0.5f * rho * V * V * S * (kind == AirframeKind.Aew ? 0.28f : 0.20f) * hover;
                Y *= wingMix;
                F = WindForce(vRel, right, up, L, D, Y);
                Lm *= wingMix;
                Mm *= Mathf.Lerp(0.35f, 1f, wingMix);
                Nm *= wingMix;
                if (V < 18f)
                {
                    float vf = Mathf.Clamp01((V - 8f) / 10f);
                    Lm *= vf;
                    Mm *= vf;
                    Nm *= vf;
                }
            }

            float accMag = F.magnitude / mass;
            if (accMag > 18f * 9.81f)
                F *= (18f * 9.81f) / accMag;

            Vector3 angAcc = right * (-Mm / Iyy) + up * (Nm / Izz) + fwd * (-Lm / Ixx);
            float thrustN = Mathf.Clamp01(throttle) * maxThrust;
            angAcc += PlantTune.ExtraAng(kind, fwd, right, up, p, qRate, r, hover,
                Ixx, Iyy, Izz, length, span, V, thrustN, FwFcs.RawP, FwFcs.RawR, FwFcs.RawY,
                throttle, aDeg);
            float aMax = mass > 20000f ? 3.5f : 6f;
            if (kind == AirframeKind.Gripen)
                aMax = 12f;
            if (angAcc.sqrMagnitude > aMax * aMax)
                angAcc *= aMax / angAcc.magnitude;

            bool apply = _airborne || V > 8f || AnalogCatalog.UsesHover(kind);
            if (apply)
            {
                _rb.AddForceAtPosition(F, cg, ForceMode.Force);
                _rb.AddForce(fwd * thrustN, ForceMode.Force);
                ApplyAng(angAcc);
            }

            LastCL = CL;
            LastCD = CD;
            LastNz = Vector3.Dot(F / mass, up) / 9.81f + 1f;
            LastSrc = AnalogCatalog.Code(analog);
            if (kind == AirframeKind.Gripen && thrustN > 800f)
                LastSrc = LastSrc + "/tvc";
        }

        private void StepAirborne(bool wow, float ralt, float V, float dt)
        {
            if (wow && V < 48f && ralt < 6f)
            {
                _airborne = false;
                _airMix = 0f;
            }
            else if (!wow && (ralt > 6f || V > 48f))
            {
                _airborne = true;
                _airMix = 1f;
            }
            else if (!wow)
                _airMix = Mathf.MoveTowards(_airMix, 1f, dt * 0.8f);
        }

        private void ApplyAng(Vector3 angAcc)
        {
            int i;
            for (i = 0; i < _bodies.Count; i++)
            {
                Rigidbody rb = _bodies[i];
                if (rb == null)
                    continue;
                rb.WakeUp();
                rb.AddTorque(angAcc, ForceMode.Acceleration);
            }
        }

        private static Vector3 WindForce(Vector3 vRel, Vector3 right, Vector3 up, float L, float D, float Y)
        {
            float v2 = vRel.sqrMagnitude;
            Vector3 vhat = v2 > 1e-6f ? vRel / Mathf.Sqrt(v2) : Vector3.forward;
            Vector3 liftDir = Vector3.Cross(vRel, right);
            if (liftDir.sqrMagnitude < 1e-6f)
                liftDir = up;
            liftDir.Normalize();
            Vector3 sideDir = Vector3.Cross(liftDir, vhat);
            if (sideDir.sqrMagnitude < 1e-6f)
                sideDir = right;
            sideDir.Normalize();
            return liftDir * L - vhat * D + sideDir * Y;
        }
    }
}
