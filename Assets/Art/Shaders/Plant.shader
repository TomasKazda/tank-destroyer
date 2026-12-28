// Leaves, needles and grass: cut-out, moved by the wind, light shines through them. Grass is pressed down by vehicles.
Shader "Tank Destroyer/Plant"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour and shape", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Cutoff("Cut-out", Range(0, 1)) = .4
        _Through("Light through", Range(0, 1)) = .5
        _Sway("Sway of the whole plant, m at 5 m height", Float) = .12
        _Flutter("Trembling of leaves, m", Float) = .03
        _Height("Height with the full sway, m", Float) = 5
        [Toggle] _Press("Pressed by vehicles", Float) = 0
        _Vary("Difference between plants", Range(0, 1)) = .25
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseMap_TexelSize;
            half4 _BaseColor;
            half _Cutoff, _Through, _Sway, _Flutter, _Height, _Press, _Vary, _Cull;
        CBUFFER_END

        float4 _Pressing[8]; // vehicles: place and radius, set by GrassField
        float _WindStrength;

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float3 Origin() { return float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); }

        float3 Blown(float3 world, float3 origin)
        {
            float up = max(0, world.y - origin.y), part = saturate(up / _Height);
            float gust = sin(_Time.y * .9 + dot(origin.xz, float2(.043, .031))) * .5 + sin(_Time.y * 2.3 + dot(origin.xz, float2(.11, -.17))) * .25 + .6;
            world.xz += float2(.8, .6) * (gust * part * part * _Sway * _WindStrength);
            world += sin(_Time.y * float3(5.1, 6.3, 4.7) + world.zxy * 2.7) * (_Flutter * part * _WindStrength);
            if (_Press > .5)
                for (int i = 0; i < 8; i++)
                {
                    float2 away = origin.xz - _Pressing[i].xz;
                    float push = saturate((_Pressing[i].w - length(away)) * 2) * step(.01, _Pressing[i].w);
                    world.y = lerp(world.y, origin.y + up * .15, push);
                    world.xz += normalize(away + .001) * (push * up * .6);
                }
            return world;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForwardOnly" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 tint : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 origin = Origin(), world = TransformObjectToWorld(i.position.xyz);
                float up = saturate((world.y - origin.y) / _Height);
                o.world = Blown(world, origin);
                o.position = TransformWorldToHClip(o.world);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.normal = (half3)TransformObjectToWorldNormal(i.normal);
                float2 r = frac(sin(float2(dot(origin.xz, float2(12.9898, 78.233)), dot(origin.xz, float2(39.346, 11.135)))) * 43758.5453);
                half patch = (half)(sin(origin.x * .061) * sin(origin.z * .047) * .5 + .5);
                o.tint.rgb = 1 + _Vary * (half3((half)r.x * .5 + patch * .7 - .5, (half)r.y * .4 - .2, -.3 * patch));
                o.tint.rgb *= lerp(lerp(.62, 1, _Press), 1, up); // darker down in the crown
                o.tint.rgb *= lerp(1, .55 + .45 * saturate(up * 6), _Press);
                o.tint.a = (half)ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float2 texels = i.uv * _BaseMap_TexelSize.zw;
                float mip = max(0, .5 * log2(max(dot(ddx(texels), ddx(texels)), dot(ddy(texels), ddy(texels)))));
                half a = c.a * (1 + (half)mip * .22); // far leaves must not get thin
                a = saturate((a - _Cutoff) / max(fwidth(a), .0001) + .5);
                clip(a - .02);
                half3 albedo = c.rgb * _BaseColor.rgb * i.tint.rgb, normal = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half fade = GetMainLightShadowFade(i.world);
                half shadow = lerp(sun.shadowAttenuation, 1, fade);
                half facing = dot(normal, sun.direction), front = saturate(facing * .75 + .25);
                half3 view = (half3)GetWorldSpaceNormalizeViewDir(i.world);
                half glow = pow(saturate(dot(-view, sun.direction)), 4) * .8 + saturate(-facing) * .5;
                half3 light = sun.color * shadow * (front + glow * _Through);
                half3 color = albedo * (light + SampleSH(normal));
                color = MixFog(color, i.tint.a);
                return half4(color, a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 world = Blown(TransformObjectToWorld(i.position.xyz), Origin());
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, -_LightDirection * -1, _LightDirection)));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.position = TransformWorldToHClip(Blown(TransformObjectToWorld(i.position.xyz), Origin()));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.position = TransformWorldToHClip(Blown(TransformObjectToWorld(i.position.xyz), Origin()));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.normal = (half3)TransformObjectToWorldNormal(i.normal);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
