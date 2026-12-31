using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class SubjectResults : MonoBehaviour
    {
        [Serializable]
        public class Side
        {
            public TMP_Text title, points, adjustment, total;
            public Button minus, plus;
            public Image emblem;
        }

        public Side[] sides;
        public TMP_Text activeContract, scale;
        TournamentState data;
        TournamentPlan plan;
        int maximum;
        TransformationJudge judge;

        public void Begin(TournamentPlan settings, TournamentState state, Action save)
        {
            plan = settings;
            data = state;
            maximum = plan.challenges[data.round].maxPoints;
            scale.text = $"За предмет можно получить от 0 до {maximum} базовых очков";
            if (TryGetComponent(out judge))
            {
                judge.Begin(data, this, maximum, save);
                return;
            }
            for (int i = 0; i < sides.Length; i++)
            {
                bool left = i == 0;
                void Change(int delta)
                {
                    if (data.step != 2) return;
                    if (left) data.leftBase = Mathf.Clamp(data.leftBase + delta, 0, maximum);
                    else data.rightBase = Mathf.Clamp(data.rightBase + delta, 0, maximum);
                    Display();
                    save();
                }
                sides[i].minus.onClick.AddListener(() => Change(-1));
                sides[i].plus.onClick.AddListener(() => Change(1));
            }
        }

        public void Display()
        {
            if (TryGetComponent<TransformationJudge>(out var judge)) judge.Display();
            var rule = plan.FindContract(data.contract);
            activeContract.text = rule
                ? $"{plan.FindHouse(data.signer).title}   /   {rule.title}   /   {rule.Condition}   /   {rule.Outcome}"
                : "Равный счёт! Играем без контрактов";
            for (int i = 0; i < sides.Length; i++)
            {
                var side = sides[i];
                var house = plan.FindHouse(i == 0 ? data.left : data.right);
                int before = i == 0 ? data.leftScore : data.rightScore;
                int points = i == 0 ? data.leftBase : data.rightBase;
                int delta = data.Adjustment(plan, house.id, points);
                side.emblem.sprite = house.emblem;
                side.title.text = house.title;
                side.points.text = points.ToString();
                if (!judge)
                {
                    side.minus.interactable = points > 0;
                    side.plus.interactable = points < maximum;
                }
                side.adjustment.text = (rule && data.signer == house.id ? rule.title : "Без контракта") +
                    $"   {delta:+0;-0;0}";
                side.adjustment.color = delta < 0 ? new Color32(255,145,143,255) :
                    delta > 0 ? new Color32(110,255,164,255) : Color.white;
                side.total.text = $"Новый счёт   {before + points + delta}";
            }
        }
    }
}
