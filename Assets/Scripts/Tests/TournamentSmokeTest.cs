using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hpny
{
    // Explicit Windows player acceptance run. No automation or alternate save in ordinary play.
    internal static class TournamentSmokeTest
    {
        internal static readonly bool Enabled = !Application.isEditor &&
            Environment.GetCommandLineArgs().Contains("-hpny-test-tournament");
        internal static readonly string Folder = Enabled ? Path.Combine(Application.temporaryCachePath,
            "TournamentTest-" + Guid.NewGuid().ToString("N")) : null;
        static TournamentState D => TournamentSession.State;
        static SceneFlow Flow => GameObject.Find("Controllers").GetComponent<SceneFlow>();
        static TournamentPlan Plan => Flow.TestPlan;
        static T Get<T>() where T:Component => Flow.GetComponent<T>();
        static string Scene => SceneManager.GetActiveScene().name;
        static int clicks, errors;
        static void Check(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(Scene+" step "+D?.step+" / "+message);
        }
        static void Log(string s) => Debug.Log("[Tour] "+s);
        static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name+".png"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Start()
        {
            if(!Enabled) return;
            try
            {
                Directory.CreateDirectory(Folder);
                Application.runInBackground = true;
                Application.targetFrameRate = 60;
                Application.logMessageReceived += (condition,stack,type) => {
                    if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
                };
                Log(Folder);
                await Awaitable.WaitForSecondsAsync(1);
                Log(Screen.width+"x"+Screen.height+" "+Screen.fullScreenMode);
                await Run();
                Check(errors==0,"player errors "+errors);
                Log("PASS / "+clicks+" UI clicks / eight rounds / credits and menu");
                Application.Quit(0);
            }
            catch(Exception ex)
            {
                Debug.LogError("[Tour] FAIL "+ex);
                Capture("Failure");
                await Awaitable.WaitForSecondsAsync(.5f);
                Application.Quit(1);
            }
        }

        static PointerEventData Pointer(RectTransform rt,Vector2 offset, bool right=false)
        {
            var ev=new PointerEventData(EventSystem.current) {
                pointerId=right?-2:-1,
                button=right?PointerEventData.InputButton.Right:PointerEventData.InputButton.Left,
                position=RectTransformUtility.WorldToScreenPoint(rt.GetComponentInParent<Canvas>().worldCamera,rt.TransformPoint(offset))
            };
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(ev,hits);
            Check(hits.Count>0 && hits[0].gameObject.transform.IsChildOf(rt),
                "blocked "+rt.name+" at "+ev.position+" by "+hits.FirstOrDefault().gameObject);
            ev.pointerPressRaycast=hits[0];
            return ev;
        }

        static async Awaitable Click(Button b,int times=1)
        {
            for(int i=0;i<times;i++)
            {
                await Awaitable.NextFrameAsync();
                Check(b && b.isActiveAndEnabled && b.IsInteractable(),"inactive "+b);
                var rt=(RectTransform)b.transform;
                var ev=Pointer(rt,rt.rect.center);
                ExecuteEvents.Execute(b.gameObject,ev,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(b.gameObject,ev,ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(b.gameObject,ev,ExecuteEvents.pointerClickHandler);
                clicks++;
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
            }
        }
        static Awaitable Next() => Click(Flow.TestNext);

        static async Awaitable Resume()
        {
            var scene=Scene;
            var step=D.step;
            Flow.BackToMenu();
            await Awaitable.WaitForSecondsAsync(.35f);
            Check(Scene==Plan.menu && TournamentSession.HasSave,"checkpoint");
            await Next();
            Check(Scene==scene && D.step==step,"resume "+scene);
            Log("restored "+scene);
        }

        static async Awaitable Run()
        {
            Check(Scene==Plan.menu && !TournamentSession.HasSave && !TournamentSession.Practice,"start");
            Capture("00-Menu");
            await Next();
            Check(Scene==Plan.selection,"selection");
            var banners=UnityEngine.Object.FindObjectsByType<HouseBanner>(FindObjectsSortMode.None);
            Button House(string id) => banners.Single(x=>x.House.id==id).GetComponentInChildren<Button>();
            await Click(House("Gryffindor")); await Next();
            Check(!House("Gryffindor").interactable,"same house");
            await Click(House("Slytherin")); await Next();
            Check(D.left=="Gryffindor" && D.right=="Slytherin","teams");
            int[] left={15,24,35,47,53,62,74,84},right={10,28,34,33,41,52,78,85};
            string[] contracts={"","Dark","Secret","Dark","White","Secret","Dark","White"};
            for(int i=0;i<8;i++)
            {
                Check(Scene==Plan.board && D.round==i,"board "+i);
                Capture("Board-"+i);
                var board=Get<ScoreBoard>();
                await Click(board.sides[0].plus);await Click(board.sides[0].minus);
                await Next();
                if(i==1)
                {
                    Check(Scene==Plan.contract && D.step==0,"contract tutorial");
                    await Next();
                }
                Check(Scene==Plan.challenges[i].scene && D.step==0,"instructions");
                string signer=D.TrailingHouse;
                await Next();
                if(i!=0)
                {
                    Check(Scene==Plan.contract && D.step==1 && !Flow.TestNext.interactable,"contract");
                    var card=Get<ContractView>().cards[Array.FindIndex(Plan.contracts,c=>c.id==contracts[i])];
                    await Click(card.button);await Next();
                    Check(D.signer==signer && D.contract==contracts[i],"signer");
                }
                Check(Scene==Plan.challenges[i].scene && D.step==1,"start subject");
                Log("start "+Scene+" "+signer+" "+D.contract);
                Capture(Scene);
                switch(i)
                {
                    case 0: await Potions();break;
                    case 1: await Astronomy();break;
                    case 2: await Quiz(10);break;
                    case 3: await Spells();break;
                    case 4: await Throws();break;
                    case 5: await Transform();break;
                    case 6: await Quiz(15);break;
                    case 7: await Draw();break;
                }
                await Next();
                Log("round "+(i+1)+" / "+D.leftScore+":"+D.rightScore);
                Check(D.results.Count==i+1 && D.leftScore==left[i] && D.rightScore==right[i],"score "+i);
                Check(TournamentSession.Resume(Plan).results.Count==i+1,"disk");
            }
            Check(Scene==Plan.victory,"victory");
            var v=Get<VictoryCeremony>();
            await Awaitable.WaitForSecondsAsync(12.4f);
            Check(v.clocks[0].score.text=="84" && v.clocks[1].score.text=="85","clock scores");
            Capture("20-Clocks");
            await Awaitable.WaitForSecondsAsync(2);
            await Click(v.unveil);
            await Awaitable.WaitForSecondsAsync(6);
            Check(v.Page==2 && v.winner.text=="СЛИЗЕРИН" && v.points.text=="85 очков","trophy");
            Capture("21-Winner");
            await Click(v.lights);
            await Awaitable.WaitForSecondsAsync(1);
            Check(v.Page==3 && v.themes.Single(t=>t.mascot.gameObject.activeInHierarchy).house.id==D.right,"winter");
            Capture("22-Winter");
            await Awaitable.WaitForSecondsAsync(.5f);
            await Resume();
            Check(D.results.Count==8 && D.rightScore==85,"replay");
            Flow.BackToMenu();
            await Awaitable.WaitForSecondsAsync(.5f);
            Check(Scene==Plan.menu,"return");
        }

        static async Awaitable Potions()
        {
            var p=Get<PotionLesson>();
            await Click(p.pause);Check(D.potions.paused,"pause");
            await Click(p.pause);await Click(p.finish);await Next();
            await Click(p.teams[0].plus,9);await Click(p.teams[1].plus,7);await Next();
            Check(D.recipeOrder.Distinct().Count()==4,"recipes");
            for(int i=0;i<3;i++)await Click(p.cards[i].judge);
            await Resume();
            Check(Get<PotionLesson>().Total(0)==15,"potion restore");
            await Next();
        }

        static async Awaitable Astronomy()
        {
            var a=Get<AstronomyLesson>();
            for(int turn=0;turn<3;turn++)
            {
                await Click(a.next);
                await Awaitable.WaitForSecondsAsync(1.3f);
                await Click(a.pause);await Click(a.pause);
                if(turn>0){await Click(a.mistake,turn+1);await Click(a.undo);}
                await Click(a.finish);
            }
            await Click(a.next);
        }

        static async Awaitable Quiz(int count)
        {
            var q=Get<HerbologyQuiz>();
            for(int n=0;n<count;n++)
            {
                if(n==10){Check(q.history.bell.isPlaying,"bonus");await Click(q.history.start);}
                await Click(q.next);
                Check(q.options.Count(o=>o.check.activeInHierarchy)==1 && q.explanation.activeInHierarchy,"answer");
                if(n< (count==10?7:8) || n==10 || n==11)await Click(q.teams[0].award);
                if(n<6 || n>=10)await Click(q.teams[1].award);
                await Click(q.next);
            }
            Check(D.step==2,"quiz results");
        }

        static async Awaitable Spells()
        {
            var s=Get<SpellLesson>();
            await Click(s.pause);await Click(s.pause);await Click(s.skip);
            for(int i=0;i<10;i++)
            {
                await Click(s.next);
                if(i==0)await Awaitable.WaitForSecondsAsync(2);
                await Click(i<6?s.teams[0].two:s.teams[1].one);
                await Click(s.next);
            }
        }

        static async Awaitable Throws()
        {
            var sides=Get<SubjectResults>().sides;
            await Click(sides[1].plus);await Click(Get<QuidditchJudge>().undo);
            for(int i=0;i<5;i++)
            {
                await Click(i<3?sides[0].plus:sides[0].minus);
                await Click(i<4?sides[1].plus:sides[1].minus);
            }
            Check(Get<QuidditchJudge>().Finished,"throws");
        }

        static async Awaitable Transform()
        {
            await Next();
            var sides=Get<SubjectResults>().sides;
            await Click(sides[0].plus,10);await Click(sides[1].plus,8);
            foreach(var p in Get<TransformationJudge>().panels)await Click(p.addPenalty);
        }

        static async Awaitable Draw()
        {
            var q=Get<DarkArtsLesson>();
            for(int i=0;i<2;i++)
            {
                Check(q.waiting.activeInHierarchy && !q.board.gameObject.activeInHierarchy,"private");
                await Click(q.ready);await Awaitable.WaitForSecondsAsync(1.5f);
                Check(q.ink.Writable && !q.ink.CanUndo && D.darkArts.seconds>295,"fresh layer");
                await Click(q.palette[2+i]);
                var rt=(RectTransform)q.ink.transform;
                var ev=Pointer(rt,new Vector2(-120,0));
                q.ink.OnPointerDown(ev);
                ev.position=Pointer(rt,new Vector2(120,0)).position;
                q.ink.OnDrag(ev);q.ink.OnPointerUp(ev);
                var erase=Pointer(rt,Vector2.zero,true);
                q.ink.OnPointerDown(erase);q.ink.OnPointerUp(erase);
                var layer=(Texture2D)rt.GetComponent<RawImage>().texture;
                Check(layer.GetPixel(600,300).a==0,"eraser");
                await Click(q.undo);Check(layer.GetPixel(600,300).a==1,"undo");
                await Click(q.pause);await Click(q.pause);
                await Click(q.finish);
            }
            Check(q.handoff.activeInHierarchy && !q.board.gameObject.activeInHierarchy,"hidden");
            await Resume();q=Get<DarkArtsLesson>();
            Check(D.darkArts.ink[0]!=D.darkArts.ink[1],"saved drawings");
            await Click(q.beginReview);
            for(int i=0;i<2;i++){
                Check(!q.ink.gameObject.activeSelf && D.darkArts.turn==i,"original");
                await Click(q.reveal);
                Check(q.ink.gameObject.activeInHierarchy && !q.ink.Writable,"result");
                var pixel=((Texture2D)q.ink.GetComponent<RawImage>().texture).GetPixel(600,300);
                Check(pixel.a==1 && (i==0?pixel.g<.5f:pixel.g>.7f),"ink");
                await Click(q.reveal);
            }
            var sides=Get<SubjectResults>().sides;
            await Click(sides[0].plus,10);await Click(sides[1].plus,7);
        }
    }
}
