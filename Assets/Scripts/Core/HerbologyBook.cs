using System;
using UnityEngine;

namespace Hpny
{
    [Serializable]
    public sealed class HerbologyProgress
    {
        public int question;
        public bool revealed, bonusIntro;
        public bool leftAwarded, rightAwarded;

        public void Next()
        {
            question++;
            revealed = leftAwarded = rightAwarded = false;
        }
    }

    [CreateAssetMenu(menuName = "HPNY/Herbology book")]
    public sealed class HerbologyBook : ScriptableObject
    {
        public enum Choice { А, Б, В, Г }

        [Serializable]
        public class Question
        {
            [TextArea] public string prompt;
            public string[] answers = new string[4];
            public Choice correct;
            public string fact, detail;
        }

        public Question[] questions;
    }
}
