Shader "Hours Between/Garden"
{
 Properties {
  _Garden ("Garden", 2D) = "white" {}
  _Sunny ("Sunlight", Range(0,1)) = 0
  _Offset ("Window center", Vector) = (0,0,0,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Garden); SAMPLER(sampler_Garden);
   CBUFFER_START(UnityPerMaterial)
   float4 _Offset;
   float _Sunny;
   CBUFFER_END
   struct Input {float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Output {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 relative:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
   Output vert(Input v) {
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(v.positionOS.xyz);
    o.relative=o.world-TransformObjectToWorld(float3(0,0,0))-_Offset.xyz;
    o.pos=TransformWorldToHClip(o.world);
    return o;
   }
   half4 frag(Output i):SV_Target {
    float3 ray=normalize(i.world-GetCameraPositionWS());
    // Project each eye onto a garden beyond the wall. Bring lower foliage closer.
    float depth=lerp(5,16,smoothstep(-.25,.55,ray.y));
    float3 view=normalize(ray + i.relative/depth);
    float2 uv=.5+float2(atan2(view.z,max(.001,-view.x))*.49,asin(clamp(view.y,-1,1))*.55);
    uv.x=1-abs(1-2*frac(uv.x*.5));
    half3 base=SAMPLE_TEXTURE2D(_Garden,sampler_Garden,saturate(uv)).rgb;
    half lum=dot(base,half3(.25,.65,.1));
    half sky=smoothstep(.28,.82,lum)*smoothstep(.41,.72,uv.y);
    half3 sunny=base*half3(1.52,1.42,.94)+half3(.066,.093,.014)*smoothstep(.06,.46,lum);
    sunny=lerp(sunny,half3(.35,.66,1.02)+lum*.18,sky);
    float sun=saturate(dot(ray,normalize(float3(-1,.46,-.32))));
    sunny+=half3(1,.77,.35)*(.32*pow(sun,24)+1.15*pow(sun,380));
    half3 col=lerp(base*half3(.73,.85,1.0),sunny,_Sunny);
    col = lerp(col, 1.0 - .23 * exp(-max(0,col-.77)/.23), step(.77,col));
    return half4(col,1);
   }
   ENDHLSL
  }
 }
}
