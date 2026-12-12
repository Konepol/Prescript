using UnityEngine;

namespace Prescript
{
    /// <summary>Keeps an object (the rain emitter) above a target without inheriting its rotation.</summary>
    public class FollowPosition : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 12f, 0f);

        void LateUpdate()
        {
            if (target) transform.position = target.position + offset;
        }
    }
}
