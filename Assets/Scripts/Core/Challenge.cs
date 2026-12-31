using UnityEngine;

namespace Hpny
{
    [CreateAssetMenu(menuName = "HPNY/Challenge")]
    public class Challenge : ScriptableObject
    {
        public string scene;
        public string title;
        [Min(1)] public int maxPoints = 10;
        [Tooltip("Максимум для проверки порога контракта. 0 — без ограничения.")]
        [Min(0)] public int contractPointLimit;
        [Min(0)] public int timerSeconds;

        public int ContractPoints(int points) =>
            contractPointLimit > 0 ? Mathf.Min(points, contractPointLimit) : points;
    }
}
