// Hasta la Última Trucha – Muchas piezas de distintos colores dibujadas de una sola vez:
// el color de cada pieza va guardado en sus vértices.
Shader "Trucha/ColorVertice"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half3 c : COLOR; float fog : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.c = i.c.rgb; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i, half cara : VFACE) : SV_Target
            {
                float3 N = normalize(i.n) * (cara > 0 ? 1 : -1);
                Light sol = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 luz = sol.color * saturate(dot(N, sol.direction)) * sol.shadowAttenuation + SampleSH(N);
                return half4(MixFog(i.c * luz, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            float4 vert(A i) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                return ApplyShadowClamping(p);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
