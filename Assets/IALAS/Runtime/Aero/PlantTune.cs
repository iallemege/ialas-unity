using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Analog-specific extras only. Polar / Cma / laterals live in AnalogBook.
    /// </summary>
    public static class PlantTune
    {
        public static float StallDeg(AirframeKind k)
        {
            AnalogBook b = AnalogTables.Get(AnalogCatalog.IdOf(k));
            return b != null ? b.StallDeg : 18f;
        }

        public static float AlphaLim(AirframeKind k)
        {
            AnalogBook b = AnalogTables.Get(AnalogCatalog.IdOf(k));
            return b != null ? b.AlphaLim : 16f;
        }

        public static float FadeStart(AirframeKind k)
        {
            AnalogBook b = AnalogTables.Get(AnalogCatalog.IdOf(k));
            return b != null ? b.FadeStart : 22f;
        }

        public static bool SkipStall(AirframeKind k, float V, float duct)
        {
            if (!AnalogCatalog.UsesHover(k))
                return false;
            return duct > 0.45f || V < 40f;
        }

        public static void HoverMix(AirframeKind k, float V, float duct, out float hover, out float wingMix)
        {
            hover = 0f;
            wingMix = 1f;
            if (!AnalogCatalog.UsesHover(k))
                return;
            hover = Mathf.Clamp01(duct);
            if (k == AirframeKind.Aew)
                wingMix = (1f - hover) * Mathf.Clamp01((V - 32f) / 60f);
            else
                wingMix = (1f - hover) * Mathf.Clamp01((V - 28f) / 55f);
            if (wingMix < 0f)
                wingMix = 0f;
        }

        public static void Aero(
            AirframeKind kind,
            float aUse, float beta, float mach, float aDeg, bool stalled,
            float de, float da, float dr, float dg, float sb,
            float phat, float qhat, float rhat,
            float duct, float tas, float power,
            ref float CL, ref float CD, ref float CY,
            ref float Cl, ref float Cm, ref float Cn)
        {
            if (kind == AirframeKind.Prop)
                PropWash(aUse, aDeg, de, tas, power, ref CL, ref CD, ref Cm, ref Cn);
            else if (kind == AirframeKind.Gripen)
            {
                Vortex(aDeg, 7f, 26f, 0.38f, 0.04f, stalled, 1.48f, ref CL, ref CD, ref Cm);
                Cl += 0.10f * da;
            }
            else if (kind == AirframeKind.Flanker)
                Vortex(aDeg, 6f, 24f, 0.44f, 0.03f, stalled, 1.55f, ref CL, ref CD, ref Cm);
            else if (kind == AirframeKind.Aew)
                CD += 0.050f * Mathf.Clamp01(duct);
            else if (kind == AirframeKind.Stovl)
                CD += 0.020f * Mathf.Clamp01(duct);
        }

        public static Vector3 ExtraAng(
            AirframeKind kind,
            Vector3 fbwFwd, Vector3 fbwRight, Vector3 fbwUp,
            float p, float qRate, float r,
            float hover,
            float Ixx, float Iyy, float Izz,
            float length, float span, float V,
            float thrust, float stickP, float stickR, float stickY,
            float power, float alphaDeg)
        {
            Vector3 extra = Vector3.zero;
            if (kind == AirframeKind.Prop)
            {
                extra += fbwFwd * (-1.6f * p);
                extra += fbwUp * (-0.22f * power * (0.4f + Mathf.Abs(alphaDeg) * 0.03f));
            }
            if (kind == AirframeKind.Jet)
                extra += fbwFwd * (-1.8f * p);
            if (kind == AirframeKind.Bone)
                extra += fbwFwd * (-1.4f * p);
            if (kind == AirframeKind.Gripen)
            {
                extra += Tvc(fbwFwd, fbwRight, fbwUp, Ixx, Iyy, Izz, length, span, V,
                    thrust, stickP, stickR, stickY);
                extra += fbwFwd * (-0.55f * p);
            }
            if (kind == AirframeKind.Flanker)
                extra += fbwFwd * (-1.2f * p);
            if (kind == AirframeKind.Warthog)
                extra += fbwFwd * (-2.0f * p);
            if (kind == AirframeKind.Wing)
            {
                extra += fbwUp * (-1.6f * r);
                extra += fbwFwd * (-1.2f * p);
            }
            if (AnalogCatalog.UsesHover(kind) && hover > 0.20f && V > 10f)
            {
                float damp = kind == AirframeKind.Aew ? 1.4f : 1.2f;
                extra -= (fbwRight * qRate + fbwUp * r + fbwFwd * p)
                    * (damp * hover);
            }
            return extra;
        }

        private static void PropWash(
            float aUse, float aDeg, float de, float tas, float power,
            ref float CL, ref float CD, ref float Cm, ref float Cn)
        {
            float wash = Mathf.Clamp01(power) * Mathf.Clamp01((42f - tas) / 36f);
            CL += 0.22f * wash;
            CD += 0.035f * wash;
            Cm += 0.06f * de * wash;
            Cn += -0.045f * power * aUse;
            if (aDeg > 12f)
                CD += 0.04f * (aDeg - 12f) / 10f;
        }

        private static void Vortex(
            float aDeg, float a0, float aPeak, float clAdd, float cmAdd,
            bool stalled, float clMax,
            ref float CL, ref float CD, ref float Cm)
        {
            float vortex = 0f;
            if (aDeg > a0 && aDeg < aPeak + 4f)
                vortex = Mathf.Clamp01((aDeg - a0) / 11f)
                    * (1f - Mathf.Clamp01((aDeg - aPeak) / 6f));
            CL += clAdd * vortex;
            CD += 0.030f * vortex;
            Cm += cmAdd * vortex;
            if (CL > clMax)
                CL = clMax;
            if (stalled)
                CL *= 0.90f;
        }

        private static Vector3 Tvc(
            Vector3 fbwFwd, Vector3 fbwRight, Vector3 fbwUp,
            float Ixx, float Iyy, float Izz,
            float length, float span, float V,
            float thrust, float stickP, float stickR, float stickY)
        {
            float T = thrust;
            if (T < 200f)
                return Vector3.zero;
            float fade = 1f - Mathf.Clamp01((V - 240f) / 90f);
            if (fade < 0.05f)
                return Vector3.zero;
            float lever = 0.32f * length;
            if (lever < 2.4f)
                lever = 2.4f;
            float np = stickP * 0.24f;
            float ny = stickY * 0.20f;
            float nr = stickR * 0.14f;
            if (Iyy < 400f)
                Iyy = 400f;
            if (Izz < 400f)
                Izz = 400f;
            if (Ixx < 400f)
                Ixx = 400f;
            return (fbwRight * (-T * np * lever / Iyy)
                + fbwUp * (T * ny * lever / Izz)
                + fbwFwd * (-T * nr * 0.16f * span / Ixx)) * fade;
        }
    }
}
