using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// One BEMT disk. Transform.up is the disk normal.
    /// Collective / cyclic come from CraftInput (or inspector if no input).
    /// </summary>
    public class RotorDisk : MonoBehaviour
    {
        public int blades = 4;
        public float radius = 6.4f;
        public float hubRadius = 0.45f;
        public float rpm = 290f;
        public int direction = 1;
        public float colTravel = 14f;
        public float cycTravel = 8f;
        public float washout = 8f;
        public float liftNumber = 0.011f;
        public float stallAngle = 12f;
        public float dragBase = 0.00012f;
        public float dragExp = 0.0012f;
        public int stripRadial = 3;
        public bool isTail;
        [Range(-1f, 1f)]
        public float collective;
        [Range(-1f, 1f)]
        public float cyclicPitch;
        [Range(-1f, 1f)]
        public float cyclicRoll;

        public BemtOut Last;
        public float LastThrust { get { return Last.Thrust; } }

        private InflowState _inflow;
        private Rigidbody _body;

        private void Awake()
        {
            _inflow = new InflowState();
            _body = GetComponentInParent<Rigidbody>();
        }

        public void DriveFromInput(CraftInput inp, float radarAlt)
        {
            if (inp == null)
                return;
            if (isTail)
            {
                collective = Mathf.Clamp(inp.Yaw * 0.85f + 0.15f, -1f, 1f);
                cyclicPitch = 0f;
                cyclicRoll = 0f;
            }
            else
            {
                collective = Mathf.Clamp(inp.Collective, -1f, 1f);
                cyclicPitch = inp.Pitch;
                cyclicRoll = inp.Roll;
            }
            Step(_body, radarAlt);
        }

        public void Step(Rigidbody body, float radarAlt)
        {
            if (body == null)
                body = _body;
            if (body == null)
                return;
            Transform xf = transform;
            AirState air = Atmosphere.Sample(xf.position);
            Vector3 vel = body.GetPointVelocity(xf.position) - air.Wind;
            RotorGeom g = new RotorGeom();
            g.Xf = xf;
            g.Blades = blades;
            g.Radius = radius;
            g.HubRadius = hubRadius;
            g.Area = Mathf.PI * radius * radius;
            g.Omega = rpm * (Mathf.PI * 2f) / 60f;
            g.Direction = direction;
            g.SwashCol = collective;
            g.SwashPitch = cyclicPitch;
            g.SwashRoll = cyclicRoll;
            g.ColTravel = colTravel;
            g.CycTravel = cycTravel;
            g.Washout = washout;
            g.PhaseLagDeg = 0f;
            g.LiftNumber = liftNumber;
            g.StallAngle = stallAngle;
            g.DragBase = dragBase;
            g.DragExp = dragExp;
            g.StripRadial = stripRadial;
            g.RadarAlt = radarAlt;
            Last = Bemt.Solve(g, air, _inflow, vel, Time.fixedDeltaTime);
            if (float.IsNaN(Last.Force.x))
                return;
            body.AddForceAtPosition(Last.Force, xf.position, ForceMode.Force);
            body.AddTorque(Last.Torque, ForceMode.Force);
        }
    }
}
