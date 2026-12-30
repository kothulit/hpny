using UnityEngine;

namespace Hpny
{
    [CreateAssetMenu(menuName = "HPNY/House")]
    public sealed class House : ScriptableObject
    {
        public string id;
        public string title;
        public Color color;
        public Sprite emblem;
    }
}
