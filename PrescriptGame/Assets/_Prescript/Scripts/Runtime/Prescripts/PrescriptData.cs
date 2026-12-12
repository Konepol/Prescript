using System;
using UnityEngine;

namespace Prescript
{
    public enum PrescriptType { Normal, Odd, Restraint, Punish, Endure, Final }

    /// <summary>What a slip says. The scene-side <see cref="PrescriptStep"/> says where and how it is checked.</summary>
    [CreateAssetMenu(menuName = "Prescript/Prescript Data", fileName = "Prescript")]
    public class PrescriptData : ScriptableObject
    {
        public string id = "P1";
        [TextArea(2, 4)] public string slipTextEn = "";
        [Tooltip("Thai text. Shown once a Thai font asset is set up (Day 1 Thai rendering test).")]
        [TextArea(2, 4)] public string slipTextTh = "";
        public PrescriptType type = PrescriptType.Odd;
        public float deadlineSeconds = 60f;
        [Tooltip("Can the player hold Tear on this slip? Only P4–P6.")]
        public bool tearable;
    }

    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        [TextArea(1, 3)] public string text;
        public float seconds;

        public DialogueLine(string speaker, string text, float seconds = 2.5f)
        {
            this.speaker = speaker;
            this.text = text;
            this.seconds = seconds;
        }
    }
}
