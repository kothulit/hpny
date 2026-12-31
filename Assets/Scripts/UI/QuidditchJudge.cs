using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class QuidditchJudge : MonoBehaviour
    {
        [Serializable]
        public class Panel
        {
            public Image border;
            public Image[] attempts;
            public TMP_Text[] labels;
        }

        public Panel[] panels;
        public TMP_Text turn;
        public Button undo;
        public AudioSource goal;
        public Color hitColor = new Color32(123,250,184,255);
        public Color missColor = new Color32(255,145,155,255);
        public Color highlight = new Color32(255,217,47,255);
        public Color pending = new Color32(103,82,167,255);

        TournamentState data;
        TournamentPlan plan;
        SubjectResults results;
        Button next;
        Action save;
        QuidditchProgress Game => data.quidditch;
        public bool Finished => Game.Finished;

        public void Begin(TournamentPlan settings, TournamentState state, SubjectResults subject, Button advance, Action checkpoint)
        {
            plan = settings;
            data = state;
            results = subject;
            next = advance;
            save = checkpoint;
            data.step = Mathf.Min(data.step, 1);
            data.quidditch ??= new QuidditchProgress();
            Game.throws ??= new System.Collections.Generic.List<bool>();
            for (int i = 0; i < panels.Length; i++)
            {
                int side = i;
                results.sides[i].plus.onClick.AddListener(() => Record(side, true));
                results.sides[i].minus.onClick.AddListener(() => Record(side, false));
            }
            undo.onClick.AddListener(() =>
            {
                if (data.step == 1 && Game.Undo()) Refresh();
            });
        }

        void Record(int side, bool hit)
        {
            if (data.step != 1 || !Game.Record(side, hit)) return;
            if (hit) goal.Play();
            Refresh();
        }

        void Refresh()
        {
            Display();
            save();
        }

        public void Display()
        {
            if (data.step != 1) return;
            data.leftBase = Game.Score(0);
            data.rightBase = Game.Score(1);
            results.Display();
            next.gameObject.SetActive(Finished);
            undo.interactable = Game.throws.Count > 0;
            var house = plan.FindHouse(Game.Turn == 0 ? data.left : data.right);
            turn.text = Finished ? "Все броски выполнены" : Game.throws.Count == 0
                ? "Отметьте первый бросок любого факультета"
                : $"Бросает {house.title}   /   {Game.throws.Count / 2 + 1} из {QuidditchProgress.Attempts}";
            for (int i = 0; i < panels.Length; i++)
            {
                var panel = panels[i];
                var side = results.sides[i];
                side.plus.interactable = side.minus.interactable = Game.CanThrow(i);
                panel.border.color = Game.CanThrow(i) ? highlight : new Color32(14,6,40,255);
                for (int j = 0; j < QuidditchProgress.Attempts; j++)
                {
                    bool? hit = Game.Result(i, j);
                    panel.attempts[j].color = !hit.HasValue ? pending : hit.Value ? hitColor : missColor;
                    panel.labels[j].color = hit.HasValue ? new Color32(24,12,51,255) : Color.white;
                    panel.labels[j].text = !hit.HasValue ? (j+1).ToString() : hit.Value ? "+2" : "0";
                }
            }
        }
    }
}
