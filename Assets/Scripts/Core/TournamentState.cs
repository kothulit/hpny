using System;
using System.Collections.Generic;

namespace Hpny
{
    [Serializable]
    public sealed class RoundResult
    {
        public string scene;
        public int leftPoints, rightPoints;
        public int leftAdjustment, rightAdjustment;
        public string signer;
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
        public AstronomyProgress astronomy;
        public HerbologyProgress herbology, history;
        public SpellProgress spells;
        public QuidditchProgress quidditch;
        public TransformationGrades transformation;
        public DarkArtsProgress darkArts;
        public bool contractsExplained;
        public string signer = "", pendingContract = "";
        public int leftBase, rightBase;

        public string TrailingHouse => round == 0 || leftScore == rightScore
            ? "" : leftScore < rightScore ? left : right;

        public void StartSubject(TournamentPlan plan)
        {
            bool explain = !contractsExplained && TrailingHouse != "";
            Enter(explain ? plan.contract : plan.challenges[round].scene);
        }

        public void AfterInstructions(TournamentPlan plan)
        {
            if (TrailingHouse != "") Enter(plan.contract);
            step = 1;
        }

        public bool Sign(TournamentPlan plan)
        {
            if (scene != plan.contract || step != 1 || TrailingHouse == "" ||
                !plan.FindContract(pendingContract)) return false;
            signer = TrailingHouse;
            contract = pendingContract;
            pendingContract = "";
            Enter(plan.challenges[round].scene);
            step = 1;
            return true;
        }

        public int Adjustment(TournamentPlan plan, string house, int points)
        {
            if (round == 0 || signer != house || string.IsNullOrEmpty(contract)) return 0;
            var rule = plan.FindContract(contract);
            return rule ? rule.Adjustment(plan.challenges[round].ContractPoints(points)) : 0;
        }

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

            int leftDelta = Adjustment(plan, left, leftPoints);
            int rightDelta = Adjustment(plan, right, rightPoints);
            results.Add(new RoundResult
            {
                scene = source, leftPoints = leftPoints, rightPoints = rightPoints,
                leftAdjustment = leftDelta, rightAdjustment = rightDelta,
                signer = signer, contract = contract, recipeOrder = recipeOrder
            });
            leftScore += leftPoints + leftDelta;
            rightScore += rightPoints + rightDelta;
            leftBase = rightBase = 0;
            signer = pendingContract = "";
            contract = "";
            recipeOrder = Array.Empty<int>();
            potions = null;
            astronomy = null;
            herbology = history = null;
            spells = null;
            quidditch = null;
            transformation = null;
            darkArts = null;
            round++;
            Enter(round == plan.challenges.Length ? plan.victory : plan.board);
            return true;
        }
    }
}
