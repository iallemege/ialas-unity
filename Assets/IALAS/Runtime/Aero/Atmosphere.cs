using UnityEngine;

namespace IALAS
{
    public struct AirState
    {
        public float Altitude;
        public float Temperature;
        public float Pressure;
        public float Density;
        public float SoundSpeed;
        public float Sigma;
        public Vector3 Wind;
        public float DensityAlt;
        public float Humidity;
        public float Shear;
        public float Shelter;
    }

    /// <summary>
    /// ISA T/P/rho from world Y as MSL metres. No game air chart.
    /// </summary>
    public static class Atmosphere
    {
        public const float T0 = 288.15f;
        public const float P0 = 101325f;
        public const float Rho0 = 1.225f;
        public const float Lapse = 0.0065f;
        public const float Tropo = 11000f;
        public const float RAir = 287.05287f;
        public const float Gamma = 1.4f;
        public const float G0 = 9.80665f;

        public static AirState Sample(Vector3 worldPos)
        {
            AirState air = default(AirState);
            float alt = worldPos.y;
            if (alt < -500f)
                alt = -500f;
            if (alt > 20000f)
                alt = 20000f;
            air.Altitude = alt;

            float p0 = AeroSettings.QnhHpa * 100f;
            float dT = AeroSettings.TempOffset;
            float isaRho;
            Isa(alt, p0, dT, out air.Temperature, out air.Pressure, out isaRho);
            air.Humidity = Mathf.Clamp01(AeroSettings.Humidity);
            air.Density = isaRho;
            air.Sigma = air.Density / Rho0;
            air.DensityAlt = DensityAltitude(air.Temperature, air.Pressure);
            air.SoundSpeed = Mathf.Sqrt(Gamma * RAir * Mathf.Max(air.Temperature, 180f));
            air.Wind = AeroSettings.Wind;
            air.Shear = 1f;
            air.Shelter = 1f;
            return air;
        }

        public static void Isa(float h, float p0, float dT, out float t, out float p, out float rho)
        {
            float t0 = T0 + dT;
            if (p0 < 80000f)
                p0 = P0;
            if (h <= Tropo)
            {
                t = t0 - Lapse * h;
                if (t < 180f)
                    t = 180f;
                p = p0 * Mathf.Pow(t / t0, G0 / (RAir * Lapse));
            }
            else
            {
                t = 216.65f + dT * 0.25f;
                float tTrop = t0 - Lapse * Tropo;
                float pTrop = p0 * Mathf.Pow(tTrop / t0, G0 / (RAir * Lapse));
                p = pTrop * Mathf.Exp(-G0 * (h - Tropo) / (RAir * Mathf.Max(t, 180f)));
            }
            rho = p / (RAir * Mathf.Max(t, 180f));
        }

        public static float DensityAltitude(float t, float p)
        {
            float theta = t / T0;
            float delta = p / P0;
            return T0 / Lapse * (1f - Mathf.Pow(delta / theta, 0.234969f));
        }
    }
}
