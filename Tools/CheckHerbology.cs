// Run in Play Mode, launched directly from 12_Herbology. Uses a disposable session.
using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using Hpny;
void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}
Check(Application.isPlaying && TournamentSession.Practice, "Start 12_Herbology directly");
var h = GameObject.Find("Controllers").GetComponent<HerbologyQuiz>();
var flow = h.GetComponent<SceneFlow>();
var d = TournamentSession.State;
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
Check(d.scene == "12_Herbology" && h.book.questions.Length == 10, "Scene or book");
var snapshot = JsonUtility.ToJson(d);
var storage = new TournamentSave(Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json"));
try
{
    d.step = 1;
    d.leftBase = d.rightBase = 0;
    d.herbology = new HerbologyProgress();
    flow.SendMessage("Show");
    int[] key = {1,3,0,2,1,3,0,2,1,3};
    for (int i = 0; i < 10; i++)
    {
        Check(d.herbology.question == i && !d.herbology.revealed && h.thinking.activeInHierarchy, "Question "+i);
        Check(!h.explanation.activeInHierarchy && !h.teams.Any(t => t.award.gameObject.activeInHierarchy), "Revealed early");
        h.teams[0].award.onClick.Invoke();
        Check(d.leftBase == i, "Scored before reveal");
        foreach (var label in h.options.Select(o => o.text).Append(h.prompt))
        {
            label.ForceMeshUpdate();
            Check(!label.isTextOverflowing && label.textInfo.lineCount <= 3, label.text);
        }
        h.next.onClick.Invoke();
        Check(h.options.Count(o => o.check.activeInHierarchy) == 1 && h.options[key[i]].check.activeInHierarchy, "Key "+i);
        Check(h.explanation.activeInHierarchy && h.cheering.gameObject.activeInHierarchy, "Fact "+i);
        h.teams[0].award.onClick.Invoke();
        h.teams[0].award.onClick.Invoke();
        Check(d.leftBase == i && !d.herbology.leftAwarded, "Undo");
        h.teams[0].award.onClick.Invoke();
        if (i % 2 == 0) h.teams[1].award.onClick.Invoke();
        Check(d.leftBase == i + 1 && d.rightBase == i / 2 + 1, "Wrong scores");
        storage.Write(d);
        var restored = storage.Read(plan);
        Check(restored.herbology.revealed && restored.herbology.question == i && restored.herbology.leftAwarded &&
            restored.herbology.rightAwarded == (i % 2 == 0) && restored.leftBase == i+1, "Resume");
        h.next.onClick.Invoke();
    }
    Check(d.step == 2 && d.leftBase == 10 && d.rightBase == 5, "Final scores");
    d.leftScore = 1;
    d.rightScore = 6;
    d.signer = d.left;
    d.contract = "Dark";
    flow.SendMessage("Show");
    var result = h.GetComponent<SubjectResults>();
    Check(result.sides[0].total.text.EndsWith("21") && result.sides[1].total.text.EndsWith("11"), "Contract preview");
    Check(d.Complete(plan,"12_Herbology",10,5) && d.herbology == null && d.leftScore == 21 && d.rightScore == 11 &&
          !d.Complete(plan,"12_Herbology",10,5), "Awards");
}
finally
{
    JsonUtility.FromJsonOverwrite(snapshot,d);
    flow.SendMessage("Show");
    if (File.Exists(storage.Path)) File.Delete(storage.Path);
}
return "OK: 10 questions, 40 answers, reveal, undo, saves, 10:5, contract and duplicate protection.";
