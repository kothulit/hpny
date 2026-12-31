using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class TransformationJudge : MonoBehaviour
    {
        [Serializable]
        public class Panel
        {
            public TMP_Text completion, penalty;
            public Button reducePenalty, addPenalty;
        }

        public Panel[] panels;
        public AudioSource stopSignal;
        TournamentState state;
        SubjectResults results;
        Action save;
        int limit;
        int previousStep = -1;

        public void Begin(TournamentState data, SubjectResults subject, int maximum, Action checkpoint)
        {
            state = data;
            results = subject;
            limit = maximum;
            save = checkpoint;
            if (state.transformation?.left == null || state.transformation.right == null)
            {
                state.transformation = new TransformationGrades();
                state.transformation.left.completion = state.leftBase;
                state.transformation.right.completion = state.rightBase;
            }

            for (int i = 0; i < panels.Length; i++)
            {
                int team = i;
                results.sides[i].minus.onClick.AddListener(() => Change(team, false, -1));
                results.sides[i].plus.onClick.AddListener(() => Change(team, false, 1));
                panels[i].reducePenalty.onClick.AddListener(() => Change(team, true, -1));
                panels[i].addPenalty.onClick.AddListener(() => Change(team, true, 1));
            }
        }

        TransformationGrades.Grade Grade(int i) =>
            i == 0 ? state.transformation.left : state.transformation.right;

        void Change(int i, bool penalty, int delta)
        {
            if (state.step != 2 || state.transformation == null) return;
            var grade = Grade(i);
            if (penalty) grade.penalty = Mathf.Clamp(grade.penalty + delta, 0, limit);
            else grade.completion = Mathf.Clamp(grade.completion + delta, 0, limit);
            results.Display();
            save();
        }

        public void Display()
        {
            if (previousStep == 1 && state.step == 2) stopSignal.Play();
            previousStep = state.step;
            if (state.step != 2) return;
            state.leftBase = Grade(0).Points;
            state.rightBase = Grade(1).Points;
            for (int i = 0; i < panels.Length; i++)
            {
                var grade = Grade(i);
                var panel = panels[i];
                panel.completion.text = grade.completion.ToString();
                panel.penalty.text = grade.penalty.ToString();
                panel.reducePenalty.interactable = grade.penalty > 0;
                panel.addPenalty.interactable = grade.penalty < limit;
                results.sides[i].minus.interactable = grade.completion > 0;
                results.sides[i].plus.interactable = grade.completion < limit;
            }
        }
    }
}
