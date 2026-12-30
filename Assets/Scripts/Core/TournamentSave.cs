using System;
using System.IO;
using UnityEngine;

namespace Hpny
{
    public sealed class TournamentSave
    {
        public string Path { get; }

        public TournamentSave(string path) => Path = path;

        public TournamentState Read(TournamentPlan plan)
        {
            if (!File.Exists(Path)) return null;
            try
            {
                var data = JsonUtility.FromJson<TournamentState>(File.ReadAllText(Path));
                if (plan.Supports(data)) return data;
                Debug.LogWarning("Сохранение Кубка несовместимо с текущим планом турнира.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning("Не удалось прочитать сохранение Кубка: " + e.Message);
            }
            return null;
        }

        public void Write(TournamentState data)
        {
            // Never truncate the last checkpoint before the new one is ready.
            var temporary = Path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(Path)) File.Replace(temporary, Path, null);
            else File.Move(temporary, Path);
        }
    }
}
