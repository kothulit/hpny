using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class HouseBanner : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] House house;
        [SerializeField] Button button;
        [SerializeField] RectTransform artwork;
        [SerializeField] GameObject highlight, marks, badge, check;
        [SerializeField] Image badgeFill;
        [SerializeField] TMP_Text badgeText;
        [SerializeField] Color chosenColor = Color.yellow, lockedColor = Color.white;
        [SerializeField] float lift = 9, hoverScale = 1.025f;

        public House House => house;
        bool hovered, chosen;
        Vector2 origin;
        Vector3 scale;

        public void Bind(Action<HouseBanner> select)
        {
            origin = artwork.anchoredPosition;
            scale = artwork.localScale;
            button.onClick.AddListener(() => select(this));
        }

        public void Show(bool locked, bool selected, int team)
        {
            chosen = selected;
            button.interactable = !locked;
            highlight.SetActive(selected);
            marks.SetActive(selected);
            badge.SetActive(locked || selected);
            check.SetActive(locked);
            badgeText.text = locked ? "    Команда 1" : $"Команда {team}";
            badgeFill.color = locked ? lockedColor : chosenColor;
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        void Update()
        {
            bool focus = hovered && button.interactable;
            float t = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            artwork.localScale = Vector3.Lerp(artwork.localScale, focus ? scale * hoverScale : scale, t);
            artwork.anchoredPosition = Vector2.Lerp(artwork.anchoredPosition,
                origin + Vector2.up * (chosen || focus ? lift : 0), t);
        }
    }
}
