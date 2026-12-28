// Slow river: small waves made of moving noise, sky and sun reflected, the bottom shows near the banks.
Shader "Tank Destroyer/River"
{
    Properties
    {
        _Deep("Deep water", Color) = (.035, .06, .05, 1)
        _Shallow("Shallow water", Color) = (.16, .17, .11, 1)
        _Clear("Metres to the full colour", Float) = 1.6
        _Waves("Height of the waves", Range(0, 1)) = .35
        _Flow("Speed, m/s", Float) = .7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow;
                float _Clear, _Waves, _Flow;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float fog : TEXCOORD2; };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            // uv: metres along and across the river
            float Surface(float2 p, float t)
            {
                return Noise(p * float2(.35, .7) - float2(t * .35, 0)) + .5 * Noise(p * float2(1.1, 1.7) + float2(-t * .9, t * .2)) + .25 * Noise(p * float2(3.1, 3.7) + float2(-t * 2.1, -t * .6));
            }

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Flow, away = length(i.world - _WorldSpaceCameraPos), e = .12 + away * .004;
                float h = Surface(i.uv, t);
                float2 slope = float2(Surface(i.uv + float2(e, 0), t) - h, Surface(i.uv + float2(0, e), t) - h) / e * _Waves * .3 / (1 + away * .012);
                half3 normal = normalize(half3(-slope.x, 1, -slope.y));
                half3 view = (half3)GetWorldSpaceNormalizeViewDir(i.world);
                float2 screen = i.position.xy / _ScaledScreenParams.xy;
                float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - i.position.w;
                float deep = saturate(behind * (abs(view.y) + .15) / _Clear);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half fresnel = .03 + .97 * pow(1 - saturate(dot(normal, view)), 5);
                half3 mirror = reflect(-view, normal);
                mirror.y = abs(mirror.y);
                half3 sky = GlossyEnvironmentReflection(mirror, .12, 1);
                half spark = pow(saturate(dot(normalize(sun.direction + view), normal)), 260) * 3 * sun.shadowAttenuation;
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, deep) * (SampleSH(half3(0, 1, 0)) + sun.color * sun.shadowAttenuation * saturate(sun.direction.y));
                half3 color = lerp(body, sky, fresnel) + sun.color * spark;
                half foam = saturate(1 - behind * 5) * Noise(i.uv * 2.3 - float2(t, 0));
                color = MixFog(lerp(color, sun.color * .35, foam * .35), i.fog);
                return half4(color, saturate(.25 + deep * 1.1 + fresnel) * saturate(behind * 6));
            }
            ENDHLSL
        }
    }
}
