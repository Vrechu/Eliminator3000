Shader "Eliminator/LaserAdditive"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _Stripes ("Electric streaks (beam only)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 wpos : TEXCOORD1;
                float3 wnormal : TEXCOORD2;
                float3 snormal : TEXCOORD3;
            };

            sampler2D _MainTex;
            float4 _Color;
            float _Stripes, _LaserTime, _LaserLength, _FlowSpeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnormal = mul((float3x3)unity_ObjectToWorld, float3(v.vertex.xy, 0));
                o.snormal = mul((float3x3)unity_ObjectToWorld, v.normal);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv) * _Color * i.color;
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);

                // glow strips (stripes = -1): fade out when seen edge-on, so no spokes
                float strip = step(_Stripes, -0.5);
                float sf = abs(dot(normalize(i.snormal + 0.0001), V));
                c.a *= lerp(1.0, sf, strip);

                float st = max(_Stripes, 0.0);

                float seg = floor(i.uv.x * 160.0);
                float r = frac(sin(seg * 12.9898) * 43758.5453);
                float tick = floor(_LaserTime * 30.0);
                float crackle = step(0.45, frac(sin((seg + tick * 7.13) * 78.233) * 43758.5453));
                float scroll = i.uv.y * _LaserLength * 0.5 - _LaserTime * _FlowSpeed * (0.4 + r) + r * 7.0;
                float streak = pow(1.0 - frac(scroll), 4.0);
                float flow = 0.6 + 0.8 * streak * crackle;
                c.rgb *= lerp(1.0, flow, st);

                float3 N = normalize(i.wnormal + 0.0001);
                float facing = pow(saturate(abs(dot(N, V))), 2.0);
                float isBeam = step(0.001, st);
                c.a *= lerp(1.0, lerp(0.15, 1.0, facing), isBeam);

                return c;
            }
            ENDCG
        }
    }
}