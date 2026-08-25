namespace IALAS
{
    /// <summary>
    /// Public-class analog books. Short codes only. Derivatives from
    /// NASA TM / DATCOM-class reconstructions on the analog geometry,
    /// not game AeroPart layouts.
    /// t38 NASA TN D-817 class. a10 AFWAL/NASA CAS. b1 swing-wing
    /// bomber (NASA TM-class). g39 / su27 / ov10 / b2 / f35b / av8b
    /// / e2 / v22 as listed in AnalogCatalog.
    /// </summary>
    public static class AnalogTables
    {
        private static AnalogBook _t38;
        private static AnalogBook _a10;
        private static AnalogBook _b1;
        private static AnalogBook _g39;
        private static AnalogBook _su27;
        private static AnalogBook _ov10;
        private static AnalogBook _b2;
        private static AnalogBook _f35b;
        private static AnalogBook _av8b;
        private static AnalogBook _e2;
        private static AnalogBook _v22;
        private static bool _ready;

        public static AnalogBook Get(AnalogId id)
        {
            Ensure();
            if (id == AnalogId.A10)
                return _a10;
            if (id == AnalogId.B1)
                return _b1;
            if (id == AnalogId.G39)
                return _g39;
            if (id == AnalogId.Su27)
                return _su27;
            if (id == AnalogId.Ov10)
                return _ov10;
            if (id == AnalogId.B2)
                return _b2;
            if (id == AnalogId.F35b)
                return _f35b;
            if (id == AnalogId.Av8b)
                return _av8b;
            if (id == AnalogId.E2)
                return _e2;
            if (id == AnalogId.V22)
                return _v22;
            return _t38;
        }

        private static void Ensure()
        {
            if (_ready)
                return;
            _t38 = AnalogBook.Bake(T38());
            _a10 = AnalogBook.Bake(A10());
            AnalogBook b1u = AnalogBook.Bake(B1Loose());
            AnalogBook b1s = AnalogBook.Bake(B1Swept());
            b1u.Swept = b1s;
            _b1 = b1u;
            _g39 = AnalogBook.Bake(G39());
            _su27 = AnalogBook.Bake(Su27());
            _ov10 = AnalogBook.Bake(Ov10());
            _b2 = AnalogBook.Bake(B2());
            _f35b = AnalogBook.Bake(F35b());
            _av8b = AnalogBook.Bake(Av8b());
            _e2 = AnalogBook.Bake(E2());
            _v22 = AnalogBook.Bake(V22());
            _ready = true;
        }

        private static AnalogSpec Base(string code, float sref, float ar, float vh)
        {
            AnalogSpec s = new AnalogSpec();
            s.Code = code;
            s.Sref = sref;
            s.AR = ar;
            s.Vh = vh;
            s.Oswald = 0.80f;
            s.StallDeg = 18f;
            s.AlphaLim = 16f;
            s.FadeStart = 22f;
            s.CLa = 4.2f;
            s.CL0 = 0.16f;
            s.CD0 = 0.022f;
            s.Cma = -0.40f;
            s.Cm0 = 0.02f;
            s.CYb = -0.70f;
            s.Clb = -0.08f;
            s.Cnb = 0.10f;
            s.CLq = 3.4f;
            s.Cmq = -9.0f;
            s.ClpStd = -0.42f;
            s.Clr = 0.12f;
            s.Cnp = -0.08f;
            s.Cnr = -0.36f;
            s.CYp = -0.10f;
            s.CYr = 0.10f;
            s.Cmde = 0.22f;
            s.CLde = 0.030f;
            s.Clda = 0.20f;
            s.Cndr = -0.14f;
            s.CYdr = 0.16f;
            s.CLflap = 0.26f;
            s.CDflap = 0.050f;
            s.Cmflap = -0.08f;
            s.CDsb = 0.065f;
            s.CLsb = -0.030f;
            s.Cmsb = -0.020f;
            s.CDgear = 0.016f;
            s.CLgear = -0.020f;
            s.Cmgear = -0.018f;
            s.CDduct = 0f;
            s.Mdd = 0.78f;
            s.CLmax = 1.40f;
            return s;
        }

        private static AnalogSpec T38()
        {
            AnalogSpec s = Base("t38", 16.0f, 3.75f, 0.42f);
            s.StallDeg = 16f;
            s.AlphaLim = 16f;
            s.FadeStart = 22f;
            s.CLa = 3.80f;
            s.CL0 = 0.12f;
            s.CD0 = 0.020f;
            s.Cma = -0.38f;
            s.Cmq = -8.5f;
            s.ClpStd = -0.40f;
            s.Cmde = 0.22f;
            s.Clda = 0.18f;
            s.CLmax = 1.20f;
            s.Mdd = 0.82f;
            return s;
        }

        private static AnalogSpec A10()
        {
            AnalogSpec s = Base("a10", 47.0f, 6.54f, 0.55f);
            s.StallDeg = 18f;
            s.AlphaLim = 16f;
            s.FadeStart = 20f;
            s.CLa = 5.20f;
            s.CL0 = 0.28f;
            s.CD0 = 0.027f;
            s.Cma = -0.55f;
            s.CYb = -0.85f;
            s.Clb = -0.12f;
            s.Cnb = 0.12f;
            s.Cmq = -12.0f;
            s.ClpStd = -0.48f;
            s.Cnr = -0.40f;
            s.Cmde = 0.20f;
            s.Clda = 0.22f;
            s.CLflap = 0.36f;
            s.CLmax = 1.35f;
            s.Mdd = 0.68f;
            return s;
        }

        private static AnalogSpec B1Loose()
        {
            AnalogSpec s = Base("b1", 181.0f, 9.60f, 0.50f);
            s.StallDeg = 15f;
            s.AlphaLim = 14f;
            s.FadeStart = 18f;
            s.CLa = 5.80f;
            s.CL0 = 0.22f;
            s.CD0 = 0.018f;
            s.Cma = -0.70f;
            s.CYb = -0.90f;
            s.Clb = -0.14f;
            s.Cnb = 0.14f;
            s.CLq = 4.2f;
            s.Cmq = -14.0f;
            s.ClpStd = -0.52f;
            s.Cnr = -0.45f;
            s.Cmde = 0.18f;
            s.Clda = 0.16f;
            s.CLflap = 0.40f;
            s.CLmax = 1.40f;
            s.Mdd = 0.70f;
            s.Oswald = 0.82f;
            return s;
        }

        private static AnalogSpec B1Swept()
        {
            AnalogSpec s = Base("b1s", 181.0f, 3.50f, 0.38f);
            s.StallDeg = 18f;
            s.AlphaLim = 16f;
            s.FadeStart = 22f;
            s.CLa = 3.40f;
            s.CL0 = 0.14f;
            s.CD0 = 0.022f;
            s.Cma = -0.40f;
            s.CYb = -0.60f;
            s.Clb = -0.06f;
            s.Cnb = 0.08f;
            s.CLq = 2.6f;
            s.Cmq = -8.0f;
            s.ClpStd = -0.36f;
            s.Cnr = -0.30f;
            s.Cmde = 0.16f;
            s.Clda = 0.14f;
            s.CLmax = 1.15f;
            s.Mdd = 0.90f;
            s.Oswald = 0.72f;
            return s;
        }

        private static AnalogSpec G39()
        {
            AnalogSpec s = Base("g39", 30.0f, 3.20f, 0.28f);
            s.StallDeg = 28f;
            s.AlphaLim = 26f;
            s.FadeStart = 32f;
            s.CLa = 3.40f;
            s.CL0 = 0.18f;
            s.CD0 = 0.020f;
            s.Cma = -0.22f;
            s.CYb = -0.55f;
            s.Clb = -0.06f;
            s.Cnb = 0.08f;
            s.Cmq = -7.5f;
            s.ClpStd = -0.26f;
            s.Cmde = 0.20f;
            s.Clda = 0.36f;
            s.CLmax = 1.48f;
            s.Mdd = 0.88f;
            return s;
        }

        private static AnalogSpec Su27()
        {
            AnalogSpec s = Base("su27", 62.0f, 3.50f, 0.35f);
            s.StallDeg = 26f;
            s.AlphaLim = 24f;
            s.FadeStart = 30f;
            s.CLa = 3.60f;
            s.CL0 = 0.16f;
            s.CD0 = 0.018f;
            s.Cma = -0.24f;
            s.CYb = -0.62f;
            s.Clb = -0.07f;
            s.Cnb = 0.11f;
            s.Cmq = -8.0f;
            s.ClpStd = -0.36f;
            s.Cmde = 0.22f;
            s.Clda = 0.20f;
            s.CLmax = 1.52f;
            s.Mdd = 0.86f;
            return s;
        }

        private static AnalogSpec Ov10()
        {
            // High-wing twin-boom COIN. S=27.0 AR=5.5. NASA TM-class.
            AnalogSpec s = Base("ov10", 27.0f, 5.50f, 0.72f);
            s.StallDeg = 17f;
            s.AlphaLim = 16f;
            s.FadeStart = 20f;
            s.CLa = 4.80f;
            s.CL0 = 0.22f;
            s.CD0 = 0.036f;
            s.Cma = -0.72f;
            s.CYb = -0.88f;
            s.Clb = -0.14f;
            s.Cnb = 0.16f;
            s.Cmq = -12.5f;
            s.ClpStd = -0.48f;
            s.Cnr = -0.40f;
            s.Cmde = 0.26f;
            s.Clda = 0.22f;
            s.CLflap = 0.38f;
            s.CLmax = 1.22f;
            s.Mdd = 0.48f;
            s.Oswald = 0.78f;
            return s;
        }

        private static AnalogSpec B2()
        {
            AnalogSpec s = Base("b2", 478.0f, 5.92f, 0.08f);
            s.StallDeg = 14f;
            s.AlphaLim = 14f;
            s.FadeStart = 18f;
            s.CLa = 4.40f;
            s.CL0 = 0.15f;
            s.CD0 = 0.016f;
            s.Cma = -0.16f;
            s.CYb = -0.28f;
            s.Clb = -0.10f;
            s.Cnb = 0.036f;
            s.CLq = 2.2f;
            s.Cmq = -6.5f;
            s.ClpStd = -0.40f;
            s.Cnr = -0.22f;
            s.Cmde = 0.28f;
            s.Clda = 0.18f;
            s.Cndr = -0.08f;
            s.CLmax = 1.05f;
            s.Mdd = 0.80f;
            return s;
        }

        private static AnalogSpec F35b()
        {
            AnalogSpec s = Base("f35b", 42.7f, 2.66f, 0.22f);
            s.StallDeg = 22f;
            s.AlphaLim = 18f;
            s.FadeStart = 26f;
            s.CLa = 3.20f;
            s.CL0 = 0.14f;
            s.CD0 = 0.024f;
            s.Cma = -0.18f;
            s.CYb = -0.50f;
            s.Clb = -0.05f;
            s.Cnb = 0.07f;
            s.Cmq = -6.8f;
            s.ClpStd = -0.30f;
            s.Cmde = 0.20f;
            s.Clda = 0.22f;
            s.CDduct = 0.040f;
            s.CLmax = 1.28f;
            s.Mdd = 0.90f;
            return s;
        }

        private static AnalogSpec Av8b()
        {
            AnalogSpec s = Base("av8b", 22.6f, 4.00f, 0.40f);
            s.StallDeg = 18f;
            s.AlphaLim = 16f;
            s.FadeStart = 22f;
            s.CLa = 4.00f;
            s.CL0 = 0.20f;
            s.CD0 = 0.026f;
            s.Cma = -0.35f;
            s.Cmq = -9.0f;
            s.ClpStd = -0.38f;
            s.Cmde = 0.22f;
            s.Clda = 0.20f;
            s.CDduct = 0.040f;
            s.CLmax = 1.22f;
            s.Mdd = 0.78f;
            return s;
        }

        private static AnalogSpec E2()
        {
            AnalogSpec s = Base("e2", 65.0f, 9.17f, 0.55f);
            s.StallDeg = 16f;
            s.AlphaLim = 16f;
            s.FadeStart = 20f;
            s.CLa = 5.60f;
            s.CL0 = 0.30f;
            s.CD0 = 0.028f;
            s.Cma = -0.65f;
            s.CYb = -0.88f;
            s.Clb = -0.13f;
            s.Cnb = 0.13f;
            s.Cmq = -13.0f;
            s.ClpStd = -0.50f;
            s.Cnr = -0.44f;
            s.Cmde = 0.20f;
            s.Clda = 0.16f;
            s.CDduct = 0.050f;
            s.CLmax = 1.20f;
            s.Mdd = 0.62f;
            return s;
        }

        private static AnalogSpec V22()
        {
            AnalogSpec s = Base("v22", 86.0f, 5.50f, 0.35f);
            s.StallDeg = 16f;
            s.AlphaLim = 14f;
            s.FadeStart = 20f;
            s.CLa = 4.60f;
            s.CL0 = 0.18f;
            s.CD0 = 0.024f;
            s.Cma = -0.40f;
            s.Cmq = -9.5f;
            s.ClpStd = -0.40f;
            s.Cmde = 0.20f;
            s.Clda = 0.18f;
            s.CDduct = 0.030f;
            s.CLmax = 1.18f;
            s.Mdd = 0.58f;
            return s;
        }
    }
}
