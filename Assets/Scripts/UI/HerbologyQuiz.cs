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
        public HistoryBonus history;
        public GameObject questionPage;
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
        HerbologyProgress Quiz => history ? data.history : data.herbology;
        bool Bonus => history && Quiz.question >= history.firstBonus;
        int Value => Bonus ? 2 : 1;
        Action save;
        Vector2 origin;
        float bounce;
        bool Last => Quiz.question == book.questions.Length - 1;

        public void Begin(TournamentPlan plan, TournamentState state, Action advance, Action checkpoint)
        {
            data = state;
            save = checkpoint;
            if (history)
            {
                data.history ??= new HerbologyProgress();
                history.start.onClick.AddListener(advance.Invoke);
            }
            else data.herbology ??= new HerbologyProgress();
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
            if (Quiz.bonusIntro) Quiz.bonusIntro = false;
            else if (Quiz.revealed)
            {
                Quiz.Next();
                Quiz.bonusIntro = history && Quiz.question == history.firstBonus;
            }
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
            if (data.step != 1 || Quiz.bonusIntro || !Quiz.revealed) return;
            if (left)
            {
                Quiz.leftAwarded = !Quiz.leftAwarded;
                data.leftBase += Quiz.leftAwarded ? Value : -Value;
            }
            else
            {
                Quiz.rightAwarded = !Quiz.rightAwarded;
                data.rightBase += Quiz.rightAwarded ? Value : -Value;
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
                if (history) history.awards[i].text = "+" + Value;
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
            if (history)
            {
                questionPage.SetActive(!Quiz.bonusIntro);
                history.gameObject.SetActive(Quiz.bonusIntro);
                if (Quiz.bonusIntro) return;
            }
            var q = book.questions[Quiz.question];
            bool shown = Quiz.revealed;
            int index = Bonus ? Quiz.question - history.firstBonus : Quiz.question;
            int count = !history ? book.questions.Length :
                Bonus ? book.questions.Length - history.firstBonus : history.firstBonus;
            number.text = (Bonus ? "Бонусный вопрос" : "Вопрос") + $" {index + 1} из {count}";
            prompt.text = q.prompt;
            fact.text = q.fact;
            detail.text = q.detail;
            instruction.SetActive(!shown);
            explanation.SetActive(shown);
            thinking.SetActive(!shown);
            cheering.gameObject.SetActive(shown);
            nextLabel.text = !shown ? "Показать ответ" : Last ? "К итогам" :
                history && Quiz.question + 1 == history.firstBonus ? "Далее" : "Следующий вопрос";
            if (history)
            {
                markers[0].transform.parent.gameObject.SetActive(!Bonus);
                history.bonusMarkers[0].transform.parent.gameObject.SetActive(Bonus);
            }
            var dots = Bonus ? history.bonusMarkers : markers;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].gameObject.SetActive(i < count);
                dots[i].color = i <= index ? new Color32(255,218,52,255) : new Color32(116,99,173,255);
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
