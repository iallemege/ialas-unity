using UnityEngine;

namespace IALAS
{
    /// <summary>
    /// Keyboard / mouse stick. +pitch aft (nose-up), +roll right, +yaw right pedal.
    /// Shift/Ctrl throttle. G gear, B brake, 1/2 flaps, Tab cycle craft, R reset.
    /// </summary>
    public class CraftInput : MonoBehaviour
    {
        public static CraftInput Current;

        [Range(-1f, 1f)]
        public float Pitch;
        [Range(-1f, 1f)]
        public float Roll;
        [Range(-1f, 1f)]
        public float Yaw;
        [Range(0f, 1f)]
        public float Throttle = 0.7f;
        [Range(0f, 1f)]
        public float Brake;
        [Range(0f, 1f)]
        public float Flap;
        [Range(-1f, 1f)]
        public float Collective;
        public bool GearToggle;
        public bool CycleCraft;
        public bool ResetPose;
        public float mouseSens = 0.35f;
        public bool mouseStick = true;

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            GearToggle = Input.GetKeyDown(KeyCode.G);
            CycleCraft = Input.GetKeyDown(KeyCode.Tab);
            ResetPose = Input.GetKeyDown(KeyCode.R);

            float p = 0f;
            float r = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                p -= 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                p += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                r -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                r += 1f;
            if (mouseStick && Input.GetMouseButton(1))
            {
                r += Input.GetAxis("Mouse X") * mouseSens * 8f;
                p -= Input.GetAxis("Mouse Y") * mouseSens * 8f;
            }
            Pitch = Mathf.Clamp(p, -1f, 1f);
            Roll = Mathf.Clamp(r, -1f, 1f);

            float y = 0f;
            if (Input.GetKey(KeyCode.Q))
                y -= 1f;
            if (Input.GetKey(KeyCode.E))
                y += 1f;
            Yaw = y;

            if (Input.GetKey(KeyCode.LeftShift))
                Throttle = Mathf.MoveTowards(Throttle, 1f, Time.deltaTime * 0.45f);
            if (Input.GetKey(KeyCode.LeftControl))
                Throttle = Mathf.MoveTowards(Throttle, 0f, Time.deltaTime * 0.45f);
            if (Input.GetKeyDown(KeyCode.Alpha1))
                Flap = 0f;
            if (Input.GetKeyDown(KeyCode.Alpha2))
                Flap = 0.5f;
            if (Input.GetKeyDown(KeyCode.Alpha3))
                Flap = 1f;
            Brake = Input.GetKey(KeyCode.B) ? 1f : 0f;

            Collective = Throttle * 2f - 1f;
        }
    }
}
