// Wet, living tissue (living airway, docs/superpowers/specs/2026-12-24-living-airway-design.md).
// The close-up texture is laid on from three sides (no UVs needed), so any mesh can use it, boxes too.
// Two values are set for the whole game by AirwayMood: _AirwayFill (0 = breathed out, 1 = breathed in)
// and _TissueLow (1 = Low graphics: no close-up texture).
Shader "Pathogen Commander/Tissue"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (0.85, 0.42, 0.45, 1)
        _DeepColor ("Colour in the grooves", Color) = (0.45, 0.10, 0.16, 1)
        _VeinColor ("Blood vessels", Color) = (0.45, 0.05, 0.14, 1)
        _VeinAmount ("Blood vessels: how strong", Range(0, 1)) = 0.6
        [NoScaleOffset] _DetailMap ("Close-up (rg bumps, b vessels, a height)", 2D) = "gray" {}
        _Tiling ("Close-up repeats per metre", Float) = 0.22
        _Bump ("Bumps", Range(0, 2)) = 1
        _Wet ("Wet shine", Range(0, 2)) = 0.7
        _Sharp ("Shine sharpness", Range(0, 1)) = 0.6
        [HDR] _RimColor ("Edge glow (light through thin tissue)", Color) = (0.55, 0.16, 0.18, 1)
        _RimPower ("Edge glow width (higher = thinner)", Range(0.5, 8)) = 2.5
        _Swell ("Swells with the breath (metres)", Range(0, 0.6)) = 0
        _Flow ("Texture drifts (metres per second, xyz)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _DeepColor;
            half4 _VeinColor;
            half4 _RimColor;
            float4 _Flow;
            float _Tiling;
            float _Swell;
            half _VeinAmount;
            half _Bump;
            half _Wet;
            half _Sharp;
            half _RimPower;
        CBUFFER_END

        float _AirwayFill;
        float _TissueLow;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // The walls move away from the middle as the airway fills with air, in a slow wave along it.
        float3 Breathe(float3 positionWS, float3 normalWS, half amount)
        {
            float wave = 0.75 + 0.25 * sin(positionWS.z * 0.35 + positionWS.y * 0.5 + _Time.y * 0.7);
            return positionWS - normalWS * (_Swell * amount * _AirwayFill * wave);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #define _SPECULAR_COLOR 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half4 fogAndVertexLight : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 positionWS = Breathe(TransformObjectToWorld(v.positionOS.xyz), normalWS, v.color.a);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = half3(normalWS);
                o.color = v.color;
                half3 vertexLight = half3(0, 0, 0);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    vertexLight = VertexLighting(positionWS, o.normalWS);
                #endif
                o.fogAndVertexLight = half4(ComputeFogFactor(o.positionCS.z), vertexLight);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                half3 geometryNormal = normalize(i.normalWS);
                half3 normalWS = geometryNormal;
                half height = 0.6, vein = 0;
                if (_TissueLow < 0.5)
                {
                    float3 p = (i.positionWS + _Flow.xyz * _Time.y) * _Tiling;
                    half3 w = pow(abs(geometryNormal), 4);
                    w /= (w.x + w.y + w.z);
                    half4 sx = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.zy);
                    half4 sy = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xz);
                    half4 sz = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xy);
                    half2 bx = (sx.rg * 2 - 1) * _Bump, by = (sy.rg * 2 - 1) * _Bump, bz = (sz.rg * 2 - 1) * _Bump;
                    normalWS = normalize(geometryNormal
                        + half3(0, bx.y, bx.x) * w.x + half3(by.x, 0, by.y) * w.y + half3(bz.x, bz.y, 0) * w.z);
                    height = sx.a * w.x + sy.a * w.y + sz.a * w.z;
                    vein = sx.b * w.x + sy.b * w.y + sz.b * w.z;
                }

                half3 viewDir = half3(GetWorldSpaceNormalizeViewDir(i.positionWS));
                half facing = saturate(dot(normalWS, viewDir));

                SurfaceData s = (SurfaceData)0;
                half3 albedo = lerp(_DeepColor.rgb, _BaseColor.rgb, saturate(height * 1.35));
                albedo = lerp(albedo, _VeinColor.rgb, vein * _VeinAmount);
                s.albedo = albedo * i.color.rgb;
                s.specular = half3(1, 0.93, 0.9) * (_Wet * 0.5 * (0.4 + 0.6 * height));
                s.smoothness = _Sharp;
                s.occlusion = 1;
                s.alpha = 1;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = normalWS;
                input.viewDirectionWS = viewDir;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                input.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1), i.fogAndVertexLight.x);
                input.vertexLighting = i.fogAndVertexLight.yzw;
                input.bakedGI = SampleSH(normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                // Light through thin tissue at the edges, and the wet glint you'd get from a light on your head.
                half rim = pow(1 - facing, _RimPower);
                half glint = pow(facing, 48) * _Wet * 0.35 * (1 - _TissueLow);
                s.emission = _RimColor.rgb * rim * i.color.rgb * (0.35 + input.bakedGI) + input.bakedGI * glint;

                half4 color = UniversalFragmentBlinnPhong(input, s);
                color.rgb = MixFog(color.rgb, input.fogCoord);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(Breathe(TransformObjectToWorld(v.positionOS.xyz), normalWS, v.color.a));
                return o;
            }

            half Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.normalWS = half3(normalWS);
                o.positionCS = TransformWorldToHClip(Breathe(TransformObjectToWorld(v.positionOS.xyz), normalWS, v.color.a));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
