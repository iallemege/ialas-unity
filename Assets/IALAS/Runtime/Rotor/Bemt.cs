using UnityEngine;

namespace IALAS
{
    public struct BemtOut
    {
        public Vector3 Force;
        public Vector3 Torque;
        public float ShaftTorque;
        public float Thrust;
        public float Vi;
        public float Mu;
        public float Vrs;
        public float TipMach;
        public float AlphaMax;
        public float GroundEffect;
        public float ReverseFrac;
    }

    public class InflowState
    {
        public float Vi;
        public float ViAero;
        public float ViLong;
        public float ViLat;
        public float AlphaLag;
    }

    /// <summary>
    /// Rotor geometry + swash. Disk normal is transform.up.
    /// </summary>
    public struct RotorGeom
    {
        public Transform Xf;
        public int Blades;
        public float Radius;
        public float HubRadius;
        public float Area;
        public float Omega;
        public int Direction;
        public float SwashCol;
        public float SwashPitch;
        public float SwashRoll;
        public float ColTravel;
        public float CycTravel;
        public float Washout;
        public float PhaseLagDeg;
        public float LiftNumber;
        public float StallAngle;
        public float DragBase;
        public float DragExp;
        public int StripRadial;
        public float RadarAlt;
    }

    /// <summary>
    /// Uniform-momentum + Glauert linear inflow, multi-element blade.
    /// Not a certified FAM: no flap-hinge DOF, no free wake, no blade elasticity.
    /// </summary>
    public static class Bemt
    {
        public static BemtOut Solve(
            RotorGeom g,
            AirState air,
            InflowState inflow,
            Vector3 velBody,
            float dt)
        {
            BemtOut o = default(BemtOut);
            if (g.Xf == null || inflow == null)
                return o;

            int nR = Mathf.Clamp(AeroSettings.Radial, 6, 24);
            int nA = Mathf.Clamp(AeroSettings.Azimuth, 6, 24);

            int blades = g.Blades;
            if (blades < 2)
                blades = 2;

            float R = Mathf.Max(g.Radius, 1f);
            float r0 = Mathf.Clamp(g.HubRadius, 0.05f * R, 0.35f * R);
            float omega = g.Omega;
            if (Mathf.Abs(omega) < 0.5f)
                return o;

            float dir = g.Direction >= 0 ? 1f : -1f;
            float area = g.Area;
            if (area < 1f)
                area = Mathf.PI * R * R;

            float sigma = Mathf.Max(air.Sigma, 0.08f);
            float scale = AeroSettings.ForceScale;
            int vanillaRadial = g.StripRadial > 0 ? g.StripRadial : 3;
            float strip = (float)vanillaRadial / (float)nR;

            Transform xf = g.Xf;
            Vector3 diskN = xf.up;
            Vector3 fwd = xf.forward;
            Vector3 right = xf.right;

            float vx = Vector3.Dot(velBody, fwd);
            float vy = Vector3.Dot(velBody, right);
            float vz = Vector3.Dot(velBody, diskN);
            float vh = Mathf.Sqrt(vx * vx + vy * vy);
            float vTip = Mathf.Abs(omega) * R;
            o.Mu = vh / Mathf.Max(vTip, 1f);
            o.TipMach = vTip / Mathf.Max(air.SoundSpeed, 50f);

            float theta0Deg = g.SwashCol * g.ColTravel;
            float a1Deg = g.SwashPitch * g.CycTravel;
            float b1Deg = g.SwashRoll * g.CycTravel;
            float washout = g.Washout;
            float lag = g.PhaseLagDeg * Mathf.Deg2Rad;

            float alt = Mathf.Max(g.RadarAlt, 0.2f);
            float ge = GroundEffect(R, alt);
            o.GroundEffect = ge;

            float vrs = VortexRing(vh, -vz, inflow.Vi, 4f);
            o.Vrs = vrs;

            float clA = Mathf.Max(g.LiftNumber, 0.0001f);
            float stall = Mathf.Max(g.StallAngle, 6f);
            float drag0 = Mathf.Max(g.DragBase, 0.00001f);
            float dragExp = g.DragExp;

            Vector3 force = Vector3.zero;
            Vector3 torque = Vector3.zero;
            float qShaft = 0f;
            float thrust = 0f;
            float aMax = 0f;
            float revHits = 0f;
            float revN = 0f;
            float dr = (R - r0) / nR;
            float dpsi = (Mathf.PI * 2f) / nA;
            float tauA = 0.035f;
            BladeFlow.Begin(nR, R, blades, air.Temperature);

            int ia;
            for (ia = 0; ia < nA; ia++)
            {
                float psi = ia * dpsi + lag;
                float cpsi = Mathf.Cos(psi);
                float spsi = Mathf.Sin(psi);
                float viPsi = inflow.ViAero * (1f + inflow.ViLong * 0.35f * cpsi + inflow.ViLat * 0.35f * spsi);
                viPsi *= (1f - 0.35f * vrs);

                int ir;
                for (ir = 0; ir < nR; ir++)
                {
                    float r = r0 + (ir + 0.5f) * dr;
                    float x = r / R;
                    float Fpr = Prandtl(blades, 1f - x, Mathf.Abs(omega), viPsi, R);

                    float ut = dir * omega * r + vx * spsi - vy * cpsi;
                    float upVel = vz - viPsi;
                    float u = Mathf.Sqrt(ut * ut + upVel * upVel);
                    if (u < 1f)
                        continue;

                    float thetaDeg = theta0Deg - washout * (1f - x) + a1Deg * cpsi + b1Deg * spsi;
                    float phiDeg = Mathf.Atan2(upVel, ut) * Mathf.Rad2Deg;
                    if (ut < 0f)
                    {
                        revHits += 1f;
                        phiDeg = Mathf.Atan2(upVel, -ut) * Mathf.Rad2Deg;
                        thetaDeg = -thetaDeg;
                    }
                    revN += 1f;

                    float alphaDeg = thetaDeg - phiDeg;
                    inflow.AlphaLag = Mathf.Lerp(inflow.AlphaLag, alphaDeg, 1f - Mathf.Exp(-dt / tauA));
                    float alphaUse = alphaDeg;
                    if (Mathf.Abs(alphaDeg) > stall * 0.65f)
                        alphaUse = Mathf.Lerp(inflow.AlphaLag, alphaDeg, 0.35f);

                    float absA = Mathf.Abs(alphaUse);
                    if (absA > aMax)
                        aMax = absA;

                    float mach = u / Mathf.Max(air.SoundSpeed, 50f);
                    float beta = 1f;
                    if (mach < 0.92f)
                        beta = 1f / Mathf.Sqrt(Mathf.Max(1f - mach * mach, 0.12f));
                    else
                        beta = 2.4f;

                    float cl = clA * alphaUse * beta;
                    if (absA > stall)
                    {
                        float over = (absA - stall) * 0.1f;
                        float stalled = 2f * Mathf.Sin(alphaUse * Mathf.Deg2Rad) * clA * stall;
                        cl = Mathf.SmoothStep(cl, stalled, Mathf.Clamp01(over));
                    }
                    if (mach > 0.88f && absA > stall * 0.7f)
                        cl *= Mathf.Lerp(1f, 0.45f, Mathf.Clamp01((mach - 0.88f) / 0.15f));

                    float cd = drag0 + dragExp * (1f - Mathf.Cos(2f * alphaUse * Mathf.Deg2Rad));
                    if (mach > 0.85f)
                        cd += (mach - 0.85f) * 0.08f;
                    if (ut < 0f)
                        cd *= 1.35f;

                    float qSigma = sigma * u * u;
                    float dL = cl * qSigma * strip * Fpr * ge;
                    float dD = cd * qSigma * strip;
                    Vector3 tHat = (right * cpsi + fwd * spsi) * dir;
                    if (tHat.sqrMagnitude < 1e-6f)
                        tHat = right;
                    tHat.Normalize();
                    Vector3 pHat = Vector3.Cross(tHat, diskN);
                    if (pHat.sqrMagnitude < 1e-6f)
                        pHat = diskN;
                    pHat.Normalize();

                    Vector3 dF = pHat * dL - tHat * dD * Mathf.Sign(ut == 0f ? 1f : ut);
                    dF *= blades / (float)nA;
                    force += dF;
                    Vector3 arm = right * (r * cpsi) + fwd * (r * spsi);
                    Vector3 dQ = Vector3.Cross(arm, dF);
                    torque += dQ;
                    qShaft += Vector3.Dot(dQ, diskN);
                    thrust += Vector3.Dot(dF, diskN);
                    BladeFlow.Add(ir, x, alphaUse, thetaDeg, phiDeg, cl, cd, mach, ut, upVel, u, cpsi, air.Density);
                }
            }

            o.AlphaMax = aMax;
            o.ReverseFrac = revN > 0f ? revHits / revN : 0f;
            o.Force = force * scale;
            o.Torque = torque * scale;
            o.ShaftTorque = qShaft * scale;
            o.Thrust = thrust * scale;

            float v = Mathf.Sqrt(vh * vh + (vz - inflow.Vi) * (vz - inflow.Vi));
            float rhoMom = Mathf.Max(air.Density, 0.15f);
            float mdot = 2f * rhoMom * area * Mathf.Max(v, 0.5f);
            float viEq = 0f;
            if (mdot > 1f)
                viEq = o.Thrust / mdot;
            float tau = Mathf.Max(AeroSettings.InflowLag, 0.04f);
            inflow.Vi = Mathf.Lerp(inflow.Vi, viEq, 1f - Mathf.Exp(-dt / tau));
            float ddVanilla = o.Thrust * 0.04f / Mathf.Max(area * (1f + vh * 0.1f), 1f);
            inflow.ViAero = Mathf.Lerp(inflow.ViAero, ddVanilla, 1f - Mathf.Exp(-dt / 0.12f));
            float mu = Mathf.Max(o.Mu, 0.05f);
            float kx = Mathf.Clamp(15f * mu / (mu + Mathf.Abs(inflow.Vi) / Mathf.Max(vTip, 1f) + 0.1f), 0f, 1.6f);
            inflow.ViLong = Mathf.Lerp(inflow.ViLong, kx, 1f - Mathf.Exp(-dt / tau));
            inflow.ViLat = Mathf.Lerp(inflow.ViLat, 0.4f * KySign(vy, vx) * mu, 1f - Mathf.Exp(-dt / tau));
            o.Vi = inflow.Vi;
            BladeFlow.Finish(o, air, omega, R, area, vz);
            return o;
        }

