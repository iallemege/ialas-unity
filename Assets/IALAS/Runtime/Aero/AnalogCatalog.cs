namespace IALAS
{
    public enum AnalogId
    {
        T38,
        A10,
        B1,
        G39,
        Su27,
        Ov10,
        B2,
        F35b,
        Av8b,
        E2,
        V22
    }

    public enum AirframeKind
    {
        Jet,
        Prop,
        Gripen,
        Flanker,
        Aew,
        Wing,
        Warthog,
        Stovl,
        Bone
    }

    /// <summary>
    /// Analog short code and plant extras. Pick both on the craft.
    /// Kind selects FCS / vortex / TVC; Id selects the coefficient book.
    /// </summary>
    public static class AnalogCatalog
    {
        public static AnalogBook Last;
        public static AnalogId LastId = AnalogId.T38;

        public static AnalogBook Book(AnalogId id)
        {
            AnalogBook b = AnalogTables.Get(id);
            Last = b;
            LastId = id;
            return b;
        }

        public static AnalogId IdOf(AirframeKind k)
        {
            if (k == AirframeKind.Warthog)
                return AnalogId.A10;
            if (k == AirframeKind.Bone)
                return AnalogId.B1;
            if (k == AirframeKind.Gripen)
                return AnalogId.G39;
            if (k == AirframeKind.Flanker)
                return AnalogId.Su27;
            if (k == AirframeKind.Prop)
                return AnalogId.Ov10;
            if (k == AirframeKind.Wing)
                return AnalogId.B2;
            if (k == AirframeKind.Aew)
                return AnalogId.E2;
            if (k == AirframeKind.Stovl)
                return AnalogId.F35b;
            return AnalogId.T38;
        }

        public static string Code(AnalogId id)
        {
            if (id == AnalogId.A10)
                return "a10";
            if (id == AnalogId.B1)
                return "b1";
            if (id == AnalogId.G39)
                return "g39";
            if (id == AnalogId.Su27)
                return "su27";
            if (id == AnalogId.Ov10)
                return "ov10";
            if (id == AnalogId.B2)
                return "b2";
            if (id == AnalogId.F35b)
                return "f35b";
            if (id == AnalogId.Av8b)
                return "av8b";
            if (id == AnalogId.E2)
                return "e2";
            if (id == AnalogId.V22)
                return "v22";
            return "t38";
        }

        public static bool UsesHover(AirframeKind k)
        {
            return k == AirframeKind.Stovl || k == AirframeKind.Aew;
        }

        public static string Label(AirframeKind k)
        {
            if (k == AirframeKind.Prop)
                return "PROP";
            if (k == AirframeKind.Gripen)
                return "GRIPEN";
            if (k == AirframeKind.Flanker)
                return "FLANKER";
            if (k == AirframeKind.Aew)
                return "AEW";
            if (k == AirframeKind.Wing)
                return "WING";
            if (k == AirframeKind.Warthog)
                return "HOG";
            if (k == AirframeKind.Stovl)
                return "STOVL";
            if (k == AirframeKind.Bone)
                return "BONE";
            return "JET";
        }
    }
}
