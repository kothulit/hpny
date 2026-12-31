// Run after the scores settle in a direct Play Mode preview of 20_Victory.
using Hpny;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
var v=GameObject.Find("Controllers").GetComponent<VictoryCeremony>();
var d=TournamentSession.State;
void Check(bool ok,string error){ if(!ok)throw new Exception(error); }
Check(Application.isPlaying && TournamentSession.Practice && d.scene=="20_Victory","Preview only");
Check(v.themes.Length==4 && v.themes.Select(t=>t.house).Distinct().Count()==4,"House themes");
Check(v.fanfare.clip && v.chime.clip,"Audio");
var state=JsonUtility.ToJson(d);
int x=v.clocks[0].target,y=v.clocks[1].target;
Check(v.clocks.All(c=>c.score.text==c.target.ToString()),"Wait for the final scores");
var best=v.themes.Where(t=>t.mascot.gameObject.activeSelf).ToArray();
Check(best.Length==(x==y?2:1),"Mascots");
Check(v.clocks.Where(c=>c.target==Math.Max(x,y)).All(c=>best.Any(t=>t.house.title==c.title.text)),"Winner");
Check(v.crests.All(c=>best.Any(t=>t.house.emblem==c.sprite)),"Crests");
Check(v.awardSky.color==v.winterSky.color && v.awardSky.second==v.winterSky.second,"Palettes");
Check(v.panels.Count(p=>p.activeInHierarchy)==1 && !v.navigation.activeInHierarchy,"Panel visibility");
Check(v.panels.SelectMany(p=>p.GetComponentsInChildren<FestivalEffect>(true)).All(g=>g.GetComponent<CanvasRenderer>()),"Effect bindings");
Check(state==JsonUtility.ToJson(d),"Tournament modified");
return v.winner.text+" / "+v.points.text;
