using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Builds the sample playground on Play if the scene is empty-ish.
    /// Tab swaps jet / helo. R respawns the active craft.
    /// </summary>
    public class Playground : MonoBehaviour
    {
        public bool startAirborne = true;
        public int startCraft;

        private GameObject _jet;
        private GameObject _helo;
        private ChaseCam _cam;
        private AeroHud _hud;
        private Vector3 _jetSpawn;
        private Vector3 _heloSpawn;

        private void Start()
        {
            if (FindObjectOfType<AeroSettings>() == null)
                gameObject.AddComponent<AeroSettings>();
            if (FindObjectOfType<CraftInput>() == null)
                gameObject.AddComponent<CraftInput>();

            if (GameObject.Find("Ground") == null)
                CraftFactory.Ground();

            _jetSpawn = startAirborne
                ? new Vector3(0f, 220f, 0f)
                : new Vector3(0f, 3.2f, 0f);
            _heloSpawn = new Vector3(40f, 8f, 0f);

            _jet = CraftFactory.Jet(_jetSpawn);
            _helo = CraftFactory.Helo(_heloSpawn);
            if (!startAirborne)
            {
                Rigidbody rb = _jet.GetComponent<Rigidbody>();
                rb.velocity = Vector3.zero;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            _cam = cam.GetComponent<ChaseCam>();
            if (_cam == null)
                _cam = cam.gameObject.AddComponent<ChaseCam>();
            _hud = cam.GetComponent<AeroHud>();
            if (_hud == null)
                _hud = cam.gameObject.AddComponent<AeroHud>();

            Light sun = FindObjectOfType<Light>();
            if (sun == null)
            {
                GameObject lgo = new GameObject("Sun");
                sun = lgo.AddComponent<Light>();
                sun.type = LightType.Directional;
                lgo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            Show(startCraft);
        }

        private void Update()
        {
            CraftInput inp = CraftInput.Current;
            if (inp == null)
                return;
            if (inp.CycleCraft)
                Show(startCraft == 0 ? 1 : 0);
            if (inp.ResetPose)
                Respawn();
        }

        private void Show(int which)
        {
            startCraft = which;
            bool jetOn = which == 0;
            if (_jet != null)
                _jet.SetActive(jetOn);
            if (_helo != null)
                _helo.SetActive(!jetOn);
            Transform t = jetOn ? _jet.transform : _helo.transform;
            if (_cam != null)
            {
                _cam.target = t;
                _cam.offset = jetOn ? new Vector3(0f, 3.2f, -16f) : new Vector3(0f, 4.5f, -18f);
            }
            if (_hud != null)
            {
                _hud.jet = jetOn ? _jet.GetComponent<FixedWingCraft>() : null;
                _hud.helo = jetOn ? null : _helo.GetComponent<HelicopterCraft>();
            }
        }

        private void Respawn()
        {
            if (startCraft == 0)
            {
                if (_jet != null)
                    Destroy(_jet);
                _jet = CraftFactory.Jet(_jetSpawn);
                if (!startAirborne)
                    _jet.GetComponent<Rigidbody>().velocity = Vector3.zero;
            }
            else
            {
                if (_helo != null)
                    Destroy(_helo);
                _helo = CraftFactory.Helo(_heloSpawn);
            }
            Show(startCraft);
        }
    }
}
