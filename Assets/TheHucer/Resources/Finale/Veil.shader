Shader "TheHucer/Veil"
{
 Properties {
  _BaseMap("Surface",2D)="white" {}
  _BaseColor("Tint",Color)=(1,1,1,1)
  _White("Glow",Range(0,1))=0
  _Opacity("Visibility",Range(0,1))=1
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct In {float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0;};
   struct Out {float4 p:SV_POSITION; float3 n:TEXCOORD1; float2 uv:TEXCOORD0;};
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor; float _White; float _Opacity;
   CBUFFER_END
   Out vert(In i){Out o; o.p=TransformObjectToHClip(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;return o;}
   half4 frag(Out i):SV_Target {
    float noise=frac(52.982*frac(dot(floor(i.p.xy),float2(.06711056,.00583715))));
    clip(_Opacity-noise-.00001);
    half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half3 n=normalize(i.n);
    half shade=.48+.50*saturate(dot(n,half3(.72,.63,-.28)));
    return half4(lerp(base*shade,half3(1.8,1.95,2.2),_White),1);
   }
   ENDHLSL
  }
 }
}
