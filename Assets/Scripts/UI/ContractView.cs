using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class ContractView : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public Button button;
            public TMP_Text title, condition, success, failure;
            public GameObject seal;
        }

        public Card[] cards;
        public TMP_Text chooser, subject;
        public AudioSource stamp;
        TournamentPlan plan;
        TournamentState data;
        Button confirm;

        public void Begin(TournamentPlan settings, TournamentState state, Button next, Action save)
        {
            plan = settings;
            data = state;
            confirm = next;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var rule = plan.contracts[i];
                card.title.text = rule.title;
                card.condition.text = rule.Condition;
                card.success.text = rule.threshold == 0 ? "Без риска" : $"Успех  +{rule.bonus}";
                card.failure.text = rule.threshold == 0 ? "Только ваши очки" : $"Провал  -{rule.penalty}";
                card.button.onClick.AddListener(() =>
                {
                    if (data.step != 1 || data.TrailingHouse == "") return;
                    data.pendingContract = rule.id;
                    stamp.Play();
                    Display();
                    save();
                });
            }
        }

        public void Display()
        {
            if (data.step == 0) return;
            var house = plan.FindHouse(data.TrailingHouse);
            chooser.text = house ? "Выбирает " + house.title : "Без контракта";
            subject.text = plan.challenges[data.round].title;
            confirm.interactable = !house || plan.FindContract(data.pendingContract);
            for (int i = 0; i < cards.Length; i++)
                cards[i].seal.SetActive(plan.contracts[i].id == data.pendingContract);
        }
    }
}
