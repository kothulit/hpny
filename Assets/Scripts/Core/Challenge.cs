using UnityEngine;

namespace Hpny
{
    [CreateAssetMenu(menuName = "HPNY/Challenge")]
    public class Challenge : ScriptableObject
    {
        public string scene;
        public string title;
        [Min(1)] public int maxPoints = 10;
        [Min(0)] public int timerSeconds;
    }
}
