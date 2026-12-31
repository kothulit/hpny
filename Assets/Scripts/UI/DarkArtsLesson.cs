using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Hpny
{
    [Serializable]
    public class DarkArtsProgress
    {
        public enum Phase { Ready, Drawing, Handoff, Original, Result }
        public Phase phase;
        public bool initialized;
        public int firstTeam, firstFear, turn;
        public float seconds;
        public string[] ink = new string[2];
    }

    public sealed class DarkArtsLesson : MonoBehaviour
    {
        public GameObject navigation, waiting, closed, opened, controls, review, handoff;
        public RectTransform board;
        public Image[] photos;
        public InkCanvas ink;
        public TMP_Text waitingTeam, drawingTeam, reviewingTeam, timer, revealLabel, pauseLabel;
        public Button ready, finish, pause, beginReview, reveal, undo, clear, brush, erase;
        public Button[] palette, sizes;
        public Image[] swatches;
        public float flightSeconds = .95f;
        TournamentState state;
        TournamentPlan plan;
        DarkArtsProgress game;
        Action save;
        Vector2 origin;
        float flight, sinceSave;
        bool paused;
        int selected;
        string House => plan.FindHouse(game.firstTeam == game.turn ? state.left : state.right).title;
        int Duration => plan.challenges[state.round].timerSeconds;
        bool Drawing => state.step == 1 && game.phase == DarkArtsProgress.Phase.Drawing;

        public void Begin(TournamentPlan settings, TournamentState data, Action advance, Action checkpoint)
        {
            state = data;
            plan = settings;
            save = checkpoint;
            // JsonUtility can hydrate an absent nested record as a non-null empty object.
            if (data.darkArts == null || !data.darkArts.initialized)
            {
                data.darkArts = new DarkArtsProgress
                {
                    initialized = true,
                    firstTeam = UnityEngine.Random.Range(0, 2),
                    firstFear = UnityEngine.Random.Range(0, 2),
                    seconds = Duration
                };
            }
            game = data.darkArts;
            origin = board.anchoredPosition;
            ready.onClick.AddListener(advance.Invoke);
            beginReview.onClick.AddListener(advance.Invoke);
            reveal.onClick.AddListener(advance.Invoke);
            finish.onClick.AddListener(Finish);
            pause.onClick.AddListener(() => { paused = !paused; Tools(); Checkpoint(); save(); });
            for (int i = 0; i < palette.Length; i++)
            {
                int index = i;
                palette[i].onClick.AddListener(() => { selected = index; ink.eraser = false; Tools(); });
            }
            for (int i = 0; i < sizes.Length; i++)
            {
                int index = i;
                sizes[i].onClick.AddListener(() => { ink.size = index; Tools(); });
            }
            brush.onClick.AddListener(() => { ink.eraser = false; Tools(); });
            erase.onClick.AddListener(() => { ink.eraser = true; Tools(); });
            undo.onClick.AddListener(ink.Undo);
            clear.onClick.AddListener(ink.Clear);
        }

        void Tools()
        {
            ink.Writable = Drawing && !paused;
            ink.color = swatches[selected].color;
            for (int i = 0; i < palette.Length; i++)
                palette[i].image.color = i == selected ? Color.yellow : Color.black;
            for (int i = 0; i < sizes.Length; i++)
                sizes[i].image.color = i == ink.size ? Color.yellow : Color.black;
            brush.image.color = ink.eraser ? Color.white : Color.yellow;
            erase.image.color = ink.eraser ? Color.yellow : Color.white;
            pauseLabel.text = paused ? "Продолжить" : "Пауза";
            clear.interactable = !paused;
            Clock();
        }

        void Clock()
        {
            int t = Mathf.CeilToInt(game.seconds);
            timer.text = paused ? "Пауза" : $"{t/60:00}:{t%60:00}";
            undo.interactable = !paused && ink.CanUndo;
        }

        void Picture()
        {
            for (int i = 0; i < photos.Length; i++)
                photos[i].gameObject.SetActive(i == (game.firstFear ^ game.turn));
        }

        public void Display()
        {
            navigation.SetActive(state.step != 1);
            if (state.step != 1) return;
            var phase = game.phase;
            bool before = phase == DarkArtsProgress.Phase.Original;
            bool watching = before || phase == DarkArtsProgress.Phase.Result;
            waiting.SetActive(phase == DarkArtsProgress.Phase.Ready);
            handoff.SetActive(phase == DarkArtsProgress.Phase.Handoff);
            review.SetActive(watching);
            controls.SetActive(Drawing);
            board.gameObject.SetActive(watching || Drawing);
            closed.SetActive(true);
            opened.SetActive(false);
            ready.gameObject.SetActive(true);
            waitingTeam.text = $"Ход {game.turn+1} из 2   /   {House}";
            ink.Writable = false;
            if (!watching && !Drawing) return;
            Picture();
            board.anchoredPosition = watching ? new Vector2(0, -5) : origin;
            board.localScale = Vector3.one * (watching ? 1.08f : 1f);
            board.localRotation = Quaternion.identity;
            ink.gameObject.SetActive(!before);
            if (!before) ink.Load(game.ink[game.turn]);
            if (Drawing)
            {
                drawingTeam.text = House + "   /   Риддикулус!";
                Tools();
            }
            else
            {
                reviewingTeam.text = House + (before ? "   /   До заклинания" : "   /   После заклинания");
                revealLabel.text = before ? "Показать рисунок" : game.turn == 0 ? "Второй боггарт" : "К оценкам";
            }
        }

        public bool Continue()
        {
            if (flight > 0 || Drawing) return true;
            switch (game.phase)
            {
                case DarkArtsProgress.Phase.Ready:
                    ready.gameObject.SetActive(false);
                    closed.SetActive(false);
                    opened.SetActive(true);
                    ink.gameObject.SetActive(false);
                    Picture();
                    board.localScale = Vector3.zero;
                    board.gameObject.SetActive(true);
                    flight = Mathf.Max(.1f, flightSeconds);
                    return true;
                case DarkArtsProgress.Phase.Handoff:
                    game.turn = 0;
                    game.phase = DarkArtsProgress.Phase.Original;
                    break;
                case DarkArtsProgress.Phase.Original:
                    game.phase = DarkArtsProgress.Phase.Result;
                    break;
                case DarkArtsProgress.Phase.Result:
                    if (game.turn == 1) return false;
                    game.turn = 1;
                    game.phase = DarkArtsProgress.Phase.Original;
                    break;
            }
            Display();
            save();
            return true;
        }

        public void Checkpoint()
        {
            if (Drawing && ink.Dirty) game.ink[game.turn] = ink.Encode();
        }

        void Finish()
        {
            if (!Drawing) return;
            Checkpoint();
            paused = false;
            if (game.turn == 0)
            {
                game.turn = 1;
                game.seconds = Duration;
                game.phase = DarkArtsProgress.Phase.Ready;
            }
            else game.phase = DarkArtsProgress.Phase.Handoff;
            Display();
            save();
        }

        void Update()
        {
            if (state == null || state.step != 1) return;
            if (flight > 0)
            {
                flight = Mathf.Max(0, flight - Time.unscaledDeltaTime);
                float t = Mathf.Clamp01(1 - flight / Mathf.Max(.1f, flightSeconds));
                float u = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, 1, t));
                board.anchoredPosition = Vector2.Lerp(Vector2.zero, origin, u) + Vector2.up * (92 * Mathf.Sin(Mathf.PI*u));
                board.localRotation = Quaternion.Euler(0, 0, -17 * (1-u));
                board.localScale = Vector3.one * u;
                if (flight == 0)
                {
                    game.phase = DarkArtsProgress.Phase.Drawing;
                    ink.size = 1;
                    ink.eraser = false;
                    selected = 1;
                    sinceSave = 0;
                    Display();
                    save();
                }
                return;
            }
            if (!Drawing || paused) return;
            game.seconds = Mathf.Max(0, game.seconds - Time.unscaledDeltaTime);
            if (game.seconds <= 0) { Finish(); return; }
            Clock();
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave >= 5)
            {
                sinceSave = 0;
                Checkpoint();
                save();
            }
        }
    }
}
