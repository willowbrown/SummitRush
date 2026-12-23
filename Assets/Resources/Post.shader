// Camera-like finishing: glow around bright snow, filmic tone curve and a soft vignette.
Shader "Hidden/SummitRush/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom;
    float4 _MainTex_TexelSize;

    float3 box (float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb
              + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: keep only what is brighter than white
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float3 c = box(i.uv, 1);
                float b = max(c.r, max(c.g, c.b));
                return float4(c * max(0, b - 0.95) / max(b, 0.001), 1);
            }
            ENDCG
        }
        Pass // 1: blur
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target { return float4(box(i.uv, 1.5), 1); }
            ENDCG
        }
        Pass // 2: combine and tone map
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bloom, i.uv).rgb * 0.45;
                c *= 0.95;
                c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
                float luma = dot(c, float3(0.2126, 0.7152, 0.0722));
                c = lerp(luma.xxx, c, 1.08);
                float2 d = i.uv - 0.5;
                c *= 1 - dot(d, d) * 0.38;
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
