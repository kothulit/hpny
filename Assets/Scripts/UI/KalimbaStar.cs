using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Hpny
{
    public sealed class KalimbaStar : MonoBehaviour
    {
        public string note;
        public TMP_Text number;
        public GameObject octave;
        public RectTransform artwork;
        public Image halo, rim, core;
        public CanvasGroup flash;
        public Color idle = new Color32(119, 203, 255, 205);
        public Color prepare = new Color32(74, 236, 255, 255);
        public Color play = new Color32(255, 211, 67, 255);

        public void SetCue(float anticipation, float intensity)
        {
            bool lit = intensity > 0;
            var tint = lit ? play : Color.Lerp(idle, prepare, anticipation);
            rim.color = tint;
            core.color = lit ? new Color32(255,245,176,255) : new Color32(199,247,255,255);
            var glow = lit ? play : (Color)new Color32(0,215,255,255);
            glow.a = lit ? intensity : .135f + anticipation * .865f;
            halo.color = glow;
            flash.alpha = intensity;
            artwork.localScale = Vector3.one * (1 + (lit ? .42f * intensity : .20f * anticipation));
        }

        void Awake()
        {
            number.text = note.TrimEnd('\'');
            octave.SetActive(note.EndsWith("'"));
        }
    }
}
