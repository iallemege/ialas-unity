using UnityEngine;

namespace IALAS
{
    public struct AnalogCoeff
    {
        public float CL;
        public float CD;
        public float CY;
        public float Cl;
        public float Cm;
        public float Cn;
    }

    public struct AnalogSpec
    {
        public string Code;
        public float Sref;
        public float AR;
        public float Vh;
        public float StallDeg;
        public float AlphaLim;
        public float FadeStart;
        public float CLa;
        public float CL0;
        public float CD0;
        public float Oswald;
        public float Cma;
        public float Cm0;
        public float CYb;
        public float Clb;
        public float Cnb;
        public float CLq;
        public float Cmq;
        public float ClpStd;
        public float Clr;
        public float Cnp;
        public float Cnr;
        public float CYp;
        public float CYr;
        public float Cmde;
        public float CLde;
        public float Clda;
        public float Cndr;
        public float CYdr;
        public float CLflap;
        public float CDflap;
        public float Cmflap;
        public float CDsb;
        public float CLsb;
        public float Cmsb;
        public float CDgear;
        public float CLgear;
        public float Cmgear;
        public float CDduct;
        public float Mdd;
        public float CLmax;
    }

    /// <summary>
    /// α × β × Mach coefficient book for one analog airframe.
    /// Built from public-class derivatives, not game AeroPart panels.
    /// </summary>
    public sealed class AnalogBook
    {
        public string Code;
        public float Sref;
        public float AR;
        public float Vh;
        public float StallDeg;
        public float AlphaLim;
        public float FadeStart;
        public float Cla;
        public float CL0;
        public float Cma;
        public float CD0;
        public float CLq;
        public float Cmq;
        public float ClpIalas;
        public float Clr;
        public float Cnp;
        public float Cnr;
        public float CYp;
        public float CYr;
        public float Cmde;
        public float CLde;
        public float Clda;
        public float Cndr;
        public float CYdr;
        public float CLflap;
        public float CDflap;
        public float Cmflap;
        public float CDsb;
        public float CLsb;
        public float Cmsb;
        public float CDgear;
        public float CLgear;
        public float Cmgear;
        public float CDduct;
        public float Mdd;
        public AnalogBook Swept;
        public int Na;
        public int Nb;
        public int Nm;
        public float[] A;
        public float[] Be;
        public float[] M;
        public float[] CL;
        public float[] CD;
        public float[] CY;
        public float[] Cl;
        public float[] Cm;
        public float[] Cn;

        private static readonly float[] Agrid = new float[]
        {
            -8f, -4f, 0f, 4f, 8f, 12f, 16f, 20f, 24f, 28f, 32f, 36f
        };
        private static readonly float[] Bgrid = new float[]
        {
            -16f, -8f, 0f, 8f, 16f
        };
        private static readonly float[] Mgrid = new float[]
        {
            0.20f, 0.45f, 0.70f, 0.90f, 1.15f, 1.40f
        };

