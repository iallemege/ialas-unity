using UnityEngine;

namespace IALAS
{
    public class ChaseCam : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 3.2f, -14f);
        public float follow = 4f;
        public float look = 6f;

        private void LateUpdate()
        {
            if (target == null)
                return;
            Vector3 want = target.TransformPoint(offset);
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-follow * Time.deltaTime));
            Quaternion lookRot = Quaternion.LookRotation(target.position + target.up * 1.2f - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 1f - Mathf.Exp(-look * Time.deltaTime));
        }
    }
}
