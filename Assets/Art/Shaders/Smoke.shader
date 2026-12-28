// Smoke, dust and fire in one: lit by the sun and the sky, hot parts glow. Vertex colour = tint, the third coordinate = age from 0 to 1.
Shader "Tank Destroyer/Smoke"
{
    Properties
    {
        _MainTex("Puffs", 2D) = "white" {}
        _Hot("Starts as fire", Range(0, 1)) = 0
        _Soft("Metres to fade at a surface", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Soft, _Hot;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; half3 light : TEXCOORD1; half3 shade : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.position.xyz);
                o.position = TransformWorldToHClip(world);
                o.color = i.color;
                o.uv = i.uv.xyz;
                Light sun = GetMainLight();
                o.shade = SampleSH(half3(0, 1, 0));
                o.light = sun.color * .55;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy);
                float behind = LinearEyeDepth(SampleSceneDepth(i.position.xy / _ScaledScreenParams.xy), _ZBufferParams) - i.position.w;
                half near = saturate((i.position.w - .4) * .6);
                half a = t.a * i.color.a * saturate(behind / _Soft) * near;
                half3 c = i.color.rgb * (i.shade + i.light * t.r);
                c = MixFog(c, i.fog);
                half heat = saturate(_Hot * (1.5 - i.uv.z * 1.7) - (1 - t.g) * .5 - t.b * .35);
                half3 glow = half3(1, .33, .06) * smoothstep(0, .35, heat) * 3 + half3(1, .8, .35) * smoothstep(.3, .9, heat) * 5;
                return half4(lerp(c, glow, saturate(heat * 2.2)) * a, a);
            }
            ENDHLSL
        }
    }
}
