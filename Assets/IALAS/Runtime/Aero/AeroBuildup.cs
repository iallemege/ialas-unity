using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Coefficient build-up on an analog book: rates, surfaces,
    /// gear, compressibility. Polar and laterals come from the
    /// analog, not game AeroPart tables.
    /// </summary>
    internal static class AeroBuildup
    {
        internal static void Run(
            AnalogBook book,
            float aUse, float beta, float mach, float aDeg, bool stalled,
            float phat, float qhat, float rhat, float ahat,
            float de, float da, float dr, float dg, float sb,
            float sweep, float flap, float duct,
            float ralt, float span, float clShift,
            out float CL, out float CD, out float CY,
            out float Cl, out float Cm, out float Cn,
            out float CDi, out float CLa, out float ge)
        {
            AnalogCoeff cell;
            if (!AnalogBook.LookupSweep(book, aUse, beta, mach, sweep, out cell))
            {
                CL = 0.4f;
                CD = 0.04f;
                CY = -0.38f * beta;
                Cl = -0.07f * beta;
                Cm = -0.10f * aUse;
                Cn = 0.08f * beta;
                CDi = 0.01f;
                CLa = 4f;
                ge = 1f;
                return;
            }
            CL = cell.CL + clShift;
            CD = cell.CD;
            CY = cell.CY;
            Cl = cell.Cl;
            Cm = cell.Cm;
            Cn = cell.Cn;
            CLa = AnalogBook.LerpDer(book, sweep, false);
            float cd0 = AnalogBook.LerpCD0(book, sweep);
            CDi = CD - cd0;
            if (CDi < 0f)
                CDi = 0f;

            float CLq = book.CLq;
            float Cmq = AnalogBook.LerpDer(book, sweep, true);
            if (book.Swept != null && sweep > 0.02f)
            {
                float t = Mathf.Clamp01(sweep);
                CLq = Mathf.Lerp(book.CLq, book.Swept.CLq, t);
            }
            float CLadot = 0.35f * CLq;
            float Cmadot = 0.42f * Cmq;
            float Clp = book.ClpIalas;
            float Clr = book.Clr;
            float Cnp = book.Cnp;
            float Cnr = book.Cnr;
            float CYp = book.CYp;
            float CYr = book.CYr;
            if (book.Swept != null && sweep > 0.02f)
            {
                float t = Mathf.Clamp01(sweep);
                Clp = Mathf.Lerp(book.ClpIalas, book.Swept.ClpIalas, t);
                Cnr = Mathf.Lerp(book.Cnr, book.Swept.Cnr, t);
            }

            CL += CLq * qhat + CLadot * ahat;
            Cm += Cmq * qhat + Cmadot * ahat;
            Cl += Clp * phat + Clr * rhat;
            Cn += Cnp * phat + Cnr * rhat;
            CY += CYp * phat + CYr * rhat;

            float deEff = 1f;
            float daEff = 1f;
            float mdd = book.Mdd;
            if (book.Swept != null && sweep > 0.02f)
                mdd = Mathf.Lerp(book.Mdd, book.Swept.Mdd, Mathf.Clamp01(sweep));
            if (mach > 0.86f)
            {
                float tm = mach - 0.86f;
                deEff = Mathf.Clamp(1f - 0.70f * tm, 0.35f, 1f);
                daEff = Mathf.Clamp(1f - 0.40f * tm, 0.50f, 1f);
            }
            if (mach > mdd)
                CD += 0.55f * (mach - mdd) * (mach - mdd);

            float fl = Mathf.Clamp01(flap);
            CL += book.CLflap * fl;
            CD += book.CDflap * fl;
            Cm += book.Cmflap * fl;
            CD += book.CDduct * Mathf.Clamp01(duct);

            CL += book.CLde * de * deEff + book.CLgear * dg + book.CLsb * sb;
            CD += 0.010f * Mathf.Abs(de) + 0.008f * Mathf.Abs(da)
                + book.CDgear * dg + book.CDsb * sb;
            CY += book.CYdr * dr;
            Cm += book.Cmde * de * deEff + book.Cmgear * dg + book.Cmsb * sb;
            if (Cm > 0.36f)
                Cm = 0.36f;
            if (Cm < -0.36f)
                Cm = -0.36f;
            if (ralt < 1.15f && dg > 0.35f)
            {
                Cl *= 0.22f;
                Cn *= 0.22f;
                CY *= 0.22f;
            }
            Cl += book.Clda * da * daEff + 0.030f * dr;
            Cn += book.Cndr * dr + -0.040f * da * daEff;
            if (stalled)
            {
                Cm -= 0.08f * Mathf.Sign(aUse);
                Cl += 0.05f * Mathf.Sign(beta + 0.015f * da);
                CD += 0.08f;
                CL *= 0.94f;
            }

            ge = 1f;
            if (ralt < 0.9f * span)
            {
                ge = Mathf.Lerp(0.42f, 1f, Mathf.Clamp01(ralt / (0.9f * span)));
                CDi *= ge;
                CD = cd0 + CDi + 0.022f * Mathf.Abs(de) + book.CDgear * dg
                    + book.CDsb * sb + book.CDflap * fl
                    + book.CDduct * Mathf.Clamp01(duct);
                if (mach > mdd)
                    CD += 0.55f * (mach - mdd) * (mach - mdd);
                CL *= 1f + 0.16f * (1f - ge);
            }
        }

        internal static float Helmbold(float ar)
        {
            return 2f * Mathf.PI * ar / (ar + 2f) * 0.92f;
        }
    }
}
