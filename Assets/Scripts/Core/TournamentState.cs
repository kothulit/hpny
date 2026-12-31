using System;
using System.Collections.Generic;

namespace Hpny
{
    [Serializable]
    public sealed class RoundResult
    {
        public string scene;
        public int leftPoints, rightPoints;
        public string contract;
        public int[] recipeOrder;
    }

    // Pure save data. No scene objects or ScriptableObject references.
    [Serializable]
    public sealed class TournamentState
    {
        public const int Version = 1;
        public int version = Version;
        public string left, right;
        public int leftScore, rightScore;
        public int round, step;
        public string scene;
        public string contract = "";
        public int[] recipeOrder = Array.Empty<int>();
        public List<RoundResult> results = new List<RoundResult>();

        public PotionProgress potions;

        public void Enter(string destination)
        {
            scene = destination;
            step = 0;
        }

        public bool Complete(TournamentPlan plan, string source, int leftPoints, int rightPoints)
        {
            if (scene != source || round >= plan.challenges.Length ||
                plan.challenges[round].scene != source || results.Exists(r => r.scene == source))
                return false;

            results.Add(new RoundResult
            {
                scene = source, leftPoints = leftPoints, rightPoints = rightPoints,
                contract = contract, recipeOrder = recipeOrder
            });
            leftScore += leftPoints;
            rightScore += rightPoints;
            contract = "";
            recipeOrder = Array.Empty<int>();
            potions = null;
            round++;
            Enter(round == plan.challenges.Length ? plan.victory : plan.board);
            return true;
        }
    }
}
