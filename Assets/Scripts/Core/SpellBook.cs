using System;
using UnityEngine;

namespace Hpny
{
    [Serializable]
    public sealed class SpellProgress
    {
        public bool initialized, started, paused, revealed;
        public bool fullPoints;
        public float remaining;
        public int index, left, right;
        // Signed award for the current situation. Positive = left, negative = right.
        public int award;

        public void Choose(int choice)
        {
            if (!started || !revealed || choice == 0 || Math.Abs(choice) > 2) return;
            left -= Math.Max(0, award);
            right -= Math.Max(0, -award);
            award = choice == award ? 0 : choice;
            left += Math.Max(0, award);
            right += Math.Max(0, -award);
        }
    }

    [CreateAssetMenu(menuName = "HPNY/Spell book")]
    public sealed class SpellBook : ScriptableObject
    {
        [Serializable]
        public class Spell
        {
            public string title, purpose, situation;
            [TextArea] public string story;
            public string question, effect;
            [TextArea] public string instruction;
            public Vector2[] path;
        }

        public Spell[] spells;
    }
}
