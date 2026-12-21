Shader "University/Stage Velvet"
{
    Properties
    {
        [MainTexture] _BaseMap("Velour · Colour", 2D) = "white" {}
        [Normal] _BumpMap("Velour · Normal", 2D) = "bump" {}
        _Roughness("Velour · Roughness", 2D) = "gray" {}
        [MainColor] _Tint("Dye", Color) = (.88, .55, .45, 1)
        _Sheen("Velvet sheen", Range(0,1)) = .42
        _Opening("Curtain opening", Range(0,1)) = 1
        [NoScaleOffset] _MotionMap("Baked cloth motion", 2D) = "black" {}
        [HideInInspector] _OpenedAt("Time at rail stop", Float) = -2
        _WindSpeed("Breeze speed", Range(0,2)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_Roughness); SAMPLER(sampler_Roughness);
        TEXTURE2D(_MotionMap); SAMPLER(sampler_MotionMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _Opening;
            float4 _MotionMap_TexelSize;
            float _OpenedAt;
            float _WindSpeed;
            half _Sheen;
        CBUFFER_END

        // 烘焙布局由 Curtain_Stage 和 Act01_Drape.exr 共用。每幅 81×25 个点，每行一帧。
        // 0–72 拉轨，72–100 惯性回摆，100–228 循环微风。最后一帧与循环首帧重合。
        float PlaybackFrame()
        {
            if (_Opening < 1) return 72 * _Opening;
            float elapsed = max(0, _Time.y - _OpenedAt);
            if (elapsed < 1.4) return 72 + elapsed * 20;
            return 100 + frac((elapsed - 1.4) * _WindSpeed * (12.0 / 128.0)) * 128;
        }

        float4 ClothPoint(float2 index, float side, float frame)
        {
            index = clamp(index, 0, float2(80,24));
            float column = index.y * 81 + index.x + (side > 0 ? 2025 : 0);
            float2 st = (float2(column, frame) + .5) * _MotionMap_TexelSize.xy;
            float4 sampled = SAMPLE_TEXTURE2D_LOD(_MotionMap, sampler_MotionMap, st, 0);
            // 存的是相对侧幕平面的位移，避免半精度纹理在远离原点处产生抖动。
            sampled.xyz += float3(side * (5.78 - 2.03 * index.x / 80), -1.94, 4.631 - 4.002 * index.y / 24);
            return sampled;
        }

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            half fold : TEXCOORD3;
            float belowRail : TEXCOORD4;
        };

        Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
        {
            Varyings o;
            float side = sign(p.x);
            float frame = PlaybackFrame();
            float2 index = round(uv * float2(80, 24));
            float4 sampled = ClothPoint(index,side,frame);
            float3 across = ClothPoint(index + float2(1,0),side,frame).xyz
                          - ClothPoint(index - float2(1,0),side,frame).xyz;
            float3 down = ClothPoint(index + float2(0,1),side,frame).xyz
                        - ClothPoint(index - float2(0,1),side,frame).xyz;
            o.positionWS = TransformObjectToWorld(sampled.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(side * cross(across, down));
            o.uv = float2(uv.x * 19, (4.638 - p.z) * 2.75);
            o.belowRail = 4.605 - sampled.z;
            o.fold = sampled.a;
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Velvet"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            half3 VelvetLight(Light light, half3 n, half3 v, half roughness)
            {
                half nl = dot(n, light.direction);
                half wrap = saturate((nl + .23h) / 1.23h);
                half retro = pow(saturate(dot(v,light.direction)), 4.0h);
                return light.color * light.distanceAttenuation * wrap * (.84h + retro * roughness * .2h);
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half face = IS_FRONT_VFACE(facing, 1.0h, -1.0h);
                half3 n = normalize(i.normalWS) * face;
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 t = normalize(cross(abs(n.y) < .98 ? half3(0,1,0) : half3(0,0,1),n));
                half3 micro = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
                n = normalize(n + .32h * (micro.x * t + micro.y * cross(n,t)));
                half rough = SAMPLE_TEXTURE2D(_Roughness,sampler_Roughness,i.uv).r;
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * _Tint.rgb;
                half3 irradiance = max(SampleSH(n),.11h) + VelvetLight(GetMainLight(), n,v,rough);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        irradiance += VelvetLight(GetAdditionalLight(lightIndex, i.positionWS), n,v,rough);
                    LIGHT_LOOP_END
                #endif
                // 侧视时短绒散射形成较宽的柔光；褶谷保持暗红。
                half pile = pow(1 - saturate(dot(n,v)), 3.1h) * _Sheen * rough;
                half nap = SAMPLE_TEXTURE2D(_Roughness,sampler_Roughness,i.uv * .29).r;
                half3 dye = baseColor * clamp(1 + (nap - .74h) * 1.2h, .78h, 1.17h)
                    + sqrt(baseColor) * pile;
                // 限制靠近舞台顶灯时的高光强度，保住暗红绒面的颜色。
                irradiance *= rcp(1 + .56h * max(0, irradiance.r - 1.1h));
                half3 result = dye * irradiance * lerp(.42h, 1.18h, face > 0 ? i.fold : 1 - i.fold);
                // 布头收在轨道内。包边随布头走，两行压线在远景自然淡出。
                float h = i.belowRail;
                float pixel = max(fwidth(h), .0005);
                float edge = abs(h - .087);
                float band = 1 - smoothstep(.087 - pixel, .087 + pixel, h);
                float stitch = 1 - smoothstep(.0006, .0015 + pixel, min(edge, abs(h - .074)));
                result *= lerp(.36h, 1.0h, smoothstep(0, .128, h));
                result *= 1 - .14 * band - .32 * stitch * saturate(.003 / pixel);
                return half4(result,1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma target 3.5
            #pragma fragment Normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Normals(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(facing, 1, -1);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * .5 + .5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma target 3.5
            #pragma fragment Depth
            half4 Depth(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
