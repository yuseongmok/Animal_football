Shader "AnimalFootball/InkScreenMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 local:TEXCOORD0; };
            int _SafeCount;
            float4 _SafeRects[16];
            float4 _SafeRadii[16];
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.color=v.color; o.local=v.vertex.xy; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float nearest=100000;
                for(int n=0;n<16;n++)
                {
                    if(n>=_SafeCount) break;
                    float4 safe=_SafeRects[n];
                    float radius=_SafeRadii[n].x;
                    float2 q=abs(i.local-safe.xy)-safe.zw+radius;
                    float distance=length(max(q,0))+min(max(q.x,q.y),0)-radius;
                    nearest=min(nearest,distance);
                }
                // Clear control interiors, with a soft liquid edge only outside them.
                i.color.a*=smoothstep(0,12,nearest);
                return i.color;
            }
            ENDCG
        }
    }
}
