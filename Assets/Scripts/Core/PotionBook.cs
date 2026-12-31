using System;
using UnityEngine;

namespace Hpny
{
    [Serializable]
    public class PotionProgress
    {
        public float remaining;
        public bool started, paused;
        public int[] pairs = new int[2];
        public bool[] matched = new bool[4];
    }

    [CreateAssetMenu(menuName = "HPNY/Potion book")]
    public sealed class PotionBook : ScriptableObject
    {
        [Serializable] public class Ingredient { public string title; public int vessel; public string contents; }
        [Serializable] public class Dose { public int vessel, ml; }
        [Serializable] public class Recipe { public string title; public Dose[] doses; }
        public Ingredient[] ingredients;
        public Recipe[] recipes;

        public string Describe(Dose dose) =>
            Array.Find(ingredients, item => item.vessel == dose.vessel).title + "   " + dose.ml + " мл";
    }
}
