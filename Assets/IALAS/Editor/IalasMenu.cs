using UnityEditor;
using UnityEngine;

namespace IALAS
{
    public static class IalasMenu
    {
        [MenuItem("IALAS/Create Playground Objects")]
        public static void CreatePlayground()
        {
            if (Object.FindObjectOfType<Playground>() == null)
            {
                GameObject go = new GameObject("IALAS Playground");
                go.AddComponent<Playground>();
            }
            if (Object.FindObjectOfType<AeroSettings>() == null)
            {
                GameObject s = new GameObject("AeroSettings");
                s.AddComponent<AeroSettings>();
            }
            Selection.activeGameObject = Object.FindObjectOfType<Playground>().gameObject;
        }

        [MenuItem("IALAS/Spawn Sample Jet")]
        public static void SpawnJet()
        {
            Selection.activeGameObject = CraftFactory.Jet(new Vector3(0f, 220f, 0f));
        }

        [MenuItem("IALAS/Spawn Sample Helicopter")]
        public static void SpawnHelo()
        {
            Selection.activeGameObject = CraftFactory.Helo(new Vector3(40f, 12f, 0f));
        }
    }
}
