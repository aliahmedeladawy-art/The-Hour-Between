Shader "Elnemr/Transmitted light"
{
    Properties
    {
        _MainTex ("Soft aperture", 2D) = "white" {}
        _Tint ("Light colour", Color) = (1,1,1,1)
        _Strength ("Intensity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Blend One One
            ColorMask RGB
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Strength;
            CBUFFER_END
            struct InData { float3 vertex : POSITION; float2 uv : TEXCOORD0; half4 color: COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutData { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half opacity : COLOR0; UNITY_VERTEX_OUTPUT_STEREO };
            OutData vert(InData i)
            {
                OutData o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(i.vertex);
                o.positionCS=TransformWorldToHClip(o.world);
                o.uv=i.uv;
                o.opacity=i.color.a;
                return o;
            }
            half4 frag(OutData i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half mask=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).r;
                float3 v=i.world-GetCameraPositionWS();
                half nearFade=smoothstep(.05,.72,dot(v,v));
                return half4(_Tint.rgb*(_Strength*mask*nearFade*i.opacity),0);
            }
            ENDHLSL
        }
    }
}
