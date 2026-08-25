using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Assist SAS. Stick always comes through.
    /// Stick: +pitch = aft = nose-up; +roll = right; +yaw = right pedal.
    /// </summary>
    public static class FwFcs
    {
        public static float De;
        public static float Da;
        public static float Dr;
        public static float Dg;
        public static float Sb;
        public static float DeCmd;
        public static float DaCmd;
        public static float DrCmd;
        public static float RawP;
        public static float RawR;
        public static float RawY;

        private const float Tau = 0.035f;
        private const float RatePri = 8.5f;
        private const float RateSec = 1.6f;

        private static float _trim;
        private static float _daO;
        private static float _drO;
        private static bool _onPad;

        public static void Reset()
        {
            De = 0f;
            Da = 0f;
            Dr = 0f;
            Dg = 0f;
            Sb = 0f;
            DeCmd = 0f;
            DaCmd = 0f;
            DrCmd = 0f;
            RawP = 0f;
            RawR = 0f;
            RawY = 0f;
            _onPad = false;
            ClearTrim();
        }

        public static void ClearTrim()
        {
            _trim = 0f;
            _daO = 0f;
            _drO = 0f;
        }

        public static void Law(
            AirframeKind kind,
            Vector3 wLocal,
            float stickP, float stickR, float stickY,
            float V, float ralt, bool gearDown, bool wow,
            float hover, float aDeg, float bDeg, float power)
        {
            RawP = Mathf.Clamp(stickP, -1f, 1f);
            RawR = Mathf.Clamp(stickR, -1f, 1f);
            RawY = Mathf.Clamp(stickY, -1f, 1f);

            float dt = Time.fixedDeltaTime;
            if (dt < 0.001f)
                dt = 0.02f;

            float wx = wLocal.x;
            float wy = wLocal.y;
            float wz = wLocal.z;
            float qAero = -wx;
            float rollRate = -wz;

            float de;
            float da;
            float dr;
            bool onPad = ralt < 3.2f && (gearDown || wow);
            if (onPad)
            {
                _onPad = true;
                de = RawP;
                da = RawR;
                dr = RawY;
                if (V > TakeoffPolar.Vto * 0.88f && RawP > -0.08f)
                    de = Mathf.Max(de, 0.16f);
            }
            else if (kind == AirframeKind.Stovl && hover > 0.50f)
            {
                if (_onPad)
                {
                    ClearTrim();
                    _onPad = false;
                }
                de = RawP * 0.55f + 0.70f * Clamp(RawP * 0.38f - wx, 0.35f);
                da = 0.60f * RawR + 0.35f * Clamp(RawR * 1.35f - rollRate, 0.30f);
                dr = 0.55f * RawY + 0.45f * Clamp(RawY * 0.42f - wy, 0.30f);
            }
            else if (kind == AirframeKind.Aew && hover > 0.50f)
            {
                if (_onPad)
                {
                    ClearTrim();
                    _onPad = false;
                }
                de = RawP * 0.50f + 0.65f * Clamp(RawP * 0.28f - wx, 0.35f);
                da = 0.55f * RawR + 0.35f * Clamp(RawR * 0.95f - rollRate, 0.30f);
                dr = 0.52f * RawY + 0.45f * Clamp(RawY * 0.32f - wy, 0.30f);
            }
            else
            {
                if (_onPad)
                {
                    ClearTrim();
                    _onPad = false;
                }
                Assist(kind, V, aDeg, bDeg, qAero, rollRate, wy, power, dt,
                    out de, out da, out dr);
            }

            de = Mathf.Clamp(de, -1f, 1f);
            da = Mathf.Clamp(da, -1f, 1f);
            dr = Mathf.Clamp(dr, -1f, 1f);
            _daO = Mathf.Lerp(_daO, da, 1f - Mathf.Exp(-dt / 0.035f));
            _drO = Mathf.Lerp(_drO, dr, 1f - Mathf.Exp(-dt / 0.035f));
            DeCmd = de;
            DaCmd = _daO;
            DrCmd = _drO;
        }

        public static void Step(float deCmd, float daCmd, float drCmd, float dgCmd, float sbCmd, float dt)
        {
            if (dt < 0.001f)
                dt = 0.02f;
            De = Follow(De, Mathf.Clamp(deCmd, -1f, 1f), dt, RatePri);
            Da = Follow(Da, Mathf.Clamp(daCmd, -1f, 1f), dt, RatePri);
            Dr = Follow(Dr, Mathf.Clamp(drCmd, -1f, 1f), dt, RatePri);
            Dg = Follow(Dg, Mathf.Clamp01(dgCmd), dt, RateSec);
            Sb = Follow(Sb, Mathf.Clamp01(sbCmd), dt, RateSec);
        }

        private static void Assist(
            AirframeKind kind,
            float V, float aDeg, float bDeg,
            float qAero, float rollRate, float wy, float power, float dt,
            out float de, out float da, out float dr)
        {
            float qMax;
            float pMax;
            float rMax;
            Rates(kind, V, out qMax, out pMax, out rMax);

            bool stickY = Mathf.Abs(RawY) > 0.12f;
            float qTgt = RawP * qMax;
            float aLim = PlantTune.AlphaLim(kind);
            if (aDeg > aLim && qTgt > 0f)
                qTgt *= 1f - 0.35f * Mathf.Clamp01((aDeg - aLim) / 10f);
            if (aDeg < -20f && qTgt < 0f)
                qTgt *= 1f - 0.35f * Mathf.Clamp01((-20f - aDeg) / 10f);

            de = RawP * 0.96f + Mathf.Clamp(-0.28f * (qAero - qTgt), -0.12f, 0.12f);
            _trim = Mathf.Lerp(_trim, 0f, 4f * dt);

            da = RawR * 0.94f + Mathf.Clamp(-0.32f * (rollRate - RawR * pMax), -0.14f, 0.14f);
            dr = RawY * 0.92f + Mathf.Clamp(-0.28f * (wy - RawY * rMax), -0.12f, 0.12f);
            if (!stickY)
                dr += Mathf.Clamp(0.014f * bDeg, -0.12f, 0.12f);
            if (kind == AirframeKind.Prop && power > 0.35f && !stickY)
                dr += -0.06f * power;
        }

        private static void Rates(AirframeKind kind, float V, out float qMax, out float pMax, out float rMax)
        {
            float spd = Mathf.Clamp01((V - 50f) / 180f);
            qMax = Mathf.Lerp(0.72f, 0.36f, spd);
            pMax = Mathf.Lerp(2.2f, 1.40f, spd);
            rMax = Mathf.Lerp(0.55f, 0.32f, spd);
            if (kind == AirframeKind.Prop)
            {
                qMax = Mathf.Lerp(0.55f, 0.28f, spd);
                pMax = Mathf.Lerp(1.9f, 1.20f, spd);
                rMax = Mathf.Lerp(0.42f, 0.26f, spd);
            }
            else if (kind == AirframeKind.Gripen)
            {
                qMax = Mathf.Lerp(0.85f, 0.40f, spd);
                pMax = Mathf.Lerp(3.6f, 2.40f, spd);
                rMax = Mathf.Lerp(0.62f, 0.36f, spd);
            }
            else if (kind == AirframeKind.Flanker)
            {
                qMax = Mathf.Lerp(0.80f, 0.38f, spd);
                pMax = Mathf.Lerp(1.9f, 1.20f, spd);
                rMax = Mathf.Lerp(0.58f, 0.34f, spd);
            }
            else if (kind == AirframeKind.Aew)
            {
                qMax = Mathf.Lerp(0.38f, 0.20f, spd);
                pMax = Mathf.Lerp(1.00f, 0.60f, spd);
                rMax = Mathf.Lerp(0.34f, 0.22f, spd);
            }
            else if (kind == AirframeKind.Wing)
            {
                qMax = Mathf.Lerp(0.28f, 0.14f, spd);
                pMax = Mathf.Lerp(0.72f, 0.40f, spd);
                rMax = Mathf.Lerp(0.24f, 0.14f, spd);
            }
            else if (kind == AirframeKind.Warthog)
            {
                qMax = Mathf.Lerp(0.42f, 0.22f, spd);
                pMax = Mathf.Lerp(1.20f, 0.72f, spd);
                rMax = Mathf.Lerp(0.36f, 0.22f, spd);
            }
            else if (kind == AirframeKind.Bone)
            {
                qMax = Mathf.Lerp(0.32f, 0.16f, spd);
                pMax = Mathf.Lerp(0.85f, 0.48f, spd);
                rMax = Mathf.Lerp(0.28f, 0.16f, spd);
            }
        }

        private static float Clamp(float e, float max)
        {
            if (e > max)
                return max;
            if (e < -max)
                return -max;
            return e;
        }

        private static float Follow(float cur, float cmd, float dt, float rate)
        {
            float max = rate * dt;
            float stepped = cur + Mathf.Clamp(cmd - cur, -max, max);
            float a = 1f - Mathf.Exp(-dt / Tau);
            return stepped + (cmd - stepped) * a;
        }
    }
}
