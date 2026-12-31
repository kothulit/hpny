using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class ScoreBoard : MonoBehaviour
    {
        [Serializable]
        public class Side
        {
            public Image shield, emblem;
            public TMP_Text title, score;
            public Button minus, plus;
        }

        public Side[] sides;
        public AudioSource sound;
        TournamentState data;
        Action save;

        public void Begin(TournamentPlan plan, TournamentState state, Action checkpoint)
        {
            data = state;
            save = checkpoint;
            for (int i = 0; i < sides.Length; i++)
            {
                int team = i;
                var house = plan.FindHouse(i == 0 ? state.left : state.right);
                var side = sides[i];
                side.shield.color = house.color;
                side.emblem.sprite = house.emblem;
                side.title.text = house.title;
                side.score.text = (i == 0 ? state.leftScore : state.rightScore).ToString();
                side.minus.onClick.AddListener(() => Change(team, -1));
                side.plus.onClick.AddListener(() => Change(team, 1));
            }
        }

        void Change(int team, int amount)
        {
            int value = team == 0 ? data.leftScore += amount : data.rightScore += amount;
            sides[team].score.text = value.ToString();
            sides[team].score.transform.localScale = Vector3.one * 1.12f;
            sound.Play();
            save();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.qKey.wasPressedThisFrame) Change(0, 1);
                if (keys.aKey.wasPressedThisFrame) Change(0, -1);
                if (keys.pKey.wasPressedThisFrame) Change(1, 1);
                if (keys.lKey.wasPressedThisFrame) Change(1, -1);
            }
            foreach (var side in sides)
                side.score.transform.localScale = Vector3.MoveTowards(side.score.transform.localScale, Vector3.one, Time.unscaledDeltaTime);
        }
    }
}