        private static float KySign(float vy, float vx)
        {
            float h = Mathf.Sqrt(vx * vx + vy * vy);
            if (h < 0.2f)
                return 0f;
            return vy / h;
        }

        private static float GroundEffect(float R, float z)
        {
            float h = Mathf.Max(z, 0.15f * R);
            float t = R / (4f * h);
            float den = 1f - t * t;
            if (den < 0.72f)
                den = 0.72f;
            float ge = 1f / den;
            if (ge > 1.4f)
                return 1.4f;
            return ge;
        }

        private static float VortexRing(float vh, float descent, float vi, float threshold)
        {
            float trig = threshold > 0.1f ? threshold : 4f;
            if (descent < 0.5f)
                return 0f;
            float edge = Mathf.Clamp01((descent - 0.4f * Mathf.Max(vi, 1f)) / Mathf.Max(trig, 1f));
            float escape = Mathf.Clamp01(1f - vh / 12f);
            return edge * escape;
        }

        private static float Prandtl(int b, float gap, float omega, float vi, float R)
        {
            float g = Mathf.Max(gap, 0.001f);
            float f = 0.5f * b * g / Mathf.Max(Mathf.Abs(vi) / Mathf.Max(omega * R, 1f) + 0.03f, 0.02f);
            float F = (2f / Mathf.PI) * Mathf.Acos(Mathf.Clamp(Mathf.Exp(-f), -1f, 1f));
            if (F < 0.15f)
                return 0.15f;
            return F;
        }
    }
}
