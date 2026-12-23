// Alpha-cut needle cards and bark, lit from both sides.
Shader "SummitRush/Foliage"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        half _Cutoff;

        struct Input { float2 uv_MainTex; float4 color : COLOR; };

        void vert (inout appdata_full v)
        {
            v.color.rgb = GammaToLinearSpace(v.color.rgb);
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            // Mipmaps thin the needles out with distance; boost alpha to keep trees full.
            float2 texel = IN.uv_MainTex * _MainTex_TexelSize.zw;
            float2 dx = ddx(texel), dy = ddy(texel);
            float level = max(0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
            clip(t.a * (1 + level * 0.3) - _Cutoff);

            float3 c = t.rgb * IN.color.rgb;
            o.Albedo = c;
            o.Emission = c * 0.08;
            o.Alpha = 1;
        }
        ENDCG
    }
}
