using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Template-wide knobs. Drop one on the scene (Playground does).
    /// Plant density is ISA; wind is this vector only.
    /// </summary>
    public class AeroSettings : MonoBehaviour
    {
        public static AeroSettings Current;

        [Header("Atmosphere")]
        public float qnhHpa = 1013.25f;
        public float temperatureOffsetC = 0f;
        [Range(0f, 1f)]
        public float relHumidity = 0.4f;
        public Vector3 wind = Vector3.zero;

        [Header("BEMT")]
        [Range(6, 24)]
        public int radialSamples = 12;
        [Range(6, 24)]
        public int azimuthSamples = 12;
        public float inflowLagSec = 0.18f;

        [Header("Scale")]
        public float forceScale = 1f;

        public static int Radial
        {
            get { return Current != null ? Current.radialSamples : 12; }
        }

        public static int Azimuth
        {
            get { return Current != null ? Current.azimuthSamples : 12; }
        }

        public static float InflowLag
        {
            get { return Current != null ? Current.inflowLagSec : 0.18f; }
        }

        public static float ForceScale
        {
            get { return Current != null ? Current.forceScale : 1f; }
        }

        public static float QnhHpa
        {
            get { return Current != null ? Current.qnhHpa : 1013.25f; }
        }

        public static float TempOffset
        {
            get { return Current != null ? Current.temperatureOffsetC : 0f; }
        }

        public static float Humidity
        {
            get { return Current != null ? Current.relHumidity : 0.4f; }
        }

        public static Vector3 Wind
        {
            get { return Current != null ? Current.wind : Vector3.zero; }
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }
    }
}
