Shader "Hours Between/Window dust"
{
 Properties { _Tint("Daylight",Color)=(.69,.86,1,1) _Strength("Haze",Range(0,.16))=.046 }
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Blend SrcAlpha One
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;
 half _Strength;
 CBUFFER_END
 struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float2 mote:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float2 op:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
 V vert(A a){
 V o=(V)0;
 UNITY_SETUP_INSTANCE_ID(a);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 float3 p=TransformObjectToWorld(a.p.xyz);
 float t=_Time.y*.41+a.mote.y;
 if(a.mote.x>0){
 p+=float3(.045*sin(t),.083*cos(t*.65),.051*cos(t));
 p+=mul((float3x3)UNITY_MATRIX_I_V,float3((a.uv-.5)*a.mote.x,0));
 }
 o.p=TransformWorldToHClip(p);o.uv=a.uv;
 float fade=smoothstep(.28,1.3,distance(GetCameraPositionWS(),p));
 o.op=float2(a.mote.x,fade*(a.mote.x>0?.29+.12*sin(t*1.3):_Strength));
 return o;
 }
 half4 frag(V i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 half2 d=i.uv*2-1;
 half mask=i.op.x>0?saturate(1-dot(d,d)):saturate(1-d.y*d.y)*smoothstep(0,.12,i.uv.x)*(1-smoothstep(.08,1,i.uv.x));
 return half4(_Tint.rgb,i.op.y*mask*mask);
 }
 ENDHLSL
 }
 }
}
