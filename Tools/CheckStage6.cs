// unity command script eval --file Tools/CheckStage6.cs
using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Hpny;

void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}

Check(!Application.isPlaying, "Run in Edit Mode");
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
var state = plan.CreateSession(plan.board);
state.leftScore = 10;
state.StartSubject(plan);
Check(state.scene == plan.challenges[0].scene && state.TrailingHouse == "", "Potions");
state.round = 1;
state.rightScore = 10;
state.StartSubject(plan);
state.AfterInstructions(plan);
Check(state.scene == plan.challenges[1].scene && state.step == 1, "Tie");
var storage = new TournamentSave(Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json"));
try
{
    foreach (bool left in new[] { true, false })
    foreach (var id in new[] { "White", "Secret", "Dark" })
    for (int points = 0; points <= 10; points++)
    {
        state = plan.CreateSession(plan.board);
        state.round = 1;
        state.leftScore = left ? 20 : 26;
        state.rightScore = left ? 26 : 20;
        state.StartSubject(plan);
        Check(state.scene == plan.contract && state.step == 0, "Rules first");
        state.contractsExplained = true;
        state.StartSubject(plan);
        string subject = plan.challenges[1].scene;
        Check(state.scene == subject && state.step == 0, "Instructions");
        state.AfterInstructions(plan);
        Check(state.scene == plan.contract && state.step == 1 && !state.Sign(plan), "Empty choice");
        state.pendingContract = id;
        storage.Write(state);
        state = storage.Read(plan);
        Check(state.Sign(plan) && state.step == 1 && state.scene == subject, "Sign and start");
        state.leftBase = left ? points : 9;
        state.rightBase = left ? 9 : points;
        state.step = 2;
        storage.Write(state);
        state = storage.Read(plan);
        int expected = id == "White" ? 0 : id == "Secret" ? (points >= 6 ? 4 : -3) : (points >= 8 ? 10 : -5);
        Check(state.Complete(plan, subject, state.leftBase, state.rightBase), "Award");
        Check(!state.Complete(plan, subject, 10, 10), "Duplicate");
        Check((left ? state.leftScore : state.rightScore) == 20 + points + expected &&
            (left ? state.rightScore : state.leftScore) == 35, "Score " + id + " " + points);
        Check(state.results.Single().contract == id && state.contract == "" && state.signer == "", "Reset");
        state.StartSubject(plan);
        Check(state.scene == plan.challenges[2].scene, "No repeated tutorial");
        if (state.TrailingHouse != "")
        {
            state.AfterInstructions(plan);
            state.pendingContract = id;
            Check(state.Sign(plan) && state.signer == state.TrailingHouse, "Renewal");
        }
    }
}
finally { if (File.Exists(storage.Path)) File.Delete(storage.Path); }

foreach (var subject in plan.challenges.Skip(1))
{
    var preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + subject.scene + ".unity");
    try
    {
        var ui = preview.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<SubjectResults>(true)).Single();
        Check(ui.sides.Length == 2 && ui.sides.All(s => s.title && s.points && s.emblem && s.minus && s.plus &&
            s.adjustment && s.total) && ui.activeContract && ui.scale, subject.scene);
    }
    finally { EditorSceneManager.ClosePreviewScene(preview); }
}
return "OK: 66 scoring cases, eligibility, resume, renewal, all seven subjects.";
