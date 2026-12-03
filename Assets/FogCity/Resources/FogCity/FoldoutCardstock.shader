Shader "FogCity/FoldoutCardstock"
{
    Properties
    {
        _MainTex ("Paper", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 180

        CGPROGRAM
        #pragma surface Paint Lambert addshadow fullforwardshadows

        sampler2D _MainTex;
        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void Paint(Input surface, inout SurfaceOutput output)
        {
            fixed3 pigment = surface.color.rgb * tex2D(_MainTex, surface.uv_MainTex).rgb;
            output.Albedo = pigment;
            output.Emission = pigment * .07;
            output.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Legacy Shaders/Diffuse"
}
