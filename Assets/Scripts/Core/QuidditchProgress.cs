using System;
using System.Collections.Generic;

namespace Hpny
{
    [Serializable]
    public sealed class QuidditchProgress
    {
        public const int Attempts = 5;
        public const int Points = 2;
        public int starter;
        public List<bool> throws = new List<bool>();
        public bool Finished => throws.Count >= 2 * Attempts;
        public int Turn => (starter + throws.Count) % 2;

        public bool CanThrow(int side) => !Finished && (throws.Count == 0 || side == Turn);

        public bool Record(int side, bool hit)
        {
            if (!CanThrow(side)) return false;
            if (throws.Count == 0) starter = side;
            throws.Add(hit);
            return true;
        }

        public bool Undo()
        {
            if (throws.Count == 0) return false;
            throws.RemoveAt(throws.Count - 1);
            return true;
        }

        public bool? Result(int side, int index)
        {
            int position = 2 * index + (side == starter ? 0 : 1);
            return position < throws.Count ? throws[position] : (bool?)null;
        }

        public int Score(int side)
        {
            int total = 0;
            for (int i = 0; i < Attempts; i++)
                if (Result(side, i) == true) total += Points;
            return total;
        }
    }
}
