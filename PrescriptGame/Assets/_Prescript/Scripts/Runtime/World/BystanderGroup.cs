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

        /// <summary>The Prescript here went right: they go home after a moment.</summary>
        public void GoHomeSoon()
        {
            foreach (var m in members) if (m) m.GoHome(Random.Range(3f, 6f));
        }

        /// <summary>It went wrong: they stare a while longer, then go home.</summary>
        public void GoHomeAfterStaring()
        {
            foreach (var m in members) if (m) m.GoHome(Random.Range(8f, 12f));
        }
    }
}
