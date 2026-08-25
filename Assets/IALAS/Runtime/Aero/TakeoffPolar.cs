using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// CL shift so the analog polar lifts at Vto in a slightly
    /// negative gear attitude.
    /// </summary>
    public static class TakeoffPolar
    {
        public static float Vto = 70f;
        public static float CLreq = 0.55f;
        public static float CL0 = 0.52f;
        public static float CLshift = 0f;

        public static void Refresh(
            float mass, float S, float rho, float vto,
            AirframeKind kind, AnalogBook book, float sweep)
        {
            Vto = vto;
            if (Vto < 38f)
                Vto = 38f;
            if (Vto > 140f)
                Vto = 140f;
            if (rho < 0.6f)
                rho = 1.225f;
            if (S < 8f)
                S = 8f;
            if (mass < 400f)
                mass = 400f;

            float q = 0.5f * rho * Vto * Vto;
            float need = (mass * 9.81f) / (q * S);
            need *= 1.12f;
            if (need < 0.34f)
                need = 0.34f;
            if (need > 1.28f)
                need = 1.28f;
            if (AnalogCatalog.UsesHover(kind))
                need = Mathf.Min(need, 0.62f);
            if (kind == AirframeKind.Prop && need > 0.72f)
                need = 0.72f;
            if (kind == AirframeKind.Wing && need > 0.58f)
                need = 0.58f;
            if (kind == AirframeKind.Warthog && need > 0.62f)
                need = 0.62f;
            if (kind == AirframeKind.Gripen && need > 0.55f)
                need = 0.55f;
            CLreq = need;

            float clGear = AnalogBook.PolarCL(book, -3f, 0.20f);
            if (book != null && book.Swept != null)
            {
                float clHi = AnalogBook.PolarCL(book.Swept, -3f, 0.20f);
                clGear = Mathf.Lerp(clGear, clHi, Mathf.Clamp01(sweep));
            }
            CLshift = CLreq - clGear;
            if (CLshift < 0f)
                CLshift = 0f;
            if (CLshift > 0.45f)
                CLshift = 0.45f;
            CL0 = clGear + CLshift;
        }
    }
}
