Shader "HPNY/Contract mist"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Tint ("Mist", Color) = (0.02,0.86,0.53,0.72)
        _Speed ("Speed", Range(0,2)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Tint;
            float _Speed;
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p = (i.uv-.5)*float2(2.1,2.6);
                float t = _Time.y*_Speed;
                float2 q = p*float2(8,11);
                q += sin(q.yx*.71 + float2(t,-t));
                float curl = sin(q.y-t+sin(q.x+t)) + .52*cos(q.x*2+q.y+t);
                float edge = abs(p.x) + .075*curl;
                float mist = smoothstep(.45,1.12,edge) * (1-smoothstep(.14,1.2,abs(p.y+.02-.11*curl)));
                float fade = saturate((1.26-abs(p.y))*3);
                return float4(lerp(float3(.013,.005,.07),_Tint.rgb,mist),fade*(.37+mist*.63)*_Tint.a);
            }
            ENDCG
        }
    }
}
