using System;
using UnityEngine;

namespace Hpny
{
    [Serializable]
    public sealed class TransformationGrades
    {
        [Serializable]
        public sealed class Grade
        {
            public int completion, penalty;
            public int Points => Mathf.Max(0, completion - penalty);
        }

        public Grade left = new Grade(), right = new Grade();
    }
}
