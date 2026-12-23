// The far range: rock bands, snowfields, forest, sunlight and haze, all worked out per pixel.
Shader "SummitRush/Mountain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile __ SR_MOBILE
            #include "UnityCG.cginc"

            float4 _SunDir, _HazeColor;

            struct v2f { float4 pos : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.vertex.xyz;
                o.n = v.normal;
                return o;
            }

            float hash (float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

            float noise (float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x),
                                 lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x),
                                 lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float fbm (float3 p)
            {
                float v = 0, a = 0.5;
                for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.11 + 5.3; a *= 0.5; }
                return v;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 q = i.p * float3(0.045, 0.02, 0.045); // stretched into gullies
                float3 n = normalize(i.n);
                #ifdef SR_MOBILE
                float here = noise(q);
                float3 bump = float3(here - noise(q + float3(0.35, 0, 0)), 0, here - noise(q + float3(0, 0, 0.35))) * 0.6;
            #else
                float3 bump = float3(fbm(q) - fbm(q + float3(0.35, 0, 0)), 0, fbm(q) - fbm(q + float3(0, 0, 0.35)));
            #endif
                float3 detail = normalize(n + bump * 3.2);

                float patch = fbm(i.p * 0.03);
                float strata = noise(float3(i.p.y * 0.14 + patch * 5, 0, 0));
                float3 rock = lerp(float3(0.035, 0.033, 0.038), float3(0.17, 0.15, 0.14), strata * 0.6 + patch * 0.5);
                float snow = smoothstep(0.56, 0.68, detail.y + (patch - 0.47) * 0.55 + saturate(i.p.y / 220) * 0.14);
                float3 col = lerp(rock, float3(0.8, 0.83, 0.9), snow);

                float trees = smoothstep(-5, -45, i.p.y + (patch - 0.47) * 110) * smoothstep(0.35, 0.6, n.y);
                float3 wood = float3(0.012, 0.028, 0.025) * (0.5 + 1.3 * noise(i.p * 0.45));
                col = lerp(col, wood, trees * 0.9);

                float light = saturate(dot(detail, _SunDir.xyz));
                col *= float3(0.2, 0.29, 0.47) + float3(1.05, 0.95, 0.82) * light;

                float distant = length(i.p.xz);
                float haze = 0.2 + smoothstep(450, 1100, distant) * 0.4 + smoothstep(10, -150, i.p.y) * 0.55;
                col = lerp(col, _HazeColor.rgb, saturate(haze));
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
