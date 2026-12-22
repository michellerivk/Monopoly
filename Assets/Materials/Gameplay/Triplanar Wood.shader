Shader "Monopoly/Triplanar Wood"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Wood Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _TextureTiling("Texture Tiling (Repeats per Unit)", Range(0.02, 3)) = 0.22
        _BlendSharpness("Blend Sharpness", Range(1, 8)) = 2
        _Smoothness("Smoothness", Range(0, 1)) = 0.14
        [HideInInspector] _WoodRegion("Wood Region (UV Bounds)", Vector) = (0, 0, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_TexelSize;
            float4 _BaseColor;
            float4 _WoodRegion;
            float _TextureTiling;
            float _BlendSharpness;
            float _Smoothness;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WoodVertex
            #pragma fragment WoodFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _SPECULAR_SETUP 1
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct WoodAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct WoodVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 projectionPosition : TEXCOORD2;
                float3 projectionNormal : TEXCOORD3;
                half4 fogAndVertexLight : TEXCOORD4;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            WoodVaryings WoodVertex(WoodAttributes input)
            {
                WoodVaryings output = (WoodVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertex = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertex.positionCS;
                output.positionWS = vertex.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                // Keep projection aligned with the mesh while measuring distance in world units.
                float4x4 objectToWorld = GetObjectToWorldMatrix();
                float3 scale = float3(
                    length(objectToWorld._m00_m10_m20),
                    length(objectToWorld._m01_m11_m21),
                    length(objectToWorld._m02_m12_m22));
                output.projectionPosition = input.positionOS.xyz * scale;
                output.projectionNormal = input.normalOS / max(scale, 0.00001);
                output.fogAndVertexLight = half4(
                    ComputeFogFactor(vertex.positionCS.z), VertexLighting(vertex.positionWS, output.normalWS));
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(vertex);
                #endif
                return output;
            }

            half3 SampleWoodRegion(float2 uv, float2 regionSize)
            {
                // Mirror the crop at its boundaries and take gradients before folding the UVs.
                float2 cycle = frac(uv * 0.5 + float2(0.185, 0.205));
                float2 mirrored = 1.0 - abs(cycle * 2.0 - 1.0);
                float2 gradientScale = regionSize * (1.0 - 2.0 * step(0.5, cycle));
                float2 uvInTexture = _WoodRegion.xy + mirrored * regionSize;
                return SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uvInTexture,
                    ddx(uv) * gradientScale, ddy(uv) * gradientScale).rgb;
            }

            half3 SampleTriplanarWood(float3 position, float3 normal)
            {
                float3 weights = pow(abs(normalize(normal)), max(_BlendSharpness, 1.0));
                weights /= weights.x + weights.y + weights.z;

                float2 regionSize = max(_WoodRegion.zw - _WoodRegion.xy, _BaseMap_TexelSize.xy);
                float2 regionPixels = regionSize * _BaseMap_TexelSize.zw;
                float2 frequency = float2(regionPixels.y / regionPixels.x, 1.0) * _TextureTiling;

                // The board is modeled with local Z as its thickness, so grain runs along the edges.
                half3 x = SampleWoodRegion(position.yz * frequency, regionSize);
                half3 y = SampleWoodRegion(position.xz * frequency, regionSize);
                half3 z = SampleWoodRegion(position.xy * frequency, regionSize);
                return x * weights.x + y * weights.y + z * weights.z;
            }

            half4 WoodFragment(WoodVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = NormalizeNormalPerPixel(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.bakedGI = SampleSHPixel(half3(0, 0, 0), lighting.normalWS);
                lighting.shadowMask = half4(1, 1, 1, 1);
                lighting.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogAndVertexLight.x);
                lighting.vertexLighting = input.fogAndVertexLight.yzw;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    lighting.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SampleTriplanarWood(input.projectionPosition, input.projectionNormal) * _BaseColor.rgb;
                surface.specular = half3(0.02, 0.02, 0.02);
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1.0;
                surface.alpha = 1.0;

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, lighting.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
