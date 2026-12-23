// Lit, vertex-coloured surface used by everything on the mountain.
Shader "SummitRush/Lit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Emission ("Self light", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow
        #pragma multi_compile_instancing

        fixed4 _Color;
        half _Emission;

        struct Input { float4 color : COLOR; };

        void vert (inout appdata_full v)
        {
            v.color.rgb = GammaToLinearSpace(v.color.rgb);
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 c = IN.color.rgb * _Color.rgb;
            o.Albedo = c * (1 - _Emission);
            o.Emission = c * _Emission;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
