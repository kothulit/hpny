// Run in Play Mode after starting 13_Spells directly.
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
Check(Application.isPlaying && TournamentSession.Practice, "Requires a practice session");
var go = GameObject.Find("Controllers");
var lesson = go.GetComponent<SpellLesson>();
var flow = go.GetComponent<SceneFlow>();
var d = TournamentSession.State;
var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
Check(d.scene == "13_Spells" && lesson.book.spells.Length == 10, "Scene or book");
var snapshot = JsonUtility.ToJson(d);
var store = new TournamentSave(Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json"));
try
{
    d.step = 1;
    d.leftBase = d.rightBase = 0;
    d.spells = new SpellProgress { initialized = true, remaining = 120 };
    var run = d.spells;
    flow.SendMessage("Show");
    Check(lesson.timer.text == "02:00" && lesson.guide.activeInHierarchy, "Timer");
    lesson.pause.onClick.Invoke();
    Check(run.paused, "Pause");
    Check(lesson.cards.Select(c=>c.spell).Distinct().Count()==10,"Cards");
    Canvas.ForceUpdateCanvases();
    foreach (var card in lesson.cards)
    {
        var w = card.diagram.stroke;
        Check(w.canvasRenderer.GetMesh().vertexCount>0 && card.diagram.arrow.canvasRenderer.GetMesh().vertexCount==3, "Missing geometry");
        Check(w.points.SequenceEqual(lesson.book.spells[card.spell].path), "Guide path");
    }
    lesson.skip.onClick.Invoke();
    for(int i=0;i<10;i++)
    {
        Check(run.index==i && !run.revealed && lesson.illustrations[i].before.activeInHierarchy, "Before "+i);
        Check(!lesson.teams[0].one.gameObject.activeInHierarchy && !lesson.solution.activeInHierarchy, "Early reveal");
        foreach (var text in new[]{lesson.story,lesson.question,lesson.situation})
        {
            text.ForceMeshUpdate();
            Check(!text.isTextOverflowing,text.text);
        }
        lesson.next.onClick.Invoke();
        Check(run.revealed && lesson.illustrations[i].after.activeInHierarchy && !lesson.illustrations[i].before.activeInHierarchy, "After "+i);
        Check(lesson.diagram.stroke.points.SequenceEqual(lesson.book.spells[i].path), "Solution path");
        Check(lesson.trail.Trace(0) != lesson.trail.Trace(1), "Animation");
        foreach (var text in new[]{lesson.instruction,lesson.spellName,lesson.effect})
        {
            text.ForceMeshUpdate();
            Check(!text.isTextOverflowing, text.text);
        }
        lesson.teams[0].one.onClick.Invoke();
        lesson.teams[1].two.onClick.Invoke();
        Check(run.left==2*i && run.right==2, "Transfer");
        lesson.teams[1].two.onClick.Invoke();
        Check(run.right==0 && run.award==0, "Undo");
        lesson.teams[0].two.onClick.Invoke();
        store.Write(d);
        var restored=store.Read(plan);
        Check(restored.spells.award==2 && restored.spells.index==i && restored.spells.revealed && restored.spells.left==2*i+2,"Resume");
        lesson.next.onClick.Invoke();
    }
    Check(d.step==2 && d.leftBase==20 && d.rightBase==0, "Full points");
    var challenge = plan.challenges[d.round];
    Check(challenge.maxPoints==20 && challenge.ContractPoints(9)==9 &&
        challenge.ContractPoints(10)==10 && challenge.ContractPoints(20)==10, "Contract limit");
    var side = go.GetComponent<SubjectResults>().sides[0];
    side.minus.onClick.Invoke();
    Check(d.leftBase==19, "Manual scoring above ten");
    side.plus.onClick.Invoke();
    Check(d.leftBase==20 && !side.plus.interactable, "Maximum");
    d.signer=d.left;
    d.contract="Dark";
    d.leftScore=8;
    d.rightScore=12;
    Check(d.Complete(plan,"13_Spells",d.leftBase,d.rightBase) && d.leftScore==38 && d.results.Last().leftPoints==20 && d.results.Last().leftAdjustment==10 && d.spells==null && !d.Complete(plan,"13_Spells",10,0),"Contract");
}
finally
{
    JsonUtility.FromJsonOverwrite(snapshot,d);
    flow.SendMessage("Show");
    if(File.Exists(store.Path)) File.Delete(store.Path);
}
return "OK: timer, 10 diagrams, 20 poses, reveal, scores, resume, contract.";
