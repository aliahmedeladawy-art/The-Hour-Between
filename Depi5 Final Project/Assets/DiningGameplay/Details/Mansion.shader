Shader "Hours Between/Window and age"
{
 Properties
 {
  [MainTexture] _BaseMap("Original texture",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
  _Smoothness("Polish",Range(0,1))=.2
  _Wear("Dust and fading",Range(0,1))=.2
  _Shade("Edge darkening",Range(0,1))=.4
  _Sun("Window strength",Range(0,3))=1
  _SunColor("Daylight",Color)=(1,.85,.6,1)
  _Center("Room centre from pivot",Vector)=(0,0,0,0)
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull [_Cull]
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _Center;
    half4 _BaseColor, _SunColor;
    half _Smoothness, _Wear, _Shade, _Sun, _Cull;
   CBUFFER_END
   struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; float3 room:TEXCOORD3; half4 lit:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
   V Vert(A i){
    V o=(V)0;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(i.p.xyz);
    o.pos=TransformWorldToHClip(o.world);
    o.room=o.world-TransformObjectToWorld(float3(0,0,0))-_Center.xyz;
    o.n=TransformObjectToWorldNormal(i.n);
    o.uv=TRANSFORM_TEX(i.uv,_BaseMap);
    o.lit=half4(VertexLighting(o.world,o.n),ComputeFogFactor(o.pos.z));
    return o;
   }
   half4 Frag(V i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.room;
    half3 col=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half3 n=normalize(i.n);
    // Soften the edges of the room without screen-space effects.
    float3 edges=float3(6.8,2.12,4.65)-abs(p-float3(0,2.12,0));
    half edge=min(max(edges.x,edges.z),min(max(edges.x,edges.y),max(edges.z,edges.y)));
    half occlusion=1-_Shade*(1-smoothstep(0,.65,edge));
    half grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*3.71+.31).g;
    half dust=_Wear*saturate(.15+grain*1.45+.23*saturate(n.y));
    col=lerp(col,half3(.19,.175,.15)*(.48+grain),dust);
    // Project a three-by-two window from the garden side, fixed to the room in both timelines.
    float reach=p.x+6.8;
    float2 pane=float2(p.z+2.49-reach*.23,p.y+reach*.56-1.82);
    float2 cell=abs(frac(pane/float2(.73,1.38)+float2(.5,0))-.5);
    half bars=(1-smoothstep(.415,.49,cell.x))*(1-smoothstep(.43,.49,cell.y));
    half beam=(1-smoothstep(1,1.13,abs(pane.x)))*(1-smoothstep(1.29,1.44,abs(pane.y)));
    half sun=beam*bars*_Sun*saturate(n.y)*saturate(1-reach*.095);
    InputData d=(InputData)0;
    d.positionWS=i.world;d.normalWS=n;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
    d.shadowCoord=TransformWorldToShadowCoord(i.world);d.vertexLighting=i.lit.rgb;
    d.bakedGI=SampleSH(n);d.shadowMask=half4(1,1,1,1);
    d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
    SurfaceData s=(SurfaceData)0;
    s.albedo=col*occlusion;s.alpha=1;s.occlusion=1;s.smoothness=_Smoothness*(1-dust);
    s.emission=(col+.035)*_SunColor.rgb*sun;
    half4 result=UniversalFragmentPBR(d,s);
    result.rgb=MixFog(result.rgb,i.lit.a);
    return result;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
