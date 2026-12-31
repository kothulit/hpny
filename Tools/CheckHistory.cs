// Run in Play Mode, launched directly from 16_HistoryOfMagic. Uses a disposable session.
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
Check(Application.isPlaying && TournamentSession.Practice, "Start 16_HistoryOfMagic directly");
var h = GameObject.Find("Controllers").GetComponent<HerbologyQuiz>();
var flow = h.GetComponent<SceneFlow>();
var d = TournamentSession.State;
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
Check(d.scene == "16_HistoryOfMagic" && h.book.questions.Length == 15, "Scene or book");
var snapshot = JsonUtility.ToJson(d);
var storage = new TournamentSave(Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json"));
try
{
    d.step = 1;
    d.leftBase = d.rightBase = 0;
    d.history = new HerbologyProgress();
    flow.SendMessage("Show");
    int[] key = {2,1,3,0,2,3,1,0,2,3,2,0,3,1,2};
    for (int i = 0; i < 15; i++)
    {
        int before = i + Math.Max(0, i-10);
        int value = i<10 ? 1 : 2;
        if (i==10)
        {
            Check(d.history.bonusIntro && h.history.isActiveAndEnabled && !h.questionPage.activeInHierarchy, "Surprise");
            Check(h.history.bell.isPlaying && h.history.papers.Length == 5, "Bell or papers");
            storage.Write(d);
            Check(storage.Read(plan).history.bonusIntro,"Resume intro");
            h.history.start.onClick.Invoke();
        }
        Check(d.history.question == i && !d.history.revealed && h.thinking.activeInHierarchy, "Question "+i);
        Check(!h.explanation.activeInHierarchy && !h.teams.Any(t => t.award.gameObject.activeInHierarchy), "Revealed early");
        h.teams[0].award.onClick.Invoke();
        Check(d.leftBase == before, "Scored before reveal");
        foreach (var label in h.options.Select(o => o.text).Append(h.prompt))
        {
            label.ForceMeshUpdate();
            Check(!label.isTextOverflowing && label.textInfo.lineCount <= 3, label.text);
        }
        h.next.onClick.Invoke();
        Check(h.options.Count(o => o.check.activeInHierarchy) == 1 && h.options[key[i]].check.activeInHierarchy, "Key "+i);
        Check(h.explanation.activeInHierarchy && h.cheering.gameObject.activeInHierarchy, "Fact "+i);
        h.detail.ForceMeshUpdate();
        Check(!h.detail.isTextOverflowing && h.history.awards[0].text=="+"+value, "Fact or value "+i);
        h.teams[0].award.onClick.Invoke();
        h.teams[0].award.onClick.Invoke();
        Check(d.leftBase == before && !d.history.leftAwarded, "Undo");
        h.teams[0].award.onClick.Invoke();
        if (i % 2 == 0) h.teams[1].award.onClick.Invoke();
        Check(d.leftBase == before + value && d.rightBase == (i<10 ? i/2+1 : 5+2*((i-10)/2+1)), "Wrong scores");
        storage.Write(d);
        var restored = storage.Read(plan);
        Check(restored.history.revealed && restored.history.question == i && restored.history.leftAwarded &&
            restored.history.rightAwarded == (i % 2 == 0) && restored.leftBase == before+value, "Resume");
        h.next.onClick.Invoke();
    }
    Check(d.step == 2 && d.leftBase == 20 && d.rightBase == 11, "Final scores");
    d.leftScore = 1;
    d.rightScore = 6;
    d.signer = d.left;
    d.contract = "Dark";
    flow.SendMessage("Show");
    var result = h.GetComponent<SubjectResults>();
    Check(result.sides[0].total.text.EndsWith("31") && result.sides[1].total.text.EndsWith("17"), "Contract preview");
    Check(d.Complete(plan,"16_HistoryOfMagic",20,11) && d.history == null && d.leftScore == 31 && d.rightScore == 17 &&
          !d.Complete(plan,"16_HistoryOfMagic",20,11), "Awards");
}
finally
{
    JsonUtility.FromJsonOverwrite(snapshot,d);
    flow.SendMessage("Show");
    if (File.Exists(storage.Path)) File.Delete(storage.Path);
}
return "OK: 15 questions, 60 answers, reveal, bell, undo, saves, 20:11, contract and duplicate protection.";
