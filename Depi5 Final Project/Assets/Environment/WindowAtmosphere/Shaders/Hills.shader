Shader "Hours Between/Distant Hills"
{
 Properties {
 _Zenith("High sky",Color)=(.19,.35,.52,1)
 _Horizon("Low mist",Color)=(.74,.81,.91,1)
 _Ridge("Hills",Color)=(.1,.15,.21,1)
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Zenith,_Horizon,_Ridge;
 CBUFFER_END
 struct A {float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float3 d:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a) {
 V o;
 UNITY_SETUP_INSTANCE_ID(a);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.p=TransformObjectToHClip(a.p);o.d=a.p;return o;
 }
 half4 frag(V i):SV_Target {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 d=normalize(i.d);
 float x=d.z+.37*d.x;
 half3 sky=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(-.03,.65,d.y));
 float ridge=.046+.04*sin(x*13)+.018*sin(x*25)+.009*sin(x*86);
 sky=lerp(lerp(_Ridge.rgb,_Horizon.rgb,.45),sky,smoothstep(ridge-.01,ridge+.01,d.y));
 float nearHill=-.04+.05*cos(x*9)+.013*sin(x*45)+.005*cos(x*146);
 return half4(lerp(_Ridge.rgb,sky,smoothstep(nearHill-.004,nearHill+.004,d.y)),1);
 }
 ENDHLSL
 }
 }
}