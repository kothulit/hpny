using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Phase = Hpny.AstronomyProgress.Phase;

namespace Hpny
{
    public sealed class AstronomyLesson : MonoBehaviour
    {
        public KalimbaSequence sequence;
        public KalimbaStar[] stars;
        public Image[] markers;
        public TMP_Text firstLine, secondLine;
        [Min(1)] public int lineBreak = 8;
        public GameObject navigation;
        public TMP_Text team, points, caption, counter, step, pauseLabel, nextLabel;
        public Image emblem;
        public Button pause, finish, mistake, undo, next;
        public TMP_Text leftReview, rightReview;
        public AudioSource bell;

        TournamentState data;
        TournamentPlan plan;
        Action save;
        int limit, trainingSeconds;
        int lastStep = -2, lastSecond = -1;
        AstronomyProgress Run => data.astronomy;
        bool Training => Run.turn == 0;
        int Errors => Run.turn == 1 ? Run.leftErrors : Run.rightErrors;
        public bool ReadyForResults => Run.turn == 2 && Run.phase == Phase.Finished;

        public void Begin(TournamentPlan settings, TournamentState state, Action advance, Action checkpoint)
        {
            plan = settings;
            data = state;
            save = checkpoint;
            data.astronomy ??= new AstronomyProgress();
            var challenge = plan.challenges[data.round];
            trainingSeconds = challenge.timerSeconds;
            limit = challenge.maxPoints;
            if (Run.phase == Phase.Playing) Run.paused = true;
            pause.onClick.AddListener(TogglePause);
            finish.onClick.AddListener(EndTurn);
            next.onClick.AddListener(advance.Invoke);
            mistake.onClick.AddListener(() => Adjust(1));
            undo.onClick.AddListener(() => Adjust(-1));
        }

        public void Display()
        {
            navigation.SetActive(data.step != 1);
            if (data.step == 2)
            {
                leftReview.text = $"Ошибки   {Run.leftErrors}     /     Базовые очки";
                rightReview.text = $"Ошибки   {Run.rightErrors}     /     Базовые очки";
            }
            if (data.step != 1) return;
            bool playing = Run.phase == Phase.Playing;
            var house = plan.FindHouse(Run.turn == 2 ? data.right : data.left);
            team.text = Training ? "Тренировка" : house.title;
            emblem.gameObject.SetActive(!Training);
            emblem.sprite = house.emblem;
            caption.text = Training ? "Осталось" : "Ошибки";
            pause.gameObject.SetActive(playing);
            finish.gameObject.SetActive(playing);
            next.gameObject.SetActive(!playing);
            pauseLabel.text = Run.paused ? "Продолжить" : "Пауза";
            nextLabel.text = Run.phase == Phase.Ready ? "Начать тренировку" : ReadyForResults
                ? "К итогам" : "Старт   /   " + plan.FindHouse(Training ? data.left : data.right).title;
            mistake.gameObject.SetActive(!Training);
            undo.gameObject.SetActive(!Training);
            RefreshScore();
            lastSecond = lastStep = -2;
            Draw();
        }

        void RefreshScore()
        {
            if (Training)
            {
                points.text = "Оба факультета";
                return;
            }
            int score = Mathf.Max(0, limit - Errors);
            if (Run.turn == 1) data.leftBase = score;
            else data.rightBase = score;
            points.text = "Очки   " + score;
            counter.text = Errors.ToString();
            undo.interactable = Errors > 0;
        }

        public void Continue()
        {
            if (Run.phase == Phase.Playing || ReadyForResults) return;
            if (Run.phase == Phase.Finished) Run.turn++;
            Run.phase = Phase.Playing;
            Run.elapsed = 0;
            Run.paused = false;
            Display();
            save();
        }

        void TogglePause()
        {
            if (Run.phase != Phase.Playing) return;
            Run.paused = !Run.paused;
            pauseLabel.text = Run.paused ? "Продолжить" : "Пауза";
            save();
        }

        void Adjust(int delta)
        {
            if (Training || data.step != 1) return;
            int count = Mathf.Max(0, Errors + delta);
            if (Run.turn == 1) Run.leftErrors = count;
            else Run.rightErrors = count;
            RefreshScore();
            save();
        }

        void EndTurn()
        {
            if (Run.phase != Phase.Playing) return;
            Run.paused = false;
            Run.phase = Phase.Finished;
            Display();
            bell.Play();
            save();
        }

        void Update()
        {
            if (data.step != 1 || Run == null) return;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.tKey.wasPressedThisFrame) TogglePause();
                if (keys.eKey.wasPressedThisFrame) Adjust(1);
                if (keys.backspaceKey.wasPressedThisFrame) Adjust(-1);
            }
            if (Run.phase != Phase.Playing || Run.paused) return;
            float previous = Run.elapsed;
            Run.elapsed += Time.unscaledDeltaTime;
            if (Run.elapsed >= (Training ? trainingSeconds : sequence.countIn + sequence.Duration))
            {
                EndTurn();
                return;
            }
            Draw();
            if ((int)previous != (int)Run.elapsed) save();
        }

        void Draw()
        {
            bool playing = Run.phase == Phase.Playing;
            float t = Training ? Run.elapsed % (sequence.Duration + sequence.repeatGap)
                              : Run.elapsed - sequence.countIn;
            int index = sequence.Locate(t, out float phase);
            int count = sequence.steps.Length;
            int second = Mathf.CeilToInt(Training ? trainingSeconds - Run.elapsed : -t);
            if (index != lastStep || lastSecond != second)
            {
                if (Training) counter.text = $"{second / 60:00}:{second % 60:00}";
                step.text = !playing ? (Run.phase == Phase.Ready ? "Готовы?" : "Завершено")
                    : t < 0 ? $"Старт через {second}" : index >= count ? "Повтор"
                    : $"Шаг {index + 1} из {count}";
                for (int i = 0; i < markers.Length; i++)
                {
                    markers[i].gameObject.SetActive(i < count);
                    markers[i].color = playing && i <= index && index < count
                        ? new Color32(255,221,57,255) : new Color32(121,100,189,255);
                }
                if (index != lastStep)
                {
                    int active = playing ? index : -1;
                    firstLine.text = sequence.TabLine(0, lineBreak, active);
                    secondLine.text = sequence.TabLine(lineBreak, count, active);
                }
                lastStep = index;
                lastSecond = second;
            }

            var current = playing && index >= 0 && index < count ? sequence.steps[index] : null;
            int following = index < 0 || index >= count ? 0 : index + 1;
            var upcoming = playing && following < count ? sequence.steps[following] : null;
            float glow = t < 0 ? Mathf.Clamp01(1 + t / sequence.Interval(0))
                : index >= count ? Mathf.Clamp01((t - sequence.Duration) / Mathf.Max(.01f, sequence.repeatGap))
                : .58f + .42f * phase;
            float burst = .72f + .28f * Mathf.Exp(-phase * 7);
            foreach (var star in stars)
                star.SetCue(upcoming != null && upcoming.Contains(star.note) ? glow : 0,
                            current != null && current.Contains(star.note) ? burst : 0);
        }

        void OnApplicationQuit()
        {
            if (data != null && data.step == 1 && Run != null) save();
        }
    }
}
