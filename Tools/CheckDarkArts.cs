// Start 17_DarkArts directly in Play Mode. Uses only the disposable session.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Hpny;
using Phase = Hpny.DarkArtsProgress.Phase;
var d=TournamentSession.State;
if(!Application.isPlaying || !TournamentSession.Practice || d.scene!="17_DarkArts")throw new Exception("Practice only");
var go=GameObject.Find("Controllers");
var q=go.GetComponent<DarkArtsLesson>();
var f=go.GetComponent<SceneFlow>();
var g=d.darkArts;
void Check(bool value,string reason){if(!value)throw new Exception(reason);}
var rt=(RectTransform)q.ink.transform;
Texture2D Layer()=> (Texture2D)rt.GetComponent<RawImage>().texture;
void Stroke(bool erase, params Vector2[] points){
 var e=new PointerEventData(EventSystem.current){pointerId=erase?-2:-1,button=erase?PointerEventData.InputButton.Right:PointerEventData.InputButton.Left};
 for(int i=0;i<points.Length;i++){
  e.position=RectTransformUtility.WorldToScreenPoint(rt.GetComponentInParent<Canvas>().worldCamera,rt.TransformPoint(points[i]));
  if(i==0) {
   var hits=new System.Collections.Generic.List<RaycastResult>();
   EventSystem.current.RaycastAll(e,hits);
   Check(hits.Count>0 && hits[0].gameObject==rt.gameObject,"Ink raycast");
   ExecuteEvents.Execute(rt.gameObject,e,ExecuteEvents.pointerDownHandler);
  }
  else ExecuteEvents.Execute(rt.gameObject,e,ExecuteEvents.dragHandler);
 }
 ExecuteEvents.Execute(rt.gameObject,e,ExecuteEvents.pointerUpHandler);
}
if(d.step==0)
{
 Check(g.initialized && g.seconds==300,"Start directly at the rules");
 f.Advance();
 Check(g.phase==Phase.Ready && !q.board.gameObject.activeInHierarchy,"Closed");
 q.ready.onClick.Invoke();
 Check(q.opened.activeInHierarchy && !q.ink.Writable,"Portal");
 return "Portal opened. Run again after the first picture lands.";
}
if(g.phase==Phase.Drawing && g.turn==0)
{

Check(g.phase==Phase.Drawing && g.turn==0 && q.ink.Writable,"First");
q.palette[2].onClick.Invoke();
Stroke(false,new Vector2(-120,0),new Vector2(120,0));
Check(Layer().GetPixel(600,300).r>.9f,"Draw");
Stroke(true,Vector2.zero);
Check(Layer().GetPixel(600,300).a==0,"Right erase");
q.undo.onClick.Invoke();
Check(Layer().GetPixel(600,300).a==1,"Undo");
q.clear.onClick.Invoke();Check(Layer().GetPixel(600,300).a==0,"Clear");
q.undo.onClick.Invoke();
q.pause.onClick.Invoke();Check(!q.ink.Writable,"Pause");
q.pause.onClick.Invoke();
q.Checkpoint();
Check(!string.IsNullOrEmpty(g.ink[0]),"Save");
q.finish.onClick.Invoke();
Check(g.turn==1 && g.phase==Phase.Ready && !q.board.gameObject.activeInHierarchy && g.seconds==300,"Private");
q.ready.onClick.Invoke();return "First turn passed. Run again after the second picture lands.";
}
if(g.phase==Phase.Drawing && g.turn==1)
{

Check(g.phase==Phase.Drawing && g.turn==1 && q.photos[1-g.firstFear].gameObject.activeInHierarchy,"Second");
Check(!q.ink.CanUndo && Layer().GetPixel(600,300).a==0,"Fresh");
q.palette[3].onClick.Invoke();Stroke(false,new Vector2(-100,0),new Vector2(100,0));
g.seconds=.1f;return "Wait for timeout and run again.";
}

Check(g.phase==Phase.Handoff && !q.board.gameObject.activeInHierarchy,"Hidden after timeout");
var restored=JsonUtility.FromJson<TournamentState>(JsonUtility.ToJson(d));
Check(restored.darkArts.ink.SequenceEqual(g.ink) && g.ink[0]!=g.ink[1],"Save roundtrip");
q.beginReview.onClick.Invoke();
for(int i=0;i<2;i++){
 Check(g.turn==i && g.phase==Phase.Original && !q.ink.gameObject.activeInHierarchy && q.photos[g.firstFear^i].gameObject.activeInHierarchy,"Original");
 q.reveal.onClick.Invoke();
 Check(g.phase==Phase.Result && q.ink.gameObject.activeInHierarchy && !q.ink.Writable,"Reveal");
 var c=Layer().GetPixel(600,300);
 Check(c.a==1 && (i==0? c.g<.5f : c.g>.7f),"Team ink");
 q.reveal.onClick.Invoke();
}
Check(d.step==2,"Judge");
var sides=go.GetComponent<SubjectResults>().sides;
for(int i=0;i<12;i++)sides[0].plus.onClick.Invoke();
sides[1].minus.onClick.Invoke();
Check(d.leftBase==10 && d.rightBase==0,"Score limit");
for(int i=0;i<8;i++)sides[1].plus.onClick.Invoke();
return "OK";
