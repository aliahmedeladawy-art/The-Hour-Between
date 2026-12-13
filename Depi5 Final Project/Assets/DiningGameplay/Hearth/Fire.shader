Shader "Hours Between/Hearth particles"
{
 Properties { _Glow("Glow",Range(0,3))=1 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha One
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half _Glow;
 CBUFFER_END
 struct A {float4 p:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V {float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 V vert(A i){
 V o=(V)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.color=i.color;return o;}
 half4 frag(V i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float y=i.uv.y;
 float x=(i.uv.x-.5)*2 + .19*y*sin(_Time.y*8+y*7+i.color.g*12);
 float edge=abs(x)/(1.1-.95*y);
 float a=saturate(1-edge*edge)*smoothstep(0,.21,y)*(1-smoothstep(.32,1,y));
 return half4(lerp(half3(1,.48,.065),half3(1,.045,.002),saturate(y+.4*edge))*_Glow,a*i.color.a);
 }
 ENDHLSL
 }
 }
}
