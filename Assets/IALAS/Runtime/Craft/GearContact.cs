using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Three raycast legs. Spring-damper along world up.
    /// </summary>
    public class GearContact : MonoBehaviour
    {
        public float rest = 1.8f;
        public float travel = 0.55f;
        public float stiffness = 140000f;
        public float damping = 18000f;
        public float friction = 0.35f;
        public LayerMask ground = ~0;
        public bool Wow;
        public float RadarAlt = 20f;

        private Rigidbody _rb;
        private readonly Vector3[] _pts = new Vector3[]
        {
            new Vector3(0f, 0f, 3.4f),
            new Vector3(-2.2f, 0f, -1.6f),
            new Vector3(2.2f, 0f, -1.6f)
        };

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (_rb == null)
                return;
            Wow = false;
            RadarAlt = 80f;
            int i;
            for (i = 0; i < _pts.Length; i++)
            {
                Vector3 origin = transform.TransformPoint(_pts[i]);
                RaycastHit hit;
                if (!Physics.Raycast(origin, Vector3.down, out hit, rest + travel, ground, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.distance < RadarAlt)
                    RadarAlt = hit.distance;
                float compress = rest - hit.distance;
                if (compress < 0f)
                    continue;
                Wow = true;
                float v = Vector3.Dot(_rb.GetPointVelocity(origin), Vector3.up);
                float f = stiffness * compress - damping * v;
                if (f < 0f)
                    f = 0f;
                _rb.AddForceAtPosition(Vector3.up * f, origin, ForceMode.Force);
                Vector3 lat = _rb.GetPointVelocity(origin);
                lat.y = 0f;
                _rb.AddForceAtPosition(-lat * friction * _rb.mass * 0.08f, origin, ForceMode.Force);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            int i;
            for (i = 0; i < _pts.Length; i++)
            {
                Vector3 o = transform.TransformPoint(_pts[i]);
                Gizmos.DrawLine(o, o + Vector3.down * rest);
            }
        }
    }
}
