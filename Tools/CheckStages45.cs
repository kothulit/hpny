// Unity Pipeline, Edit Mode. Uses a disposable save, never the tournament file.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Hpny;

void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

Check(!Application.isPlaying, "Stop Play Mode.");
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
var save = new TournamentSave(Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json"));
var lesson = EditorSceneManager.OpenPreviewScene("Assets/Scenes/10_Potions.unity");
try
{
    var l = lesson.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<PotionLesson>(true)).Single();
    Check(l.sound && l.alarm.length > 0 && l.bubble.length > 0 && l.kettle, "Effects");
    Check(l.names.Length == 12 && l.names.All(x => x) && l.answers.All(x => x), "Rows");
    Check(l.cards.Length == 4 && l.cards.All(c => c.face && c.judge && c.verdict && c.lines.All(x => x)), "Controls");
    Check(l.book.ingredients.Select(x => x.vessel).OrderBy(x => x).SequenceEqual(Enumerable.Range(1,12)), "Vessels");
    Check(l.book.recipes.Length == 4 && l.book.recipes.All(r => r.doses.Length == 4 &&
        r.doses.All(d => d.ml > 0 && l.book.Describe(d).EndsWith("мл"))), "Recipes");

    var data = plan.CreateSession(plan.board);
    data.leftScore = 27;
    data.rightScore = -1;
    save.Write(data);
    data = save.Read(plan);
    Check(data.leftScore == 27 && data.rightScore == -1, "Board");
    data.Enter(plan.challenges[0].scene);
    data.step = 1;
    data.potions = new PotionProgress { started = true, remaining = 73.25f, paused = true };
    save.Write(data);
    data = save.Read(plan);
    Check(data.potions.remaining == 73.25f && data.potions.paused, "Paused timer");
    data.step = 3;
    data.potions.pairs[0] = 12;
    data.potions.matched[0] = data.potions.matched[1] = true;
    data.recipeOrder = new[] { 3, 1, 0, 2 };
    save.Write(data);
    var copy = save.Read(plan);
    Check(copy.recipeOrder.SequenceEqual(data.recipeOrder) && copy.potions.pairs[0] == 12 &&
        copy.potions.matched.SequenceEqual(data.potions.matched), "Judging");
    string source = copy.scene;
    Check(copy.Complete(plan, source, 18, 0) && !copy.Complete(plan, source, 18, 0), "Duplicate");
    save.Write(copy);
    var end = save.Read(plan);
    Check(end.leftScore == 45 && end.scene == plan.board && end.results.Single().recipeOrder.SequenceEqual(data.recipeOrder), "Final save");
}
finally
{
    EditorSceneManager.ClosePreviewScene(lesson);
    File.Delete(save.Path);
}
return "OK: board, timer, recipe data, scoring, saved order, duplicate guard.";
