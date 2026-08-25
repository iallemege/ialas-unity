using UnityEngine;

namespace IALAS
{
    internal struct BladeBin
    {
        public float Rrel;
        public float Alpha;
        public float Theta;
        public float Phi;
        public float Cl;
        public float Cd;
        public float Mach;
        public float Re;
        public float Ut;
        public float Up;
        public float U;
    }

    /// <summary>
    /// Azimuth-averaged blade-element map plus disk coefficients.
    /// Filled by Bemt.Solve; used by HUD / CSV / the blade overlay.
    /// </summary>
    internal static class BladeFlow
    {
        internal const int MaxR = 24;
        internal static readonly BladeBin[] Radial = new BladeBin[MaxR];
        internal static int Nr;
        internal static float CT;
        internal static float CQ;
        internal static float FM;
        internal static float Pind;
        internal static float Ppro;
        internal static float Re075;
        internal static float Q075;
        internal static float Alpha075;
        internal static float Cl075;
        internal static float AlphaAdv;
        internal static float AlphaRet;
        internal static float Climb;
        internal static float Solidity;
        internal static float Chord;
        internal static float Mu;

        private static readonly float[] _n = new float[MaxR];
        private static float _advN;
        private static float _retN;
        private static float _advA;
        private static float _retA;

        internal static void Begin(int nR, float R, int blades, float tempK)
        {
            Nr = nR;
            if (Nr < 1)
                Nr = 1;
            if (Nr > MaxR)
                Nr = MaxR;
            int i;
            for (i = 0; i < Nr; i++)
            {
                Radial[i] = default(BladeBin);
                _n[i] = 0f;
            }
            _advN = 0f;
            _retN = 0f;
            _advA = 0f;
            _retA = 0f;
            CT = 0f;
            CQ = 0f;
            FM = 0f;
            Pind = 0f;
            Ppro = 0f;
            Re075 = 0f;
            Q075 = 0f;
            Alpha075 = 0f;
            Cl075 = 0f;
            AlphaAdv = 0f;
            AlphaRet = 0f;
            Climb = 0f;
            float t = tempK > 180f ? tempK : 288.15f;
            Mu = 1.458e-6f * Mathf.Pow(t, 1.5f) / (t + 110.4f);
            if (Mu < 1e-6f)
                Mu = 1.8e-5f;
            Solidity = Mathf.Clamp(0.035f * (float)blades, 0.04f, 0.16f);
            Chord = Solidity * Mathf.PI * R / Mathf.Max((float)blades, 1f);
        }

        internal static void Add(
            int ir,
            float rrel,
            float alpha,
            float theta,
            float phi,
            float cl,
            float cd,
            float mach,
            float ut,
            float up,
            float u,
            float cpsi,
            float rho)
        {
            if (ir < 0 || ir >= Nr)
                return;
            Radial[ir].Rrel += rrel;
            Radial[ir].Alpha += alpha;
            Radial[ir].Theta += theta;
            Radial[ir].Phi += phi;
            Radial[ir].Cl += cl;
            Radial[ir].Cd += cd;
            Radial[ir].Mach += mach;
            Radial[ir].Ut += ut;
            Radial[ir].Up += up;
            Radial[ir].U += u;
                Radial[ir].Re += rho * u * Chord / Mu;
            _n[ir] += 1f;
            if (cpsi > 0.65f)
            {
                _advA += alpha;
                _advN += 1f;
            }
            else if (cpsi < -0.65f)
            {
                _retA += alpha;
                _retN += 1f;
            }
        }

        internal static void Finish(BemtOut o, AirState air, float omega, float R, float area, float vz)
        {
            int i;
            for (i = 0; i < Nr; i++)
            {
                float n = _n[i];
                if (n < 1f)
                    continue;
                Radial[i].Rrel /= n;
                Radial[i].Alpha /= n;
                Radial[i].Theta /= n;
                Radial[i].Phi /= n;
                Radial[i].Cl /= n;
                Radial[i].Cd /= n;
                Radial[i].Mach /= n;
                Radial[i].Ut /= n;
                Radial[i].Up /= n;
                Radial[i].U /= n;
                Radial[i].Re /= n;
            }
            int i75 = IndexNear(0.75f);
            Alpha075 = Radial[i75].Alpha;
            Cl075 = Radial[i75].Cl;
            Re075 = Radial[i75].Re;
            float u75 = Radial[i75].U;
            Q075 = 0.5f * Mathf.Max(air.Density, 0.2f) * u75 * u75;
            AlphaAdv = _advN > 0f ? _advA / _advN : 0f;
            AlphaRet = _retN > 0f ? _retA / _retN : 0f;
            Climb = vz;

            float vTip = Mathf.Abs(omega) * Mathf.Max(R, 1f);
            float rho = Mathf.Max(air.Density, 0.15f);
            float qRef = rho * area * vTip * vTip;
            if (qRef > 1f)
            {
                CT = o.Thrust / qRef;
                CQ = o.ShaftTorque / (qRef * Mathf.Max(R, 1f));
            }
            Pind = o.Thrust * Mathf.Max(o.Vi, 0f);
            Ppro = Mathf.Abs(o.ShaftTorque * omega);
            float pId = o.Thrust * Mathf.Sqrt(Mathf.Max(o.Thrust, 0f) / (2f * rho * Mathf.Max(area, 1f)));
            if (Ppro > 50f)
                FM = Mathf.Clamp(pId / Ppro, 0f, 1.2f);
        }

        internal static int IndexNear(float rrel)
        {
            int best = 0;
            float d = 99f;
            int i;
            for (i = 0; i < Nr; i++)
            {
                if (_n[i] < 1f)
                    continue;
                float e = Mathf.Abs(Radial[i].Rrel - rrel);
                if (e < d)
                {
                    d = e;
                    best = i;
                }
            }
            return best;
        }
    }
}
