using UnityEngine;

namespace Prescript
{
    /// <summary>Locals around one area, driven together by Prescript events.</summary>
    public class BystanderGroup : MonoBehaviour
    {
        public Bystander[] members = new Bystander[0];
        [SerializeField] Transform player;

        public void StareAtPlayer()
        {
            foreach (var m in members) if (m) m.StareAt(player);
        }

        public void Release()
        {
            foreach (var m in members) if (m) m.Release();
        }
    }
}
