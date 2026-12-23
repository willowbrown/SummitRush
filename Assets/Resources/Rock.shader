// Speckled, fissured granite with snow settled wherever the surface faces up.
Shader "SummitRush/Rock"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0

        struct Input { float3 worldPos; float3 worldNormal; };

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
            for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.13 + 7.1; a *= 0.5; }
            return v;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 p = IN.worldPos;
            float broad = fbm(p * 1.6);
            float fissure = 1 - smoothstep(0.0, 0.07, abs(fbm(p * float3(2.4, 4.5, 2.4)) - 0.47));
            float speckle = noise(p * 28);
            float3 stone = lerp(float3(0.045, 0.043, 0.045), float3(0.22, 0.2, 0.19), broad);
            stone *= (0.8 + speckle * 0.45) * (1 - fissure * 0.55);
            float snow = smoothstep(0.5, 0.66, IN.worldNormal.y + (fbm(p * 3.7) - 0.47) * 0.9);
            o.Albedo = lerp(stone, float3(0.78, 0.82, 0.9), snow);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
