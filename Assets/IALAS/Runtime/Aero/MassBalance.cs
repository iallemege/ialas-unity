using System.Collections.Generic;
using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Wet mass, CG, and body-axis inertia from the live Rigidbodies
    /// (fuel / stores already sit in those masses).
    /// </summary>
    internal static class MassBalance
    {
        internal static void Compute(List<Rigidbody> bodies, Transform xf,
            float span, float length,
            out float mass, out float ixx, out float iyy, out float izz, out Vector3 cg)
        {
            mass = 0f;
            cg = xf.position;
            Vector3 acc = Vector3.zero;
            int i;
            for (i = 0; i < bodies.Count; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb == null)
                    continue;
                float m = rb.mass;
                if (m < 0.01f)
                    continue;
                mass += m;
                acc += rb.worldCenterOfMass * m;
            }
            if (mass < 400f)
                mass = 400f;
            if (acc.sqrMagnitude > 1f)
                cg = acc / mass;

            Vector3 fwd = xf.forward;
            Vector3 right = xf.right;
            Vector3 up = xf.up;
            ixx = 0f;
            iyy = 0f;
            izz = 0f;
            for (i = 0; i < bodies.Count; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb == null)
                    continue;
                float m = rb.mass;
                Vector3 d = rb.worldCenterOfMass - cg;
                float x = Vector3.Dot(d, fwd);
                float y = Vector3.Dot(d, right);
                float z = Vector3.Dot(d, up);
                Vector3 it = rb.inertiaTensor;
                float iown = (it.x + it.y + it.z) * 0.333f;
                if (iown < 1f)
                    iown = 1f;
                ixx += iown + m * (y * y + z * z);
                iyy += iown + m * (x * x + z * z);
                izz += iown + m * (x * x + y * y);
            }
            float ixx0 = mass * (0.19f * span) * (0.19f * span);
            float iyy0 = mass * (0.24f * length) * (0.24f * length);
            if (ixx < ixx0 * 0.35f)
                ixx = ixx0;
            if (iyy < iyy0 * 0.35f)
                iyy = iyy0;
            if (izz < ixx + iyy * 0.4f)
                izz = ixx + iyy * 0.85f;
            if (ixx < 200f)
                ixx = 200f;
            if (iyy < 200f)
                iyy = 200f;
            if (izz < 200f)
                izz = 200f;
        }
    }
}
