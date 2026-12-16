Shader "BombSquad/FireFront"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Cloud ("Fire", 2D) = "gray" {}
        _Flow ("Flow", 2D) = "gray" {}
        _Origin ("Source", Vector) = (0,0,1,1)
        _Age ("Age", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Cloud);
            SAMPLER(sampler_Cloud);
            TEXTURE2D(_Flow);
            SAMPLER(sampler_Flow);
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                float _Age;
            CBUFFER_END

            struct Data
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(Data v)
            {
                Pixel output;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(v.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                return output;
            }
            half4 frag(Pixel p) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(p);
                float3 eye = GetCameraPositionWS();
                float3 ray = normalize(p.world - eye);
                float3 source = SafeNormalize(_Origin.xyz - eye);
                float3 up = abs(source.y) > .96 ? float3(0,0,1) : float3(0,1,0);
                float3 right = SafeNormalize(cross(up,source));
                up = cross(source,right);
                float facing = dot(ray,source);
                float2 field = float2(dot(ray,right),dot(ray,up)) / (1.0 + .6 * abs(facing));
                float2 uv = .5 + field * lerp(1.37,.72,_Age);
                uv += float2(.23,-.17) * saturate(-facing);
                float2 flow = SAMPLE_TEXTURE2D(_Flow,sampler_Flow,uv*.84+float2(-.05,.11)*_Age).rg - .5;
                uv += flow * (.018 + .11 * _Age);
                uv.y -= .056 * _Age;
                half3 fire = SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,uv).rgb;
                half heat = .80h + .13h * saturate(facing) + .064h * sin(_Age * 3.14159);
                fire *= heat;
                fire += half3(.018,.004,.001);
                return half4(fire,1);
            }
            ENDHLSL
        }
    }
}
