Shader "Hours Between/Continuous Damask"
{
 Properties
 {
    _BaseMap("Intact damask",2D)="white"{}
    _Wear("Worn damask",2D)="white"{}
    _Tint("Patina",Color)=(.86,.84,.78,1)
 }
 SubShader
 {
    Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
        Tags { "LightMode"="UniversalForwardOnly" }
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_Wear); SAMPLER(sampler_Wear);
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        CBUFFER_END
        struct A {float3 p:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct V {float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1;half3 light:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO};
        V vert(A a)
        {
            V o;
            UNITY_SETUP_INSTANCE_ID(a);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.world=TransformObjectToWorld(a.p);
            o.p=TransformWorldToHClip(o.world);
            o.uv=a.uv;
            half3 n=TransformObjectToWorldNormal(a.normal);
            Light sun=GetMainLight();
            o.light=SampleSH(n)+sun.color*saturate(dot(n,sun.direction))*.3h;
            return o;
        }
        half4 frag(V i):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            // Mirror about the centres of two flowers; keep wood and cornice aligned.
            float t=i.uv.x;
            float v=clamp(i.uv.y-.00846,.003,.998);
            float fold=abs(frac(t*.5)*2-1);
            float paper=.024+fold*.949;
            float wood=.082+fold*.83;
            float2 uv=float2(v<.232?wood:paper,v);
            half3 clean=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
            float3 p=i.world;
            float along=p.x+p.z;
            // Offset the damaged areas on each wall, even across the corners.
            float side=step(6.69,p.x)+2*step(28.43,p.z)+3*step(p.z,18.69);
            float bay=frac((floor(t)+side)*.25)*4;
            float upper=step(.5,bay)*step(bay,2.5);
            float middle=1-upper;
            float lower=step(1.5,bay);
            float band=smoothstep(.42,.53,v);
            float mask=lerp(lerp(lower,1-lower,smoothstep(.42,.48,paper)),
                            lerp(upper,middle,smoothstep(.41,.53,paper)),band);
            // Keep both layers registered so the floral print never stretches.
            float depth=lerp(.49,.76,step(1.5,bay));
            mask*=lerp(1,smoothstep(depth,depth+.13,v),upper*band*(1-smoothstep(.38,.53,paper)));
            half3 worn=SAMPLE_TEXTURE2D(_Wear,sampler_Wear,uv).rgb;
            float woodDamage=1-smoothstep(.15,.48,abs(bay-1));
            float wear=lerp(woodDamage,mask,smoothstep(.209,.25,v));
            float edge=smoothstep(.02,.19,fold)*(1-smoothstep(.81,.99,fold));
            float stain=.91+.065*sin(along*1.64+p.y*.73)+.052*sin(along*3.13-p.y*1.84);
            half3 base=clean*_Tint.rgb*stain;
            if(v<.232) base*=half3(.63,.78,.85);
            return half4(lerp(base,worn*1.03h,wear*edge)*i.light,1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}