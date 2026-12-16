Shader "BombSquad/HandLines"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vertex
            {
                float4 position : POSITION;
                float4 edge : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Screen
            {
                float4 position : SV_POSITION;
                float3 edge : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Screen Vert(Vertex input)
            {
                Screen output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.edge = input.edge.rgb;
                return output;
            }
            half4 Frag(Screen input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 width = max(fwidth(input.edge), 0.0001);
                float3 inner = smoothstep(width * .18, width * 1.05, input.edge);
                half alpha = 1 - min(inner.x, min(inner.y, inner.z));
                clip(alpha - .02);
                return half4(.93, .97, 1, alpha * .9);
            }
            ENDHLSL
        }
    }
}
