// Hasta la Última Trucha – Pasto que se mece con el viento y se aparta cuando pasa Valeria.
Shader "Trucha/Pasto"
{
    Properties
    {
        _Raiz("Color abajo", Color) = (0.30, 0.40, 0.14, 1)
        _Punta("Color arriba", Color) = (0.58, 0.68, 0.28, 1)
        _Seco("Color seco", Color) = (0.78, 0.70, 0.36, 1)
        _Radio("Distancia visible", Float) = 34
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Raiz; float4 _Punta; float4 _Seco; float _Radio;
            CBUFFER_END
            float4 _JugadorPasto;

            // uv.x = azar, uv.y = altura (0 abajo, 1 punta), uv.zw = raíz de la mata (xz)
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float seco : TEXCOORD4; };

            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz); float2 raiz = i.uv.zw; float h = i.uv.y;
                float lejos = saturate((_Radio - distance(raiz, _JugadorPasto.xz)) / 8);
                w.xz = lerp(raiz, w.xz, lejos); w.y -= (1 - lejos) * 0.45 * h;
                float viento = sin(_Time.y * 1.7 + raiz.x * 0.35 + raiz.y * 0.22) + 0.5 * sin(_Time.y * 3.9 + raiz.x * 1.3);
                w.xz += float2(0.055, 0.035) * viento * h * h;
                float2 d = raiz - _JugadorPasto.xz; float l = length(d) + 0.001;
                float empuje = saturate(1 - l / 0.9) * saturate(1.5 - abs(w.y - _JugadorPasto.y));
                w.xz += d / l * empuje * 0.35 * h; w.y -= empuje * 0.18 * h;
                o.ws = w; o.cs = TransformWorldToHClip(w); o.n = i.n; o.uv = i.uv.xy; o.fog = ComputeFogFactor(o.cs.z);
                o.seco = saturate(0.5 + 0.5 * sin(raiz.x * 0.13) * cos(raiz.y * 0.17) + (i.uv.x - 0.5) * 0.7 - 0.45);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                Light sol = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 c = lerp(_Raiz.rgb, lerp(_Punta.rgb, _Seco.rgb, i.seco), i.uv.y) * lerp(0.85, 1.15, i.uv.x);
                float3 luz = sol.color * saturate(dot(normalize(i.n), sol.direction)) * sol.shadowAttenuation + SampleSH(normalize(i.n));
                return half4(MixFog(c * luz, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
