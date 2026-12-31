using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    // Each effect lives on its own editable RectTransform under the ceremony canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FestivalEffect : MaskableGraphic
    {
        public enum Kind { Sky, Rays, Snow, Firework, Confetti, Glow }
        public Kind effect;
        public Color second = Color.white;
        [Range(3, 240)] public int count = 36;
        public float speed = 1, offset;
        float time;

        void Update()
        {
            if (effect == Kind.Sky || effect == Kind.Glow) return;
            time = Time.unscaledTime * speed + offset;
            SetVerticesDirty();
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 17.73f + 5) * 6321.72f, 1);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        static void Stroke(VertexHelper mesh, Vector2 p, Vector2 tail, float w, Color a, Color b)
        {
            var n = Vector2.Perpendicular(tail.normalized) * w;
            int j = mesh.currentVertCount;
            mesh.AddVert(p-n, a, Vector2.zero);
            mesh.AddVert(p+n, a, Vector2.zero);
            mesh.AddVert(p+tail+n*.45f, b, Vector2.zero);
            mesh.AddVert(p+tail-n*.45f, b, Vector2.zero);
            mesh.AddTriangle(j,j+1,j+2);
            mesh.AddTriangle(j,j+2,j+3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var size = rectTransform.rect.size;
            float r = size.x * .5f;
            if (effect == Kind.Sky)
            {
                const int steps = 36;
                for (int y=0; y<=steps; y++)
                for (int x=0; x<=steps; x++)
                {
                    var p = new Vector2(x/(float)steps-.5f,y/(float)steps-.5f);
                    var hue = Color.Lerp(color, second, Mathf.SmoothStep(0,1,.5f+p.x*3));
                    var c = Color.Lerp(hue,Color.black,Mathf.Clamp01(p.magnitude*1.1f));
                    mesh.AddVert(Vector2.Scale(p,size),c,Vector2.zero);
                    if (x==0 || y==0) continue;
                    int n=mesh.currentVertCount-1;
                    mesh.AddTriangle(n-steps-2,n-1,n);
                    mesh.AddTriangle(n,n-steps-1,n-steps-2);
                }
                return;
            }
            if (effect == Kind.Glow || effect == Kind.Rays)
            {
                for(int i=0;i<count;i++)
                {
                    int k=mesh.currentVertCount;
                    float angle=2*Mathf.PI/count;
                    float a=i*angle + time*.07f;
                    bool rays=effect==Kind.Rays;
                    float len = r * (rays ? .6f+.4f*Hash(i) : 1);
                    mesh.AddVert(Vector2.zero,color,Vector2.zero);
                    mesh.AddVert(Dir(a)*len,new Color(color.r,color.g,color.b,0),Vector2.zero);
                    mesh.AddVert(Dir(a+angle*(rays ? .37f : 1))*len,new Color(color.r,color.g,color.b,0),Vector2.zero);
                    mesh.AddTriangle(k,k+2,k+1);
                }
                return;
            }
            for (int i=0;i<count;i++)
            {
                float h=Hash(i), k=Hash(i+67);
                Color c=Color.Lerp(color,second,h);
                if (effect==Kind.Firework)
                {
                    float u=Mathf.Repeat(time, 3.6f);
                    if(u>1.65f) break;
                    var dir=Dir(6.283f*i/count);
                    float dist=r*(.65f+.35f*k)*(1-Mathf.Exp(-u*2.6f));
                    var p=dir*dist-Vector2.up*32*u*u;
                    c.a*=1-Mathf.SmoothStep(0,1,u/1.65f);
                    Stroke(mesh,p,-dir*dist*.55f+Vector2.up*27*u,3,c,Color.clear);
                    Stroke(mesh,p-Vector2.up*2,Vector2.up*5,3,c,c);
                }
                else
                {
                    bool snow=effect==Kind.Snow;
                    float t=Mathf.Repeat(Hash(i+31)+time*(.055f+.075f*k)*(snow?1:2.8f),1);
                    var p=new Vector2(size.x*(h-.5f)+22*Mathf.Sin(time+i),size.y*(.5f-t));
                    if(snow)
                    {
                        float w=1+3*k;
                        c.a*=.6f+.4f*Mathf.Sin(i+time*1.75f);
                        Stroke(mesh,p,Vector2.up*w*1.7f,w,c,c);
                    }
                    else Stroke(mesh,p,Dir(i+time*3)*23,3+5*k,c,c);
                }
            }
        }
    }
}
