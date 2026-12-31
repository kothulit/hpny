using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    public sealed class HistoryBonus : MonoBehaviour
    {
        [Min(1)] public int firstBonus = 10;
        public TMP_Text[] awards;
        public Button start;
        public AudioSource bell;
        public RectTransform[] papers;
        public RectTransform book;
        public Image[] bonusMarkers;
        [Min(.1f)] public float flightTime = 1.1f;
        public float arc = 110f;
        Vector2[] targets;
        Quaternion[] angles;
        float elapsed;

        void Awake()
        {
            targets = new Vector2[papers.Length];
            angles = new Quaternion[papers.Length];
            for (int i = 0; i < papers.Length; i++)
            {
                targets[i] = papers[i].anchoredPosition;
                angles[i] = papers[i].localRotation;
            }
        }

        void OnEnable()
        {
            elapsed = 0;
            bell.Play();
            Animate();
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            Animate();
        }

        void Animate()
        {
            for (int i = 0; i < papers.Length; i++)
            {
                float t = Mathf.Max(0, elapsed - i * .065f);
                float u = Mathf.Clamp01(t / flightTime);
                float wave = Mathf.Sin(t * 3f + i);
                float side = i % 2 == 0 ? 1 : -1;
                var pos = Vector2.Lerp(book.anchoredPosition, targets[i], u * (2 - u));
                pos.y += arc * 4 * u * (1 - u) + 8 * wave * u;
                papers[i].anchoredPosition = pos;
                papers[i].localRotation = angles[i] * Quaternion.Euler(0, 0, side * 230 * (1 - u) + 9 * wave);
                papers[i].localScale = Vector3.one * Mathf.Min(1, u * 3);
            }
        }
    }
}
