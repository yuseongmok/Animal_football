Shader "AnimalFootball/ElephantSway"
{
    Properties { [PerRendererData] _MainTex("Sprite",2D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Cell;
            float2 _Sway;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=(i.uv-_Cell.xy)/_Cell.zw;
                // Soft local warps keep the face still while the ears and idle trunk lag behind a step.
                float ear=1-smoothstep(.08,.27,length((p-float2(.29,.57))*float2(1,1.2)));
                ear+=.55*(1-smoothstep(.04,.15,length(p-float2(.79,.65))));
                float trunk=1-smoothstep(.04,.19,length(p-float2(.77,.32)));
                p.y-=ear*_Sway.x;
                p.x-=trunk*_Sway.y;
                return tex2D(_MainTex,_Cell.xy+clamp(p,.001,.999)*_Cell.zw)*i.color;
            }
            ENDCG
        }
    }
}