        public static AnalogBook Bake(AnalogSpec s)
        {
            AnalogBook b = new AnalogBook();
            b.Code = s.Code;
            b.Sref = s.Sref;
            b.AR = s.AR;
            b.Vh = s.Vh;
            b.StallDeg = s.StallDeg;
            b.AlphaLim = s.AlphaLim;
            b.FadeStart = s.FadeStart;
            b.Cla = s.CLa;
            b.CL0 = s.CL0;
            b.Cma = s.Cma;
            b.CD0 = s.CD0;
            b.CLq = s.CLq;
            b.Cmq = s.Cmq;
            b.ClpIalas = AnalogSigns.Clp(s.ClpStd);
            b.Clr = s.Clr;
            b.Cnp = s.Cnp;
            b.Cnr = s.Cnr;
            b.CYp = s.CYp;
            b.CYr = s.CYr;
            b.Cmde = s.Cmde;
            b.CLde = s.CLde;
            b.Clda = s.Clda;
            float cndr = s.Cndr;
            float cydr = s.CYdr;
            AnalogSigns.Rudder(ref cndr, ref cydr);
            b.Cndr = cndr;
            b.CYdr = cydr;
            b.CLflap = s.CLflap;
            b.CDflap = s.CDflap;
            b.Cmflap = s.Cmflap;
            b.CDsb = s.CDsb;
            b.CLsb = s.CLsb;
            b.Cmsb = s.Cmsb;
            b.CDgear = s.CDgear;
            b.CLgear = s.CLgear;
            b.Cmgear = s.Cmgear;
            b.CDduct = s.CDduct;
            b.Mdd = s.Mdd > 0.4f ? s.Mdd : 0.78f;
            b.A = Agrid;
            b.Be = Bgrid;
            b.M = Mgrid;
            b.Na = Agrid.Length;
            b.Nb = Bgrid.Length;
            b.Nm = Mgrid.Length;
            int n = b.Na * b.Nb * b.Nm;
            b.CL = new float[n];
            b.CD = new float[n];
            b.CY = new float[n];
            b.Cl = new float[n];
            b.Cm = new float[n];
            b.Cn = new float[n];
            float e = s.Oswald > 0.5f ? s.Oswald : 0.80f;
            float k = 1f / (Mathf.PI * e * Mathf.Max(s.AR, 1.6f));
            float clMax = s.CLmax > 0.4f ? s.CLmax : 1.45f;
            int ia;
            int ib;
            int im;
            for (ia = 0; ia < b.Na; ia++)
            {
                for (ib = 0; ib < b.Nb; ib++)
                {
                    for (im = 0; im < b.Nm; im++)
                    {
                        float aDeg = Agrid[ia];
                        float bDeg = Bgrid[ib];
                        float mach = Mgrid[im];
                        float a = aDeg * Mathf.Deg2Rad;
                        float beta = bDeg * Mathf.Deg2Rad;
                        float cla = s.CLa;
                        if (mach < 0.72f)
                            cla *= 1f / Mathf.Sqrt(Mathf.Max(1f - mach * mach, 0.28f));
                        else if (mach < 1.15f)
                            cla *= Mathf.Lerp(1.28f, 0.60f, (mach - 0.72f) / 0.43f);
                        else
                            cla *= 0.55f;
                        float cl = s.CL0 + cla * a;
                        float dump = 1f;
                        float over = Mathf.Abs(aDeg) - s.StallDeg;
                        if (over > 0f)
                        {
                            dump = 1f - 0.48f * Mathf.Clamp01(over / 8f);
                            if (dump < 0.42f)
                                dump = 0.42f;
                            cl *= dump;
                        }
                        if (cl > clMax)
                            cl = clMax;
                        if (cl < -clMax * 0.70f)
                            cl = -clMax * 0.70f;
                        float cdi = k * cl * cl;
                        float cd = s.CD0 + cdi + 0.012f * Mathf.Abs(beta);
                        if (over > 0f)
                            cd += 0.32f * Mathf.Clamp01(over / 10f);
                        float mdd = b.Mdd;
                        if (mach > mdd)
                            cd += 0.80f * (mach - mdd) * (mach - mdd);
                        float cm = s.Cm0 + s.Cma * a;
                        if (over > 0f)
                            cm -= 0.035f * Mathf.Sign(aDeg) * Mathf.Clamp01(over / 8f);
                        int idx = Ix(b, ia, ib, im);
                        b.CL[idx] = cl;
                        b.CD[idx] = cd;
                        b.CY[idx] = s.CYb * beta;
                        b.Cl[idx] = s.Clb * beta;
                        b.Cm[idx] = cm;
                        b.Cn[idx] = s.Cnb * beta;
                    }
                }
            }
            return b;
        }

        public static bool Lookup(AnalogBook book, float aRad, float bRad, float mach, out AnalogCoeff o)
        {
            o = new AnalogCoeff();
            if (book == null || book.CL == null)
                return false;
            float aDeg = aRad * Mathf.Rad2Deg;
            float bDeg = bRad * Mathf.Rad2Deg;
            float ta;
            float tb;
            float tm;
            int ia = Bracket(book.A, book.Na, aDeg, out ta);
            int ib = Bracket(book.Be, book.Nb, bDeg, out tb);
            int im = Bracket(book.M, book.Nm, mach, out tm);
            o.CL = Tri(book.CL, book, ia, ib, im, ta, tb, tm);
            o.CD = Tri(book.CD, book, ia, ib, im, ta, tb, tm);
            o.CY = Tri(book.CY, book, ia, ib, im, ta, tb, tm);
            o.Cl = Tri(book.Cl, book, ia, ib, im, ta, tb, tm);
            o.Cm = Tri(book.Cm, book, ia, ib, im, ta, tb, tm);
            o.Cn = Tri(book.Cn, book, ia, ib, im, ta, tb, tm);
            return true;
        }

