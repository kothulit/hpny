using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

namespace Hpny
{
    public sealed class SpellLesson : MonoBehaviour
    {
        [Serializable]
        public class Diagram
        {
            public WandStroke stroke, arrow;
            public RectTransform origin;
            public void Bind(Vector2[] path)
            {
                stroke.SetPath(path);
                arrow.SetPath(path);
                origin.anchoredPosition = path[0];
            }
        }

        [Serializable]
        public class Card
        {
            public int spell;
            public TMP_Text title, purpose;
            public Diagram diagram;
        }

        [Serializable]
        public class Pair { public GameObject before, after; }

        [Serializable]
        public class Team
        {
            public Image emblem;
            public TMP_Text title, score, review;
            public Button one, two;
        }

        public SpellBook book;
        public Card[] cards;
        public Pair[] illustrations;
        public Team[] teams;
        public Image[] markers;
        public GameObject navigation, guide, game, prompt, solution;
        public Button pause, skip, next;
        public TMP_Text timer, pauseLabel, number, situation, story, question, spellName, effect, instruction, nextLabel;
        public Diagram diagram;
        public WandStroke trail;
        public RectTransform spark;
        [Min(.25f)] public float traceSeconds = 1.8f;
        [Min(0)] public float repeatDelay = .55f;
        public AudioSource sound;
        public AudioClip chime;

        TournamentState data;
        SpellProgress Run => data.spells;
        Action save;
        int maximum, contractLimit;
        float elapsed;

        public void Begin(TournamentPlan plan, TournamentState state, Action advance, Action checkpoint)
        {
            data = state;
            save = checkpoint;
            var challenge = plan.challenges[state.round];
            maximum = challenge.maxPoints;
            contractLimit = challenge.contractPointLimit;
            if (data.spells == null || !data.spells.initialized)
                data.spells = new SpellProgress { initialized = true, remaining = challenge.timerSeconds };
            // Restore raw scores from older in-progress saves, including the review screen.
            if (!Run.fullPoints)
            {
                data.leftBase = Run.left;
                data.rightBase = Run.right;
                Run.fullPoints = true;
            }
            if (state.step == 1 && !Run.started && Run.remaining <= 0) Run.started = true;
            foreach (var card in cards)
            {
                var entry = book.spells[card.spell];
                card.title.text = entry.title;
                card.purpose.text = entry.purpose;
                card.diagram.Bind(entry.path);
            }
            for (int i = 0; i < teams.Length; i++)
            {
                var house = plan.FindHouse(i == 0 ? state.left : state.right);
                var side = teams[i];
                int sign = i == 0 ? 1 : -1;
                side.title.text = house.title;
                side.emblem.sprite = house.emblem;
                side.one.onClick.AddListener(() => Award(sign));
                side.two.onClick.AddListener(() => Award(2 * sign));
            }
            pause.onClick.AddListener(Pause);
            skip.onClick.AddListener(advance.Invoke);
            next.onClick.AddListener(advance.Invoke);
        }

        void Award(int value)
        {
            if (data.step != 1 || !Run.started || !Run.revealed) return;
            Run.Choose(value);
            Scores();
            sound.Play();
            save();
        }

        void Scores()
        {
            data.leftBase = Run.left;
            data.rightBase = Run.right;
            for (int i = 0; i < teams.Length; i++)
            {
                var team = teams[i];
                team.score.text = (i == 0 ? Run.left : Run.right).ToString();
                int selected = i == 0 ? Run.award : -Run.award;
                Highlight(team.one, selected == 1);
                Highlight(team.two, selected == 2);
            }
        }

        void Highlight(Button button, bool selected)
        {
            button.gameObject.SetActive(Run.revealed);
            button.targetGraphic.color = selected ? new Color32(255,208,41,255) : new Color32(133,245,193,255);
        }

        public void Display()
        {
            navigation.SetActive(data.step != 1);
            if (data.step == 0)
            {
                var subject = GetComponent<SubjectResults>();
                subject.activeContract.text = "У вас 2 минуты на запоминание жестов и названий.";
                subject.scale.text = $"За игру можно набрать до {maximum} очков. Для контракта учитываем до {contractLimit}.";
            }
            if (data.step == 2)
            {
                foreach (var team in teams) team.review.text = "Базовые очки";
            }
            if (data.step != 1) return;
            guide.SetActive(!Run.started);
            game.SetActive(Run.started);
            if (!Run.started)
            {
                Clock();
                return;
            }
            int index = Run.index;
            bool show = Run.revealed;
            var entry = book.spells[index];
            prompt.SetActive(!show);
            solution.SetActive(show);
            number.text = $"Ситуация {index+1} из {book.spells.Length}";
            for (int i = 0; i < illustrations.Length; i++)
            {
                illustrations[i].before.SetActive(i == index && !show);
                illustrations[i].after.SetActive(i == index && show);
                markers[i].color = i <= index ? new Color32(255,218,52,255) : new Color32(116,99,173,255);
            }
            situation.text = entry.situation;
            story.text = entry.story;
            question.text = entry.question;
            spellName.text = entry.title;
            effect.text = entry.effect;
            instruction.text = entry.instruction;
            nextLabel.text = !show ? "Показать ответ" : index == book.spells.Length-1 ? "К итогам" : "Дальше";
            if (show)
            {
                elapsed = 0;
                diagram.Bind(entry.path);
                trail.SetPath(entry.path);
                spark.anchoredPosition = trail.Trace(0);
            }
            Scores();
        }

        public bool ContinueLesson()
        {
            if (!Run.started)
            {
                Run.started = true;
                Run.paused = false;
                Run.remaining = 0;
            }
            else if (!Run.revealed)
            {
                Run.revealed = true;
                sound.Play();
            }
            else
            {
                if (Run.index == book.spells.Length-1) return false;
                Run.index++;
                Run.award = 0;
                Run.revealed = false;
            }
            Display();
            save();
            return true;
        }

        void Clock()
        {
            int seconds = Mathf.CeilToInt(Run.remaining);
            timer.text = $"{seconds/60:00}:{seconds%60:00}";
            pauseLabel.text = Run.paused ? "Продолжить" : "Пауза";
        }

        void Pause()
        {
            if (data.step != 1 || Run.started) return;
            Run.paused = !Run.paused;
            Clock();
            save();
        }

        void Update()
        {
            if (data.step != 1 || Run == null) return;
            if (!Run.started)
            {
                if (Keyboard.current?.tKey.wasPressedThisFrame == true) Pause();
                if (Run.paused) return;
                int before = Mathf.CeilToInt(Run.remaining);
                Run.remaining = Mathf.Max(0, Run.remaining - Time.unscaledDeltaTime);
                if (Run.remaining <= 0)
                {
                    sound.PlayOneShot(chime);
                    ContinueLesson();
                }
                else if (before != Mathf.CeilToInt(Run.remaining))
                {
                    Clock();
                    if (before % 5 == 1) save();
                }
            }
            else if (Run.revealed)
            {
                elapsed = (elapsed + Time.unscaledDeltaTime) % (traceSeconds + repeatDelay);
                spark.anchoredPosition = trail.Trace(Mathf.Clamp01(elapsed / traceSeconds));
            }
        }

        void OnApplicationQuit()
        {
            if (data != null && data.step == 1 && Run != null) save();
        }
    }
}
