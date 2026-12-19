Shader "TheHucer/HaMist"
{
 Properties { _Density("Density",Range(0,1))=1 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Density;
   CBUFFER_END
   struct V {float3 p:POSITION; float2 uv:TEXCOORD0;};
   struct O {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
   O vert(V v) {O o;o.p=TransformObjectToHClip(v.p);o.uv=v.uv;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
   float noise(float2 p){
    float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
   }
   half4 frag(O i):SV_Target{
    float2 p=i.uv*2-1;
    float2 q=p*3.2-float2(0,_Time.y*1.22);
    float f=.51*noise(q)+.29*noise(2.3*q+_Time.y*.6)+.14*noise(5*q)+.06*noise(q*10);
    float edge=length(p)+.72*(.5-f);
    float opacity=(1-smoothstep(.32,1.02,edge))*_Density*(1-smoothstep(.86,1,length(p)));
    return half4(float3(.009,.012,.016)*(.12+f*f),opacity);
   }
   ENDHLSL
  }
 }
}
