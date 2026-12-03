// Hasta la Última Trucha – Agua del río y de los estanques.
// Color según la profundidad, espuma en la orilla, reflejo del cielo y brillo del sol.
Shader "Trucha/Agua"
{
    Properties
    {
        _BaseColor("Color", Color) = (0.25, 0.72, 0.69, 0.8)
        _BaseMap("Ondas", 2D) = "white" {}
        [Normal] _BumpMap("Relieve", 2D) = "bump" {}
        _Espuma("Espuma en la orilla", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float4 _BumpMap_ST; float _Espuma;
            CBUFFER_END

            struct A { float4 pos : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; float fog : TEXCOORD2; };

            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws);
                o.sp = ComputeScreenPos(o.cs); o.fog = ComputeFogFactor(o.cs.z); return o;
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y; float2 p = i.ws.xz;
                float3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p * 0.23 + float2(0.018, 0.035) * t));
                float3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p.yx * 0.51 + float2(-0.03, 0.022) * t));
                float2 r = n1.xy + n2.xy;
                float3 N = normalize(float3(r.x * 0.35, 1, r.y * 0.35));
                float3 Vd = normalize(GetWorldSpaceViewDir(i.ws));

                float fondo = LinearEyeDepth(SampleSceneDepth(i.sp.xy / i.sp.w), _ZBufferParams);
                float prof = max(0, fondo - i.sp.w) * saturate(Vd.y + 0.15);

                Light sol = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 luz = sol.color * (0.35 + 0.65 * saturate(dot(N, sol.direction))) * lerp(0.45, 1, sol.shadowAttenuation) + SampleSH(N);
                float3 base = lerp(_BaseColor.rgb * 1.1, _BaseColor.rgb * 0.45, saturate(prof / 1.6));
                float3 c = base * luz * 0.8;

                float fres = pow(1 - saturate(dot(normalize(float3(r.x * 0.06, 1, r.y * 0.06)), Vd)), 4);
                float3 cielo = lerp(SampleSH(float3(0, 1, 0)), unity_FogColor.rgb, 0.6);
                c = lerp(c, cielo, fres * 0.45);

                float3 H = normalize(sol.direction + Vd);
                c += sol.color * pow(saturate(dot(N, H)), 180) * 0.7 * sol.shadowAttenuation;

                float borde = 1 - smoothstep(0.02, 0.4, prof + r.x * 0.22 + 0.06 * sin(t * 1.4 + p.x * 0.8 + p.y));
                float esp = saturate(borde) * _Espuma;
                c = lerp(c, lerp(float3(1, 1, 1), _BaseColor.rgb, 0.35) * luz * 0.8, esp);

                float a = saturate(lerp(0.5, 0.95, saturate(prof / 0.7)) * lerp(1, _BaseColor.a, 0.25) + fres * 0.3 + esp * 0.4);
                return half4(MixFog(c, i.fog), a);
            }
            ENDHLSL
        }
    }
}
