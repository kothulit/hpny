using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class PotionLesson : MonoBehaviour
    {
        [Serializable]
        public class Team
        {
            public Button minus, plus;
            public TMP_Text pairs, recipes, summary, points;
        }

        [Serializable]
        public class Card
        {
            public TMP_Text title, verdict;
            public TMP_Text[] lines;
            public Button judge;
            public Image face;
        }

        public PotionBook book;
        public TMP_Text[] names, answers;
        public TMP_Text timer, pauseLabel;
        public Button pause, finish;
        public Team[] teams;
        public Card[] cards;
        public AudioSource sound;
        public AudioClip bubble, alarm;
        public RectTransform kettle;
        TournamentState data;
        PotionProgress Progress => data.potions;
        readonly string[] houses = new string[2];
        TMP_Text advance;
        Action save;
        Vector2 origin;

        public void Begin(TournamentPlan plan, TournamentState state, Action checkpoint, TMP_Text label)
        {
            data = state;
            save = checkpoint;
            advance = label;
            origin = kettle.anchoredPosition;
            data.step = Mathf.Clamp(data.step, 0, 4);
            if (data.potions == null || !data.potions.started)
                data.potions = new PotionProgress { started = true, remaining = plan.challenges[0].timerSeconds };
            pause.onClick.AddListener(Pause);
            finish.onClick.AddListener(() =>
            {
                if (!Ready()) EndCountdown();
            });
            for (int i = 0; i < 2; i++)
            {
                int team = i;
                houses[i] = plan.FindHouse(i == 0 ? data.left : data.right).title;
                teams[i].minus.onClick.AddListener(() => Adjust(team, -1));
                teams[i].plus.onClick.AddListener(() => Adjust(team, 1));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i].judge.onClick.AddListener(() => Judge(slot));
            }
        }

        public int Total(int team) => Progress.pairs[team] +
            (Progress.matched[team * 2] ? 3 : 0) + (Progress.matched[team * 2 + 1] ? 3 : 0);

        void Adjust(int team, int delta)
        {
            Progress.pairs[team] = Mathf.Clamp(Progress.pairs[team] + delta, 0, names.Length);
            Scores();
            sound.PlayOneShot(bubble);
            save();
        }

        void Scores()
        {
            for (int i = 0; i < 2; i++)
            {
                int n = Progress.pairs[i];
                var team = teams[i];
                team.pairs.text = $"{houses[i]}   {n} / 12";
                team.minus.interactable = n > 0;
                team.plus.interactable = n < 12;
                team.recipes.text = houses[i];
                team.summary.text = $"{houses[i]}\nПары  {n}    Зелья  {Total(i) - n}";
                team.points.text = $"+{Total(i)}";
            }
        }

        void Judge(int slot)
        {
            Progress.matched[slot] = !Progress.matched[slot];
            Verdict(slot);
            sound.PlayOneShot(bubble);
            save();
        }

        void Verdict(int slot)
        {
            bool ok = Progress.matched[slot];
            cards[slot].verdict.text = ok ? "+3" : "0";
            cards[slot].face.color = ok ? new Color32(94,246,155,255) : new Color32(221,214,255,255);
        }

        void Deal()
        {
            if (data.recipeOrder == null || data.recipeOrder.Length != 4)
            {
                var order = new[] { 0, 1, 2, 3 };
                for (int i = 3; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                data.recipeOrder = order;
                save();
            }
            for (int i = 0; i < cards.Length; i++)
            {
                var recipe = book.recipes[data.recipeOrder[i]];
                cards[i].title.text = recipe.title;
                for (int j = 0; j < recipe.doses.Length; j++)
                    cards[i].lines[j].text = book.Describe(recipe.doses[j]);
                Verdict(i);
            }
        }

        public void Display()
        {
            for (int i = 0; i < names.Length; i++)
            {
                var item = book.ingredients[i];
                names[i].text = answers[i].text = item.title;
                answers[i].text += $"   <color=#FFCE33>{item.vessel}</color>";
            }
            if (data.step == 0) advance.text = $"Старт   {Mathf.CeilToInt(Progress.remaining) / 60:00}:{Mathf.CeilToInt(Progress.remaining) % 60:00}";
            if (data.step == 1) Clock();
            if (data.step == 3) Deal();
            Scores();
            sound.PlayOneShot(bubble);
        }

        public bool Ready() => data.step != 1 || Progress.remaining <= 0;

        void Pause()
        {
            if (Ready()) return;
            Progress.paused = !Progress.paused;
            Clock();
            save();
        }

        void EndCountdown()
        {
            Progress.remaining = 0;
            Progress.paused = false;
            timer.transform.localScale = Vector3.one;
            Clock();
            sound.PlayOneShot(alarm);
            save();
        }

        void Clock()
        {
            int s = Mathf.CeilToInt(Progress.remaining);
            timer.text = $"{s / 60:00}:{s % 60:00}";
            timer.color = s <= 10 ? new Color32(255,127,116,255) : Color.white;
            pause.gameObject.SetActive(s > 0);
            finish.gameObject.SetActive(s > 0);
            pauseLabel.text = Progress.paused ? "Продолжить" : "Пауза";
            advance.transform.parent.gameObject.SetActive(s == 0);
        }

        void Update()
        {
            if (data.potions == null) return;
            kettle.anchoredPosition = origin + Vector2.up * (9 * Mathf.Sin(Time.unscaledTime * 3));
            if (Ready()) return;
            if (Keyboard.current?.tKey.wasPressedThisFrame == true) Pause();
            if (Progress.paused) return;
            int before = Mathf.CeilToInt(Progress.remaining);
            Progress.remaining = Mathf.Max(0, Progress.remaining - Time.unscaledDeltaTime);
            if (before <= 10) timer.transform.localScale = Vector3.one * (1 + .08f * Mathf.Repeat(Progress.remaining, 1));
            if (before == Mathf.CeilToInt(Progress.remaining)) return;
            if (Ready())
            {
                EndCountdown();
                return;
            }
            Clock();
            if (before % 5 == 1) save();
        }

        void OnApplicationQuit()
        {
            if (data?.potions != null && data.step == 1) save();
        }
    }
}
