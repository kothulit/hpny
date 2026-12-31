using System;
using UnityEngine;

namespace Hpny
{
    [CreateAssetMenu(menuName = "HPNY/Tournament plan")]
    public sealed class TournamentPlan : ScriptableObject
    {
        public string menu, selection, board, contract, victory;
        public House[] houses;
        public Challenge[] challenges;
        public MagicContract[] contracts = Array.Empty<MagicContract>();

        public MagicContract FindContract(string id) =>
            Array.Find(contracts, rule => rule && rule.id == id);

        public int IndexOf(string scene) =>
            Array.FindIndex(challenges, item => item.scene == scene);

        public TournamentState CreateSession(string scene)
        {
            int index = IndexOf(scene);
            var state = new TournamentState
            {
                left = houses[0].id,
                right = houses[1].id,
                scene = scene,
                round = scene == victory ? challenges.Length : Math.Max(0, index)
            };
            // Direct Play Mode preview of the contract tutorial.
            if (scene == contract)
            {
                state.round = 1;
                state.leftScore = 12;
                state.rightScore = 8;
            }
            return state;
        }

        public bool Supports(TournamentState state)
        {
            if (state == null || state.version != TournamentState.Version ||
                state.round < 0 || state.round > challenges.Length || state.step < 0 ||
                state.left == state.right || !FindHouse(state.left) || !FindHouse(state.right) ||
                state.results == null || state.recipeOrder == null)
                return false;

            if (state.scene == victory) return state.round == challenges.Length && state.step == 0;
            if (state.round == challenges.Length) return false;
            if (state.scene == selection) return state.round == 0 && state.step <= 1;
            if (state.scene == contract) return state.step <= 1;
            if (state.scene == board)
                return state.step == 0;
            return challenges[state.round].scene == state.scene;
        }

        public House FindHouse(string id) => Array.Find(houses, h => h.id == id);
    }
}
