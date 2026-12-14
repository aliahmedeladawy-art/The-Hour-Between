Shader "Hours Between/Window Dust"
{
 Properties
 {
    [Header(Light)]
    _Tint("Daylight Tint",Color)=(1,.834,.51,1)
    _Haze("Light Ray Intensity", Range(0,.16))=.032
    _Falloff("Light Ray Falloff", Range(1,5))=2
    [Header(Dust)]
    _Dust("Dust Particle Intensity",Range(0,2))=.9
    _Size("Particle Size Multiplier",Range(.1,3))=1
    _Speed("Animation Speed",Range(0,2))=.41
    _Horizontal("Horizontal Movement",Range(0,.2))=.045
    _Vertical("Vertical Movement",Range(0,.2))=.083
    _Depth("Depth Movement",Range(0,.2))=.051
    _Fade("Camera Fade Distance",Range(.4,2))=1.3
    _Variation("Particle Brightness Variation",Range(0,.28))=.12
 }
 SubShader
 {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Blend SrcAlpha One
    Cull Off
    ZWrite Off
    ZTest LEqual
    Pass
    {
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float _Haze,_Falloff,_Dust,_Size,_Speed,_Horizontal,_Vertical,_Depth,_Fade,_Variation;
        CBUFFER_END
        struct Input {
            float3 positionOS:POSITION;
            float2 uv:TEXCOORD0;
            float4 info:TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Output {
            float4 pos:SV_POSITION;
            half2 uv:TEXCOORD0;
            half2 weight:TEXCOORD1;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Output vert(Input v)
        {
            Output o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 p=TransformObjectToWorld(v.positionOS);
            bool dust=v.info.x>0;
            half strength=_Haze*v.info.z;
            if(dust){
                float t=_Time.y*_Speed*v.info.w+v.info.y;
                p+=float3(_Horizontal*sin(t),_Vertical*cos(t*.65+v.info.y),_Depth*cos(t));
                float2 corner=(v.uv-.5)*v.info.x*_Size;
                p+=UNITY_MATRIX_V[0].xyz*corner.x+UNITY_MATRIX_V[1].xyz*corner.y;
                strength=_Dust*v.info.z*(.29+_Variation*sin(t*1.3));
            }
            strength*=smoothstep(.28,_Fade,distance(p,GetCameraPositionWS()));
            o.pos=TransformWorldToHClip(p);
            o.uv=v.uv;
            o.weight=half2(strength,dust?1:0);
            return o;
        }
        half4 frag(Output i):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            half2 d=i.uv*2-1;
            half mask;
            if(i.weight.y>.5){
                mask=saturate(1-dot(d,d));
                mask*=mask;
            }else{
                mask=saturate(1-d.y*d.y)*smoothstep(0,.12,i.uv.x)*(1-smoothstep(.08,1.,i.uv.x));
                mask=pow(saturate(mask),_Falloff);
            }
            return half4(_Tint.rgb,mask*i.weight.x);
        }
        ENDHLSL
    }
 }
}