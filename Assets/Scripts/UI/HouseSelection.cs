using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class HouseSelection : MonoBehaviour
    {
        [SerializeField] HouseBanner[] banners;
        [SerializeField] TMP_Text prompt;
        [SerializeField] string firstTurn = "Выбирает первая команда";
        [SerializeField] string secondTurn = "Выбирает вторая команда";

        Button confirm;
        HouseBanner candidate;
        TournamentState state;
        bool Second => state.step == 1;
        bool Taken(HouseBanner banner) => Second && banner.House.id == state.left;

        public void Begin(TournamentState data, Button confirmButton)
        {
            state = data;
            confirm = confirmButton;
            foreach (var banner in banners) banner.Bind(Choose);
            Refresh();
        }

        void Choose(HouseBanner banner)
        {
            if (Taken(banner)) return;
            candidate = banner;
            Refresh();
        }

        void Refresh()
        {
            prompt.text = Second ? secondTurn : firstTurn;
            confirm.interactable = candidate != null;
            foreach (var banner in banners)
                banner.Show(Taken(banner), banner == candidate, Second ? 2 : 1);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || state == null) return;
            for (int i = 0; i < banners.Length; i++)
                if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Choose(banners[i]);

            int direction = keys.leftArrowKey.wasPressedThisFrame ? -1 :
                keys.rightArrowKey.wasPressedThisFrame ? 1 : 0;
            if (direction == 0) return;
            int index = candidate ? Array.IndexOf(banners, candidate) : direction > 0 ? -1 : 0;
            do index = (index + direction + banners.Length) % banners.Length;
            while (Taken(banners[index]));
            Choose(banners[index]);
        }

        public bool Back()
        {
            if (!Second) return false;
            candidate = Array.Find(banners, b => b.House.id == state.left);
            state.step = 0;
            Refresh();
            return true;
        }

        // Keep two valid, distinct IDs even at the intermediate save point.
        public bool Confirm()
        {
            if (!candidate || Taken(candidate)) return false;
            if (Second)
            {
                state.right = candidate.House.id;
                return true;
            }
            state.left = candidate.House.id;
            state.step = 1;
            if (state.left == state.right)
                state.right = Array.Find(banners, b => !Taken(b)).House.id;
            candidate = null;
            Refresh();
            return false;
        }
    }
}
