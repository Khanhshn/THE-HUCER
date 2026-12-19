Shader "TheHucer/TrangAngry"
{
 Properties { _BaseMap("Face",2D)="white"{} }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   struct V {float3 p:POSITION; float2 uv:TEXCOORD0;};
   struct O {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
   O vert(V v) { O o;o.p=TransformObjectToHClip(v.p);o.uv=v.uv;return o; }
   half4 frag(O i):SV_Target
   {
    float2 p=i.uv;
    float a=abs(p.x-.5);
    float brow=exp(-65*(p.y-.59)*(p.y-.59)-16*a*a);
    p.y+=brow*(.12-.65*a);
    p.y+=exp(-83*(p.y-.205)*(p.y-.205)-29*a*a)*(.69*a-.043);
    float3 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).rgb;
    c*=1-.43*brow;
    c*=float3(.97,.77,.70)*(.96-.7*a);
    return half4(c,1);
   }
   ENDHLSL
  }
 }
}
