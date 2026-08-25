using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Helicopter: every child RotorDisk is a BEMT plant.
    /// Main rotor cyclic/collective from CraftInput; tail uses pedal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HelicopterCraft : MonoBehaviour
    {
        public float LastThrust;
        public float LastVrs;
        public float LastMu;
        public float RadarAlt = 10f;

        private Rigidbody _rb;
        private RotorDisk[] _disks;
        private GearContact _gear;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = true;
            _rb.drag = 0f;
            _rb.angularDrag = 0.15f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _disks = GetComponentsInChildren<RotorDisk>(true);
            _gear = GetComponent<GearContact>();
        }

        private void FixedUpdate()
        {
            RadarAlt = transform.position.y;
            if (_gear != null)
                RadarAlt = _gear.RadarAlt;
            CraftInput inp = CraftInput.Current;
            LastThrust = 0f;
            LastVrs = 0f;
            LastMu = 0f;
            int i;
            for (i = 0; i < _disks.Length; i++)
            {
                RotorDisk d = _disks[i];
                if (d == null)
                    continue;
                d.DriveFromInput(inp, RadarAlt);
                LastThrust += d.Last.Thrust;
                if (d.Last.Vrs > LastVrs)
                    LastVrs = d.Last.Vrs;
                if (!d.isTail)
                    LastMu = d.Last.Mu;
            }
        }
    }
}
