using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Primitive jet / helo so the scene is flyable without meshes.
    /// </summary>
    public static class CraftFactory
    {
        public static GameObject Ground()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.position = new Vector3(0f, -0.5f, 0f);
            go.transform.localScale = new Vector3(4000f, 1f, 4000f);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.material = new Material(Shader.Find("Standard"));
                mr.material.color = new Color(0.22f, 0.28f, 0.18f);
            }
            return go;
        }

        public static GameObject Jet(Vector3 pos)
        {
            GameObject root = Body("Jet-g39", pos, 9000f);
            Fuse(root.transform, new Vector3(0f, 0f, 0.4f), new Vector3(1.1f, 1.0f, 12.4f), new Color(0.55f, 0.62f, 0.68f));
            Fuse(root.transform, new Vector3(0f, 0.05f, -0.2f), new Vector3(8.4f, 0.12f, 2.4f), new Color(0.40f, 0.46f, 0.52f));
            Fuse(root.transform, new Vector3(0f, 1.1f, -5.2f), new Vector3(0.12f, 2.0f, 1.6f), new Color(0.40f, 0.46f, 0.52f));

            GearContact gear = root.AddComponent<GearContact>();
            gear.rest = 2.0f;
            FixedWingCraft fw = root.AddComponent<FixedWingCraft>();
            fw.analog = AnalogId.G39;
            fw.kind = AirframeKind.Gripen;
            fw.S = 30f;
            fw.span = 8.4f;
            fw.length = 14.1f;
            fw.takeoffSpeed = 70f;
            fw.maxThrust = 95000f;
            fw.throttle = 0.85f;
            fw.gearDown = true;
            root.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            Rigidbody rb = root.GetComponent<Rigidbody>();
            rb.velocity = root.transform.forward * 120f;
            return root;
        }

        public static GameObject Helo(Vector3 pos)
        {
            GameObject root = Body("Helo-bemt", pos, 4200f);
            Fuse(root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.6f, 1.4f, 8.5f), new Color(0.28f, 0.38f, 0.28f));
            Fuse(root.transform, new Vector3(0f, 0.6f, -5.5f), new Vector3(0.35f, 0.35f, 4.5f), new Color(0.24f, 0.32f, 0.24f));

            GameObject mast = new GameObject("MainRotor");
            mast.transform.SetParent(root.transform, false);
            mast.transform.localPosition = new Vector3(0f, 1.85f, 0.4f);
            RotorDisk main = mast.AddComponent<RotorDisk>();
            main.blades = 4;
            main.radius = 6.2f;
            main.rpm = 300f;
            main.direction = 1;
            main.liftNumber = 0.0135f;
            main.collective = 0.35f;

            GameObject tail = new GameObject("TailRotor");
            tail.transform.SetParent(root.transform, false);
            tail.transform.localPosition = new Vector3(0.7f, 1.15f, -7.4f);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            RotorDisk tr = tail.AddComponent<RotorDisk>();
            tr.blades = 4;
            tr.radius = 1.15f;
            tr.rpm = 1400f;
            tr.direction = 1;
            tr.isTail = true;
            tr.liftNumber = 0.010f;
            tr.colTravel = 18f;
            tr.collective = 0.2f;

            GearContact gear = root.AddComponent<GearContact>();
            gear.rest = 1.6f;
            gear.stiffness = 90000f;
            root.AddComponent<HelicopterCraft>();
            return root;
        }

        private static GameObject Body(string name, Vector3 pos, float mass)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = true;
            rb.drag = 0f;
            rb.angularDrag = 0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(1.4f, 1.2f, 10f);
            box.center = new Vector3(0f, 0.2f, 0f);
            return go;
        }

        private static void Fuse(Transform parent, Vector3 local, Vector3 scale, Color col)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "mesh";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(c);
                else
                    Object.DestroyImmediate(c);
            }
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.material = new Material(Shader.Find("Standard"));
                mr.material.color = col;
            }
        }
    }
}
