Shader "BombSquad/RoomDepth"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background+10" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ HARD_OCCLUSION
            #include "Packages/com.meta.xr.sdk.core/Shaders/EnvironmentDepth/URP/EnvironmentOcclusionURP.hlsl"
            struct Data
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 pos : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(Data input)
            {
                Pixel output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.pos = float4(input.vertex.xy * 2, 0.5, 1);
                return output;
            }
            float frag(Pixel input) : SV_Depth
            {
                #if !defined(HARD_OCCLUSION)
                discard;
                #endif
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.pos);
                float3 nearPoint = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float3 eye = GetCameraPositionWS();
                float3 ray = (nearPoint - eye) / _ProjectionParams.y;
                float4x4 proj = _EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex];
                float4 origin = mul(proj, float4(eye, 1));
                float4 step = mul(proj, float4(ray, 0));
                float along = 1;
                for (int i = 0; i < 2; i++)
                {
                    float4 samplePos = origin + step * along;
                    float2 depthUV = samplePos.xy / samplePos.w * .5 + .5;
                    if (any(depthUV < 0) || any(depthUV > 1) || step.w < .01) discard;
                    float meters = SampleEnvironmentDepthLinear(depthUV);
                    along = (meters - origin.w) / step.w;
                    if (along < .12 || along > 12) discard;
                }
                float4 clipPos = TransformWorldToHClip(eye + ray * (along + .018));
                float depth = clipPos.z / clipPos.w;
                #if !UNITY_REVERSED_Z
                depth = (depth - UNITY_NEAR_CLIP_VALUE) / (1 - UNITY_NEAR_CLIP_VALUE);
                #endif
                return saturate(depth);
            }
            ENDHLSL
        }
    }
}
