using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class HerbologyQuiz : MonoBehaviour
    {
        [Serializable]
        public class Option
        {
            public CanvasGroup group;
            public Image panel, badge;
            public TMP_Text text;
            public GameObject check;
        }

        [Serializable]
        public class Team
        {
            public Image emblem;
            public TMP_Text title, score;
            public Button award;
            public GameObject plus, check;
        }

        public HerbologyBook book;
        public GameObject navigation, instruction, explanation, thinking;
        public RectTransform cheering;
        public TMP_Text number, prompt, fact, detail, nextLabel;
        public Image[] markers;
        public Option[] options;
        public Team[] teams;
        public Button next;
        public AudioSource pop;
        public Color paper = new Color32(255,241,211,255);
        public Color purple = new Color32(57,33,117,255);
        public Color mint = new Color32(117,244,169,255);
        public Color green = new Color32(17,84,54,255);
        public Color muted = new Color32(171,155,192,255);
        [Min(0)] public float jumpHeight = 48;

        TournamentState data;
        HerbologyProgress Quiz => data.herbology;
        Action save;
        Vector2 origin;
        float bounce;
        bool Last => Quiz.question == book.questions.Length - 1;

        public void Begin(TournamentPlan plan, TournamentState state, Action advance, Action checkpoint)
        {
            data = state;
            save = checkpoint;
            data.herbology ??= new HerbologyProgress();
            Quiz.question = Mathf.Clamp(Quiz.question, 0, book.questions.Length - 1);
            origin = cheering.anchoredPosition;
            next.onClick.AddListener(advance.Invoke);
            for (int i = 0; i < teams.Length; i++)
            {
                bool left = i == 0;
                var house = plan.FindHouse(left ? data.left : data.right);
                teams[i].title.text = house.title;
                teams[i].emblem.sprite = house.emblem;
                teams[i].award.onClick.AddListener(() => Toggle(left));
            }
        }

        // The last revealed question hands control back to SceneFlow for results.
        public bool AdvanceQuestion()
        {
            if (Quiz.revealed && Last) return false;
            if (Quiz.revealed) Quiz.Next();
            else
            {
                Quiz.revealed = true;
                bounce = .45f;
                pop.Play();
            }
            Display();
            save();
            return true;
        }

        void Toggle(bool left)
        {
            if (data.step != 1 || !Quiz.revealed) return;
            if (left)
            {
                Quiz.leftAwarded = !Quiz.leftAwarded;
                data.leftBase += Quiz.leftAwarded ? 1 : -1;
            }
            else
            {
                Quiz.rightAwarded = !Quiz.rightAwarded;
                data.rightBase += Quiz.rightAwarded ? 1 : -1;
            }
            Scores();
            pop.Play();
            save();
        }

        void Scores()
        {
            for (int i = 0; i < teams.Length; i++)
            {
                var team = teams[i];
                bool awarded = i == 0 ? Quiz.leftAwarded : Quiz.rightAwarded;
                team.score.text = (i == 0 ? data.leftBase : data.rightBase).ToString();
                team.award.gameObject.SetActive(Quiz.revealed);
                team.plus.SetActive(!awarded);
                team.check.SetActive(awarded);
            }
        }

        public void Display()
        {
            navigation.SetActive(data.step != 1);
            if (data.step == 0)
                GetComponent<SubjectResults>().activeContract.text = "Каждый верный ответ приносит одно очко";
            if (data.step != 1) return;
            var q = book.questions[Quiz.question];
            bool shown = Quiz.revealed;
            number.text = $"Вопрос {Quiz.question + 1} из {book.questions.Length}";
            prompt.text = q.prompt;
            fact.text = q.fact;
            detail.text = q.detail;
            instruction.SetActive(!shown);
            explanation.SetActive(shown);
            thinking.SetActive(!shown);
            cheering.gameObject.SetActive(shown);
            nextLabel.text = !shown ? "Показать ответ" : Last ? "К итогам" : "Следующий вопрос";
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].gameObject.SetActive(i < book.questions.Length);
                markers[i].color = i <= Quiz.question ? new Color32(255,218,52,255) : new Color32(116,99,173,255);
            }
            for (int i = 0; i < options.Length; i++)
            {
                bool right = shown && i == (int)q.correct;
                var o = options[i];
                o.text.text = q.answers[i];
                o.group.alpha = 1;
                o.panel.color = right ? mint : shown ? muted : paper;
                o.badge.color = right ? green : purple;
                o.check.SetActive(right);
            }
            Scores();
        }

        void Update()
        {
            if (bounce <= 0) return;
            bounce = Mathf.Max(0, bounce - Time.unscaledDeltaTime);
            cheering.anchoredPosition = origin + Vector2.up * (jumpHeight * Mathf.Sin(Mathf.PI * bounce / .45f));
        }
    }
}
