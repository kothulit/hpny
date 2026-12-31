// Run via unity command script eval --file Tools/CheckAstronomy.cs in Edit Mode.
using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Hpny;

void Check(bool condition, string what)
{
    if (!condition) throw new InvalidOperationException(what);
}

Check(!Application.isPlaying, "Stop Play Mode");
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
var challenge = plan.challenges[1];
Check(challenge.timerSeconds == 300 && challenge.maxPoints == 10, "Challenge settings");
var preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + challenge.scene + ".unity");
var store = new TournamentSave(Path.Combine(Application.temporaryCachePath, Guid.NewGuid()+".json"));
try
{
    var ui = preview.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<AstronomyLesson>(true)).Single();
    Check(ui.leftReview && ui.rightReview && ui.next && ui.mistake && ui.undo && ui.pause && ui.finish, "Controls");
    var steps = ui.sequence.steps;
    Check(steps.Length == 14 && ui.markers.Length == steps.Length, "Progress");
    var notes = steps.SelectMany(s => new[]{s.first,s.second}).Where(n => !string.IsNullOrEmpty(n)).Distinct();
    Check(ui.stars.Length == 10 && ui.stars.Select(s => s.note).OrderBy(n => n).SequenceEqual(notes.OrderBy(n => n)), "Wrong keys");
    foreach (var star in ui.stars)
    {
        Check(star.halo && star.number && star.flash && star.octave && star.rim && star.core, star.note);
        Check(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(star.gameObject).EndsWith("KalimbaStar.prefab"), "Prefab");
    }
    var state = plan.CreateSession(challenge.scene);
    state.step = 1;
    state.astronomy = new AstronomyProgress { phase = AstronomyProgress.Phase.Playing, turn = 2,
        leftErrors = 3, rightErrors = 2, elapsed = 8.25f, paused = true };
    state.leftBase = 7;
    state.rightBase = 8;
    store.Write(state);
    var copy = store.Read(plan);
    Check(copy.astronomy.turn == 2 && copy.astronomy.paused && copy.astronomy.elapsed == 8.25f &&
        copy.astronomy.leftErrors == 3 && copy.astronomy.rightErrors == 2, "Resume");
    Check(copy.Complete(plan, challenge.scene, copy.leftBase, copy.rightBase) && copy.astronomy == null, "Complete");
}
finally
{
    EditorSceneManager.ClosePreviewScene(preview);
    if (File.Exists(store.Path)) File.Delete(store.Path);
}
return "OK: 300 seconds, 10 KalimbaStar instances, 14 steps, controls, saved performance.";