        public static bool LookupSweep(AnalogBook book, float aRad, float bRad, float mach, float sweep, out AnalogCoeff o)
        {
            if (!Lookup(book, aRad, bRad, mach, out o))
                return false;
            if (book == null || book.Swept == null || sweep < 0.02f)
                return true;
            AnalogCoeff hi;
            if (!Lookup(book.Swept, aRad, bRad, mach, out hi))
                return true;
            float t = Mathf.Clamp01(sweep);
            o.CL = Mathf.Lerp(o.CL, hi.CL, t);
            o.CD = Mathf.Lerp(o.CD, hi.CD, t);
            o.CY = Mathf.Lerp(o.CY, hi.CY, t);
            o.Cl = Mathf.Lerp(o.Cl, hi.Cl, t);
            o.Cm = Mathf.Lerp(o.Cm, hi.Cm, t);
            o.Cn = Mathf.Lerp(o.Cn, hi.Cn, t);
            return true;
        }

        public static float PolarCL(AnalogBook book, float aDeg, float mach)
        {
            AnalogCoeff o;
            if (!Lookup(book, aDeg * Mathf.Deg2Rad, 0f, mach, out o))
                return 0f;
            return o.CL;
        }

        public static float LerpDer(AnalogBook book, float sweep, bool mq)
        {
            if (book == null)
                return 0f;
            if (book.Swept == null || sweep < 0.02f)
                return mq ? book.Cmq : book.Cla;
            float t = Mathf.Clamp01(sweep);
            if (mq)
                return Mathf.Lerp(book.Cmq, book.Swept.Cmq, t);
            return Mathf.Lerp(book.Cla, book.Swept.Cla, t);
        }

        public static float LerpCD0(AnalogBook book, float sweep)
        {
            if (book == null)
                return 0.022f;
            if (book.Swept == null || sweep < 0.02f)
                return book.CD0;
            return Mathf.Lerp(book.CD0, book.Swept.CD0, Mathf.Clamp01(sweep));
        }

        public static float LerpStall(AnalogBook book, float sweep)
        {
            if (book == null)
                return 18f;
            if (book.Swept == null || sweep < 0.02f)
                return book.StallDeg;
            return Mathf.Lerp(book.StallDeg, book.Swept.StallDeg, Mathf.Clamp01(sweep));
        }

        private static int Ix(AnalogBook book, int ia, int ib, int im)
        {
            if (ia < 0)
                ia = 0;
            if (ib < 0)
                ib = 0;
            if (im < 0)
                im = 0;
            if (ia >= book.Na)
                ia = book.Na - 1;
            if (ib >= book.Nb)
                ib = book.Nb - 1;
            if (im >= book.Nm)
                im = book.Nm - 1;
            return (ia * book.Nb + ib) * book.Nm + im;
        }

        private static int Bracket(float[] axis, int n, float x, out float t)
        {
            if (x <= axis[0])
            {
                t = 0f;
                return 0;
            }
            if (x >= axis[n - 1])
            {
                t = 1f;
                return n - 2;
            }
            int i;
            for (i = 0; i < n - 1; i++)
            {
                if (x <= axis[i + 1])
                {
                    float d = axis[i + 1] - axis[i];
                    t = d > 1e-6f ? (x - axis[i]) / d : 0f;
                    return i;
                }
            }
            t = 1f;
            return n - 2;
        }

        private static float Tri(float[] tab, AnalogBook book, int ia, int ib, int im, float ta, float tb, float tm)
        {
            float c000 = tab[Ix(book, ia, ib, im)];
            float c001 = tab[Ix(book, ia, ib, im + 1)];
            float c010 = tab[Ix(book, ia, ib + 1, im)];
            float c011 = tab[Ix(book, ia, ib + 1, im + 1)];
            float c100 = tab[Ix(book, ia + 1, ib, im)];
            float c101 = tab[Ix(book, ia + 1, ib, im + 1)];
            float c110 = tab[Ix(book, ia + 1, ib + 1, im)];
            float c111 = tab[Ix(book, ia + 1, ib + 1, im + 1)];
            float c00 = c000 * (1f - tm) + c001 * tm;
            float c01 = c010 * (1f - tm) + c011 * tm;
            float c10 = c100 * (1f - tm) + c101 * tm;
            float c11 = c110 * (1f - tm) + c111 * tm;
            float c0 = c00 * (1f - tb) + c01 * tb;
            float c1 = c10 * (1f - tb) + c11 * tb;
            return c0 * (1f - ta) + c1 * ta;
        }
    }
}
