using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class VictoryCeremony : MonoBehaviour
    {
        [Serializable]
        public class Theme
        {
            public House house;
            public Color accent;
            public RectTransform mascot;
        }
        [Serializable]
        public class Clock
        {
            public Image emblem, ribbon, falling;
            public Image[] jewels;
            public TMP_Text title, score;
            public RectTransform neck;
            [NonSerialized] public int target;
            [NonSerialized] public Vector2 start;

            public void Bind(Theme theme, int points)
            {
                target = points;
                title.text = theme.house.title;
                emblem.sprite = theme.house.emblem;
                ribbon.color = theme.accent;
                start = falling.rectTransform.anchoredPosition;
                falling.color = Color.Lerp(theme.accent, Color.white, .1f);
                foreach (var item in jewels) item.color = falling.color;
            }

            public void Tick(float t, int max)
            {
                int total = target>0 ? Mathf.Max(1, Mathf.RoundToInt(jewels.Length * target / (float)max)) : 0;
                float n = total * t;
                score.text = Mathf.RoundToInt(target*t).ToString();
                for(int i=0;i<jewels.Length;i++) jewels[i].enabled = i < Mathf.FloorToInt(n);
                falling.enabled = t<1 && total>0;
                if(!falling.enabled) return;
                float u = Mathf.Repeat(n,1);
                var end = jewels[Mathf.Min((int)n,jewels.Length-1)].rectTransform.anchoredPosition;
                var rt = falling.rectTransform;
                rt.anchoredPosition = u<.5f ? Vector2.Lerp(start,neck.anchoredPosition,4*u*u) :
                    Vector2.Lerp(neck.anchoredPosition,end,2*u-1);
                rt.localScale = Vector3.one*(.55f+Mathf.Abs(u-.5f));
                rt.localRotation = Quaternion.Euler(0,0,100*u);
            }
        }

        public Theme[] themes;
        public Clock[] clocks;
        public GameObject[] panels;
        public GameObject navigation, practice, environment, burst, hiddenCup;
        public FestivalEffect awardSky, winterSky;
        public RectTransform velvet, trophy;
        public RectTransform[] candles, garlands;
        public Image[] banners, crests;
        public TMP_Text winner, points, announcement, awardTitle;
        public Button skip, unveil, lights;
        public AudioSource fanfare, chime;
        public GameObject[] closedEyes;
        [Min(1)] public float duration = 12;
        [Min(.1f)] public float liftAt = 2.65f;
        [Min(.3f)] public float revealTime = 1.9f;
        public string previewLeft = "Gryffindor", previewRight = "Slytherin";
        public int previewLeftPoints = 92, previewRightPoints = 84;
        public int Page { get; private set; }
        float elapsed;
        bool lifting;
        int maximum, previous;
        Vector2 drapeOrigin, cupOrigin;
        Vector2[] candlePositions;
        Theme first, other;

        Theme Find(string id) => Array.Find(themes,t=>t.house.id==id);
        static string Score(int value)
        {
            int n=Mathf.Abs(value);
            string unit = n%100>=11 && n%100<=14 ? "очков" :
                n%10==1 ? "очко" : n%10>=2 && n%10<=4 ? "очка" : "очков";
            return value+" "+unit;
        }

        public void Begin(TournamentState state)
        {
            navigation.SetActive(false);
            practice.SetActive(false);
            bool preview = TournamentSession.Practice && state.results.Count==0;
            var a = Find(preview ? previewLeft : state.left);
            var b = Find(preview ? previewRight : state.right);
            int x = preview ? previewLeftPoints : state.leftScore;
            int y = preview ? previewRightPoints : state.rightScore;
            clocks[0].Bind(a,x);
            clocks[1].Bind(b,y);
            maximum = Mathf.Max(1,Mathf.Max(x,y));
            first = y>x ? b : a;
            other = x==y ? b : first;
            bool tie = first!=other;
            winner.text = (tie ? a.house.title+" и "+b.house.title : first.house.title).ToUpperInvariant();
            points.text = (tie ? "У каждого по " : "")+Score(Mathf.Max(x,y));
            if(tie)
            {
                awardTitle.text = "Кубок на двоих!";
                announcement.text = "И Кубок школы разделят…";
            }
            for(int i=0;i<2;i++)
            {
                var theme=i==0 ? first : other;
                crests[i].sprite=theme.house.emblem;
                banners[i].color=theme.accent;
            }
            foreach(var theme in themes)
            {
                var rt=theme.mascot;
                rt.gameObject.SetActive(theme==first || theme==other);
                if(tie) {
                    rt.localScale*=.69f;
                    rt.anchoredPosition+=new Vector2(theme==first?-101:101,0);
                }
            }
            awardSky.color=winterSky.color=first.accent;
            awardSky.second=winterSky.second=other.accent;
            drapeOrigin=velvet.anchoredPosition;
            cupOrigin=trophy.anchoredPosition;
            candlePositions=Array.ConvertAll(candles,c=>c.anchoredPosition);
            skip.onClick.AddListener(Advance);
            unveil.onClick.AddListener(Advance);
            lights.onClick.AddListener(Advance);
            Open(0);
            Count(0);
        }

        void Open(int index)
        {
            Page=index;
            elapsed=0;
            for(int i=0;i<panels.Length;i++)panels[i].SetActive(i==Page);
            environment.SetActive(Page<2);
            
            if(Page==2) lights.gameObject.SetActive(false);
        }

        public void Advance()
        {
            if(Page==0) Open(1);
            else if(Page==1 && !lifting)
            {
                lifting=true;
                elapsed=0;
                unveil.gameObject.SetActive(false);
                fanfare.Play();
            }
            else if(Page==2) Open(3);
        }

        void Count(float fraction)
        {
            foreach(var clock in clocks)clock.Tick(fraction,maximum);
            int step=Mathf.FloorToInt(fraction*clocks[0].jewels.Length);
            if(step!=previous && chime.clip)chime.Play();
            previous=step;
        }

        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            if(fanfare.isPlaying && fanfare.clip.length-fanfare.time<.65f)
                fanfare.volume=Mathf.MoveTowards(fanfare.volume,0,Time.unscaledDeltaTime*1.5f);
            if(Page==0)
            {
                float t=Mathf.Clamp01(elapsed/duration);
                Count(t*(1.65f-.65f*t));
                if(t>=1 && elapsed>=duration+1.8f)Open(1);
            }
            else if(Page==1)
            {
                for(int i=0;i<candles.Length;i++)
                    candles[i].anchoredPosition=candlePositions[i]+Vector2.up*12*Mathf.Sin(i+elapsed*2);
                if(!lifting)return;
                float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(liftAt,liftAt+1.1f,elapsed));
                velvet.anchoredPosition=drapeOrigin+new Vector2(1220*u*u,720*u);
                velvet.localRotation=Quaternion.Euler(0,0,-58*u);
                burst.SetActive(u>.02f);
                hiddenCup.SetActive(u>.01f);
                if(elapsed>=liftAt+revealTime) Open(2);
            }
            else if(Page==2)
            {
                trophy.anchoredPosition=cupOrigin+Vector2.up*9*Mathf.Sin(elapsed*2);
                lights.gameObject.SetActive(elapsed>1.1f);
            }
            else
            {
                foreach(var theme in themes)
                    if(theme.mascot.gameObject.activeSelf)
                    {
                        var rt=theme.mascot;
                        float phase=elapsed+(theme==first?0:2);
                        rt.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(phase*1.8f));
                        var s=rt.localScale;
                        s.y=s.x*(.97f+.03f*Mathf.Cos(phase*3)-.48f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(phase*.74f+3)),16));
                        rt.localScale=s;
                    }
                for(int i=0;i<closedEyes.Length;i++)
                    closedEyes[i].SetActive(Mathf.Repeat(elapsed+i*.86f,4.7f)<.13f);
                for(int i=0;i<garlands.Length;i++)
                    garlands[i].GetComponent<Image>().color=Color.Lerp(new Color(.7f,.68f,.63f),Color.white,.5f+.5f*Mathf.Sin(elapsed*3+i));
            }
        }
    }
}
