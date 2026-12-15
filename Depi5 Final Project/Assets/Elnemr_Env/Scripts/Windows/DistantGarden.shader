Shader "Elnemr/Distant garden"
{
    Properties
    {
        _MainTex ("Painted horizon", 2D) = "white" {}
        _Glass ("Leaded glass", 2D) = "white" {}
        _Gain ("Luminance",Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Glass);
            SAMPLER(sampler_Glass);
            CBUFFER_START(UnityPerMaterial)
                float _Gain;
            CBUFFER_END
            struct InData { float3 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutData { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            OutData vert(InData i)
            {
                OutData o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(i.vertex);
                o.positionCS=TransformWorldToHClip(o.world);
                o.uv=i.uv;
                return o;
            }
            half4 frag(OutData i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 sight=normalize(i.world-GetCameraPositionWS());
                float2 garden=float2(-i.world.z-.725, i.uv.y*1.451-.615);
                garden+=float2(-sight.z,sight.y)*.58;
                half4 glass=SAMPLE_TEXTURE2D(_Glass,sampler_Glass,i.uv);
                half3 sky=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,
                    .5+garden/float2(7.5,3.10)+.0009*(glass.rg-.5)).rgb;
                half grazing=1.0-saturate(abs(sight.x));
                half edge=0.09*grazing*grazing;
                return half4((sky*_Gain*glass.b + (.27*glass.a+edge)*half3(.53,.62,.65)),1);
            }
            ENDHLSL
        }
    }
}
