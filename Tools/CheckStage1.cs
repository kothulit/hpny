// From the project root with the Unity Editor in Edit Mode:
// unity command script eval --file Tools/CheckStage1.cs
// Runs through Unity Pipeline. Uses preview scenes and a temporary save only.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Hpny;

void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

Check(!Application.isPlaying, "Stop Play Mode before checking scenes.");
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
Check(plan && plan.houses.Length == 4 && plan.challenges.Length == 8, "Invalid plan.");
var scenes = new[] {plan.menu, plan.selection, plan.board, plan.contract}
    .Concat(plan.challenges.Select(c => c.scene)).Append(plan.victory).ToArray();
Check(scenes.Distinct().Count() == 13, "Duplicate scene.");
var build = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path);
Check(build.SequenceEqual(scenes.Select(s => "Assets/Scenes/" + s + ".unity")), "Build order mismatch.");

int screens = 0;
foreach (var name in scenes)
{
    var preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + name + ".unity");
    try
    {
        var controller = preview.GetRootGameObjects().SelectMany(go =>
            go.GetComponentsInChildren<SceneFlow>(true)).Single();
        using var serialized = new SerializedObject(controller);
        Check(serialized.FindProperty("plan").objectReferenceValue == plan, name + ": missing plan");
        foreach (var field in new[] {"next","secondary","nextLabel","secondaryLabel","footer","status","practiceBadge"})
            Check(serialized.FindProperty(field).objectReferenceValue != null, name + ": " + field);

        var steps = serialized.FindProperty("screens");
        Check(steps.arraySize > 0, name + ": no screens");
        for (int j = 0; j < steps.arraySize; j++)
        {
            var panel = steps.GetArrayElementAtIndex(j).FindPropertyRelative("root").objectReferenceValue as GameObject;
            Check(panel && panel.scene == preview && panel.activeSelf == (j == 0), name + ": invalid screen " + j);
            screens++;
        }
    }
    finally { EditorSceneManager.ClosePreviewScene(preview); }
}

var store = new TournamentSave(Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json"));
try
{
    var data = plan.CreateSession(plan.challenges[0].scene);
    data.step = 3;
    data.recipeOrder = new[] {2, 1, 3, 0};
    store.Write(data);
    data = store.Read(plan);
    Check(data.step == 3 && data.recipeOrder.SequenceEqual(new[] {2,1,3,0}), "Lost checkpoint.");
    foreach (var challenge in plan.challenges)
    {
        data.Enter(challenge.scene);
        Check(data.Complete(plan, challenge.scene, challenge.maxPoints, 0), "Missing result.");
        Check(!data.Complete(plan, challenge.scene, 5, 5), "Duplicate result.");
        store.Write(data);
        data = store.Read(plan);
        Check(data != null, "Unreadable save after " + challenge.scene);
    }
    Check(data.results.Count == 8 && data.scene == plan.victory, "Incomplete tournament.");
    Check(data.leftScore == plan.challenges.Sum(c => c.maxPoints) && data.rightScore == 0, "Incorrect score.");
    Check(data.results[0].recipeOrder[0] == 2, "Lost recipe draw.");
}
finally
{
    if (File.Exists(store.Path)) File.Delete(store.Path);
}
return $"OK: {scenes.Length} scenes, {screens} panels, 8 results, JSON round trip and duplicate protection.";
