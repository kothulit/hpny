using System.IO;
using UnityEngine;

namespace Hpny
{
    // The first loaded scene determines the mode for this run. Opening any
    // non-menu scene directly creates a disposable, memory-only tournament.
    public static class TournamentSession
    {
        public static TournamentState State { get; private set; }
        public static bool Practice { get; private set; }
        public static bool HasSave => File.Exists(Storage.Path);
        static TournamentSave Storage => new TournamentSave(
            Path.Combine(TournamentSmokeTest.Enabled ? TournamentSmokeTest.Folder : Application.persistentDataPath, "hpny-tournament-v1.json"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            State = null;
            Practice = false;
        }

        public static void OnSceneOpened(TournamentPlan plan, string scene)
        {
            if (State != null) return;
            Practice = scene != plan.menu;
            if (Practice) State = plan.CreateSession(scene);
        }

        public static TournamentState Resume(TournamentPlan plan)
        {
            return Practice ? null : Storage.Read(plan);
        }

        public static void Use(TournamentState state)
        {
            State = state;
        }

        public static void Save()
        {
            if (Practice || State == null) return;
            Storage.Write(State);
        }
    }
}
