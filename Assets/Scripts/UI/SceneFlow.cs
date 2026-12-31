using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class SceneFlow : MonoBehaviour
    {
        [Serializable]
        public class Screen
        {
            public GameObject root;
            public string action;
        }

        [SerializeField] TournamentPlan plan;
        [SerializeField] Screen[] screens;
        [SerializeField] Button next, secondary;
        [SerializeField] TMP_Text nextLabel, secondaryLabel, footer, status;
        [SerializeField] TMP_Text boardCaption;
        [SerializeField] GameObject practiceBadge;

        TournamentState Data => TournamentSession.State;
        internal Button TestNext => next;
        internal TournamentPlan TestPlan => plan;
        string scene;
        bool leaving, confirmNew, retrySave;
        TournamentState saved;
        HouseSelection selection;
        PotionLesson lesson;
        ScoreBoard board;
        ContractView contracts;
        SubjectResults subject;
        AstronomyLesson astronomy;
        HerbologyQuiz herbology;
        SpellLesson spells;
        QuidditchJudge quidditch;
        DarkArtsLesson darkArts;
        VictoryCeremony ceremony;

        void Awake()
        {
            scene = gameObject.scene.name;
            TournamentSession.OnSceneOpened(plan, scene);
            if (scene == plan.menu) saved = TournamentSession.Resume(plan);

            practiceBadge.SetActive(TournamentSession.Practice);
            next.onClick.AddListener(Advance);
            secondary.onClick.AddListener(Secondary);
            if (TryGetComponent(out board)) board.Begin(plan, Data, () => Persist());
            if (TryGetComponent(out lesson)) lesson.Begin(plan, Data, () => Persist(), nextLabel);
            if (TryGetComponent(out contracts)) contracts.Begin(plan, Data, next, () => Persist());
            if (TryGetComponent(out subject)) subject.Begin(plan, Data, () => Persist());
            if (TryGetComponent(out astronomy)) astronomy.Begin(plan, Data, Advance, () => Persist());
            if (TryGetComponent(out herbology)) herbology.Begin(plan, Data, Advance, () => Persist());
            if (TryGetComponent(out spells)) spells.Begin(plan, Data, Advance, () => Persist());
            if (TryGetComponent(out quidditch)) quidditch.Begin(plan, Data, subject, next, () => Persist());
            if (TryGetComponent(out darkArts)) darkArts.Begin(plan, Data, Advance, () => Persist());
            Show();
            if (TryGetComponent(out ceremony)) ceremony.Begin(Data);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) BackToMenu();
            else if (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Advance();
        }

        void Show()
        {
            bool menu = scene == plan.menu;
            int step = menu ? 0 : Mathf.Clamp(Data.step, 0, screens.Length - 1);
            for (int i = 0; i < screens.Length; i++)
                screens[i].root.SetActive(i == step);

            nextLabel.text = screens[step].action;
            secondary.gameObject.SetActive(!menu || saved != null || confirmNew);
            secondaryLabel.text = menu ? "Новый турнир" : "В меню";
            status.text = "";
            if (menu)
            {
                if (TryGetComponent<MenuBookmark>(out var bookmark))
                    bookmark.Display(plan, saved, confirmNew);
                if (saved != null) nextLabel.text = saved.scene == plan.victory ? "Итоги турнира" : "Продолжить";
                if (confirmNew)
                {
                    status.text = "Новая партия заменит сохранённый турнир.";
                    nextLabel.text = "Начать заново";
                    secondaryLabel.text = "Отмена";
                }
                else if (TournamentSession.Practice)
                    status.text = "Тестовый запуск. Сохранения отключены до выхода из Play Mode.";
                else if (saved == null && TournamentSession.HasSave)
                    status.text = "Не удалось прочитать сохранение.";
                return;
            }

            if (scene == plan.selection)
            {
                selection = GetComponent<HouseSelection>();
                secondaryLabel.text = "Назад";
                selection.Begin(Data, next);
                return;
            }

            if (lesson) lesson.Display();
            if (contracts) contracts.Display();
            if (subject)
            {
                if (step == 0 && Data.TrailingHouse != "") nextLabel.text = "К контрактам";
                subject.Display();
            }
            if (darkArts) darkArts.Display();
            if (herbology) herbology.Display();
            if (spells) spells.Display();
            if (quidditch)
            {
                footer.gameObject.SetActive(step == 0);
                quidditch.Display();
            }
            if (astronomy)
            {
                if (step == 0 && Data.TrailingHouse == "") nextLabel.text = "К тренировке";
                astronomy.Display();
            }
            var left = plan.FindHouse(Data.left);
            var right = plan.FindHouse(Data.right);
            footer.text = $"{left.title}   {Data.leftScore}     :     {Data.rightScore}   {right.title}";
            if (boardCaption != null && Data.round < plan.challenges.Length)
                boardCaption.text = $"Следующее испытание   /   {plan.challenges[Data.round].title}";
        }

        void Secondary()
        {
            if (leaving) return;
            if (scene != plan.menu) BackToMenu();
            else
            {
                confirmNew = !confirmNew;
                Show();
            }
        }

        public void BackToMenu()
        {
            if (leaving) return;
            if (scene == plan.menu)
            {
                confirmNew = false;
                Show();
                return;
            }
            if (selection && !retrySave && selection.Back())
            {
                Persist();
                return;
            }
            if (darkArts) darkArts.Checkpoint();
            if ((lesson || astronomy || spells || darkArts) && !Persist()) return;
            // Menu is not a gameplay checkpoint. Leave the last played step intact.
            Load(plan.menu);
        }

        public void Advance()
        {
            if (leaving) return;
            if (retrySave)
            {
                SaveAndLoad();
                return;
            }
            if (scene == plan.menu)
            {
                if (saved != null && !confirmNew)
                {
                    TournamentSession.Use(saved);
                    Load(saved.scene);
                    return;
                }
                if (!confirmNew && !TournamentSession.Practice && TournamentSession.HasSave)
                {
                    confirmNew = true;
                    Show();
                    return;
                }
                TournamentSession.Use(plan.CreateSession(plan.selection));
                SaveAndLoad();
                return;
            }

            if (scene == plan.victory)
            {
                if (ceremony) ceremony.Advance();
                else BackToMenu();
                return;
            }

            if (darkArts && Data.step == 1 && darkArts.Continue()) return;
            if (lesson && !lesson.Ready()) return;
            if (quidditch && Data.step == 1 && !quidditch.Finished) return;
            if (spells && Data.step == 1 && spells.ContinueLesson()) return;
            if (herbology && Data.step == 1 && herbology.AdvanceQuestion()) return;
            if (astronomy && Data.step == 1 && !astronomy.ReadyForResults)
            {
                astronomy.Continue();
                return;
            }
            if (contracts)
            {
                if (Data.step == 0 || Data.TrailingHouse == "")
                {
                    Data.contractsExplained = true;
                    Data.Enter(plan.challenges[Data.round].scene);
                }
                else if (!Data.Sign(plan)) return;
                SaveAndLoad();
                return;
            }
            if (subject && Data.step == 0)
            {
                Data.AfterInstructions(plan);
                if (Data.scene != scene) SaveAndLoad();
                else
                {
                    Show();
                    Persist();
                }
                return;
            }
            if (Data.step + 1 < screens.Length)
            {
                Data.step++;
                Show();
                Persist();
                return;
            }

            if (scene == plan.selection)
            {
                if (!next.interactable) return;
                if (!selection.Confirm())
                {
                    Persist();
                    return;
                }
                Data.Enter(plan.board);
            }
            else if (scene == plan.board)
            {
                Data.StartSubject(plan);
            }
            else
            {
                FinishChallenge(lesson ? lesson.Total(0) : Data.leftBase, lesson ? lesson.Total(1) : Data.rightBase);
                return;
            }
            SaveAndLoad();
        }

        public void FinishChallenge(int leftPoints, int rightPoints)
        {
            if (!leaving && Data.Complete(plan, scene, leftPoints, rightPoints))
                SaveAndLoad();
        }

        void SaveAndLoad()
        {
            if (Persist()) Load(Data.scene);
        }

        bool Persist()
        {
            try
            {
                TournamentSession.Save();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError(e);
                retrySave = true;
                nextLabel.text = "Повторить";
                status.text = "Не удалось сохранить турнир. Проверьте доступ к папке сохранений.";
                return false;
            }
        }

        void Load(string target)
        {
            leaving = true;
            SceneManager.LoadScene(target);
        }
    }
}
