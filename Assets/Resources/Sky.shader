// Gradient winter sky with a sun and drifting cloud.
Shader "SummitRush/Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.73, 0.82, 0.93, 1)
        _Zenith ("Zenith", Color) = (0.17, 0.38, 0.72, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile __ SR_MOBILE
            #include "UnityCG.cginc"

            fixed4 _Horizon, _Zenith;
            float4 _SunDir;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            float fbm (float2 p)
            {
                float v = 0, a = 0.5;
                #ifdef SR_MOBILE
                for (int i = 0; i < 3; i++)
            #else
                for (int i = 0; i < 5; i++)
            #endif
                { v += a * noise(p); p = p * 2.07 + 11.3; a *= 0.5; }
                return v;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.55));

                float2 uv = d.xz / (up + 0.18) * float2(1.1, 2.2) + float2(_Time.y * 0.006, 0);
                float cloud = smoothstep(0.46, 0.78, fbm(uv)) * smoothstep(0.02, 0.16, d.y);
                col = lerp(col, float3(0.98, 0.98, 1.0), cloud * 0.85);

                float3 sun = _SunDir.xyz;
                float s = saturate(dot(d, sun));
                col += float3(1.0, 0.9, 0.7) * (pow(s, 1500) * 1.2 + pow(s, 24) * 0.18);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
