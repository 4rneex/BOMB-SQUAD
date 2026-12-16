Shader "BombSquad/RoomMask"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background+11" }
        Pass
        {
            ColorMask 0
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ HARD_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Data { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Data input)
            {
                Pixel o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(input.vertex.xyz);
                world -= GetWorldSpaceNormalizeViewDir(world) * .015;
                o.pos = TransformWorldToHClip(world);
                return o;
            }
            half4 frag(Pixel input) : SV_Target
            {
                #if defined(HARD_OCCLUSION)
                discard;
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
