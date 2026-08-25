namespace IALAS
{
    /// <summary>
    /// Standard aero → IALAS. +Cm / +de is nose-up. +Cl / +da is
    /// right roll (−ωz). Body p is ωz, so Clp must be &gt;0 to damp.
    /// +dr is right pedal / +ωy, so Cndr must be &gt;0 (standard
    /// TE-left Cndr is negative).
    /// </summary>
    public static class AnalogSigns
    {
        public static float Clp(float clpStd)
        {
            return -clpStd;
        }

        public static void Rudder(ref float cndr, ref float cydr)
        {
            cndr = -cndr;
            cydr = -cydr;
        }
    }
}
