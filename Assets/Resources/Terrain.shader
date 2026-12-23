// Snow on the ground: per-pixel drifts and grain, sparkle, and corduroy where vertex alpha says it is groomed.
Shader "SummitRush/Terrain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile __ SR_MOBILE

        struct Input { float4 color : COLOR; float3 worldPos; };

        void vert (inout appdata_full v)
        {
            v.color.rgb = GammaToLinearSpace(v.color.rgb);
        }

        float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

        float noise (float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                        lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
        }

        // Height in metres of the snow surface detail.
        float relief (float2 p, float groomed, float fine, float ridges)
        {
            float drifts = noise(p * float2(0.45, 0.8)) * 0.16 + noise(p * 1.9) * 0.045;
            float chop = noise(p * 6) * 0.015 + noise(p * 17) * 0.004;
            float cord = sin(p.x * 32) * 0.0022;
            return drifts * (1 - groomed * 0.85) + chop * fine * (1 - groomed * 0.82) + cord * groomed * ridges;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            float away = distance(IN.worldPos, _WorldSpaceCameraPos);
            float fine = saturate(1 - away / 40);
            float ridges = saturate(1 - away / 14);
            float g = IN.color.a;

        #ifdef SR_MOBILE
            o.Normal = float3(0, 0, 1);
        #else
            const float e = 0.025;
            float h = relief(p, g, fine, ridges);
            float hx = relief(p + float2(e, 0), g, fine, ridges);
            float hz = relief(p + float2(0, e), g, fine, ridges);
            o.Normal = normalize(float3((h - hx) / e, (h - hz) / e, 1));
        #endif

            float3 c = IN.color.rgb * 0.9;
            c *= 0.93 + 0.1 * noise(p * 0.11) + 0.04 * noise(p * 0.6);
            o.Albedo = c;
            float glint = step(0.988, hash(floor(p * 45))) * saturate(1 - away / 20);
            o.Emission = glint * 0.5;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
