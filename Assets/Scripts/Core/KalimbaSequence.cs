using System;
using UnityEngine;

namespace Hpny
{
    [Serializable]
    public sealed class AstronomyProgress
    {
        public enum Phase { Ready, Playing, Finished }
        public Phase phase;
        public int turn; // 0 = demonstration, 1 = left, 2 = right
        public float elapsed;
        public bool paused;
        public int leftErrors, rightErrors;
    }

    [CreateAssetMenu(menuName = "HPNY/Kalimba sequence")]
    public sealed class KalimbaSequence : ScriptableObject
    {
        [Serializable]
        public class Beat
        {
            public string first, second;
            [Tooltip("Время до следующего шага в секундах. При нуле используется общий интервал.")]
            [Min(0)] public float seconds;
            public string Label => string.IsNullOrEmpty(second) ? first : $"({first}-{second})";
            public bool Contains(string note) => note == first || note == second;
        }

        [Min(.25f)] public float secondsPerStep = 1.5f;
        [Min(0)] public float countIn = 3;
        [Min(0)] public float repeatGap = 2;
        public Beat[] steps;
        public float Interval(int i) => steps[i].seconds > 0 ? steps[i].seconds : secondsPerStep;

        public float Duration
        {
            get
            {
                float total = 0;
                for (int i = 0; i < steps.Length; i++) total += Interval(i);
                return total;
            }
        }

        public int Locate(float time, out float phase)
        {
            phase = 0;
            if (time < 0) return -1;
            float start = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                float length = Interval(i);
                if (time < start + length)
                {
                    phase = (time - start) / length;
                    return i;
                }
                start += length;
            }
            return steps.Length;
        }

        public string TabLine(int start, int end, int active)
        {
            var line = new System.Text.StringBuilder();
            for (int i = start; i < Mathf.Min(end, steps.Length); i++)
            {
                if (i > start) line.Append("   ");
                if (i == active) line.Append("<color=#FFDC35>");
                line.Append(steps[i].Label);
                if (i == active) line.Append("</color>");
            }
            return line.ToString();
        }
    }
}
