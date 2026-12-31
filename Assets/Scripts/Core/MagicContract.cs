using UnityEngine;

namespace Hpny
{
    [CreateAssetMenu(menuName = "HPNY/Magic contract")]
    public sealed class MagicContract : ScriptableObject
    {
        public string id, title;
        [Min(0)] public int threshold, bonus, penalty;
        public int Adjustment(int points) => points >= threshold ? bonus : -penalty;
        public string Condition => threshold == 0 ? "Без условий" : $"От {threshold} очков";
        public string Outcome => threshold == 0 ? "Без риска" : $"+{bonus} или -{penalty}";
    }
}
