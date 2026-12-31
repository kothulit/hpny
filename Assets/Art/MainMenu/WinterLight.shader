Shader "HPNY/Winter light"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Tint ("Light", Color) = (1,0.6,0.18,0.6)
        _Snow ("Snow instead of glow", Range(0,1)) = 0
        _Speed ("Speed", Range(0,10)) = 1
        _Phase ("Phase", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            float4 _Tint;
            float _Snow, _Speed, _Phase;

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }

            float flakes(float2 uv,float scale,float t)
            {
                float2 pos=uv*float2(1.7778,1)*scale + float2(t*0.34,t);
                float2 cell=floor(pos);
                float3 seed=frac(cell.xyx*float3(.1031,.1030,.0973));
                seed+=dot(seed,seed.yzx+33.33);
                float3 r=frac((seed.xxy+seed.yzz)*seed.zyx);
                float2 center=0.2+r.xy*.6;
                center.x+=.12*sin(1.5*t+20*r.y);
                float d=length(frac(pos)-center);
                return (1-smoothstep(.005,.032,d))*r.z*r.z;
            }

            float4 frag(v2f i):SV_Target
            {
                float t=_Time.y*_Speed+_Phase;
                float4 col=_Tint*i.color;
                if (_Snow>.5)
                    col.a*=flakes(i.uv,13,t)+flakes(i.uv,23,t*.68+11);
                else
                {
                    float2 p=i.uv*2-1;
                    float a=saturate(1-length(p));
                    col.a*=a*a*a*(.78+.13*sin(t)+.09*sin(2.7*t));
                }
                return col;
            }
            ENDCG
        }
    }
}
