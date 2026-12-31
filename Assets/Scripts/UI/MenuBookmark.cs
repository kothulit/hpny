using TMPro;
using UnityEngine;

namespace Hpny
{
    public sealed class MenuBookmark : MonoBehaviour
    {
        [SerializeField] GameObject card;
        [SerializeField] TMP_Text subject, left, score, right;

        public void Display(TournamentPlan plan, TournamentState saved, bool confirmNew)
        {
            card.SetActive(saved != null && !confirmNew);
            if (!card.activeSelf) return;

            subject.text = saved.scene == plan.victory ? "Турнир завершён"
                : saved.scene == plan.selection ? "Выбор факультетов"
                : saved.scene == plan.contract ? "Запретная магия"
                : plan.challenges[saved.round].title;
            left.text = plan.FindHouse(saved.left).title;
            right.text = plan.FindHouse(saved.right).title;
            score.text = $"{saved.leftScore} : {saved.rightScore}";
        }
    }
}
