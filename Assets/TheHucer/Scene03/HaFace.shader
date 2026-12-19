Shader "TheHucer/HaFace"
{
 Properties { _BaseMap("Face",2D)="white"{} _Reveal("Reveal", Range(0,1))=0 }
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
   CBUFFER_START(UnityPerMaterial)
   float _Reveal;
   CBUFFER_END
   struct V {float3 p:POSITION; float2 uv:TEXCOORD0;};
   struct O {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
   O vert(V v) { O o;o.p=TransformObjectToHClip(v.p);o.uv=v.uv;return o; }
   float fill(float d) {return 1-smoothstep(-.005,.005,d);}
   half4 frag(O i):SV_Target
   {
    float2 p=i.uv;float x=p.x-.5, y=p.y, a=abs(x);
    float3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).rgb;
    float grain=frac(sin(dot(floor(p*190),float2(37.15,21.38)))*1331.9);
    float3 ivory=float3(.28,.31,.29);
    float3 col=lerp(ivory,base,.46)*(.88-.60*smoothstep(.12,.42,a))*(.92+.12*grain);
    col*=.53+.47*smoothstep(0,.25,1-y);
    col*=1-.49*exp(-180*pow(abs(a-.075),2)-240*pow(abs(y-.415),2));
    col*=1-.65*exp(-2000*pow(abs(a-.043),2)-4200*pow(abs(y-.396),2));
    float2 eye=float2((a-.191)/.122,(y-.535-.071*a+.009*sign(x))/.079);
    float d=length(eye);
    col*=1-.98*(1-smoothstep(.96,2.1,d));
    col=lerp(col,float3(.007,.004,.009),fill(d-1.13));
    col=lerp(col,float3(.71,.75,.65)*(1-.86*d*d),fill(d-.89));
    float iris=length(eye-float2(.03,.70));
    col=lerp(col,float3(.13,.145,.12),fill(iris-.35)*fill(d-.89));
    col=lerp(col,float3(.005,.003,.008),fill(iris-.18)*fill(d-.89));
    float run=(.466-y)/(.173+.042*sign(x));
    float drip=abs(a-.212-.012*sin(run*5+sign(x)))-.013*(1-.72*run);
    float fine=abs(a-.259+.006*sin(run*11))-.006;
    col=lerp(col,float3(.31,.005,.013),max(fill(drip)*step(0,run)*step(run,1),fill(fine)*step(0,run)*step(run,.58)));
    float u=x/.411, arch=.228+.18*u*u, h=.139*pow(saturate(1-u*u),.67);
    float mouth=abs(y-arch)-h;
    col*=1-.76*(1-smoothstep(0,.075,mouth))*(1-smoothstep(.39,.47,a));
    col=lerp(col,float3(.43,.003,.008)*(.59+.41*grain),fill(mouth-.019-.008*grain)*fill(a-.42));
    col=lerp(col,float3(.008,.001,.005),fill(mouth)*fill(a-.412));
    float row=step(arch,y);
    float k=(u+1)*7.3+row*.43, tooth=1-abs(frac(k)*2-1);
    float jag=.31+.41*frac(sin(floor(k)*73.2+row)*176.7);
    col=lerp(col,float3(.78,.72,.59)*(.37+.63*tooth)*(.41+.59*smoothstep(.0,.045,-mouth)),fill(-mouth-h*tooth*jag)*fill(mouth+.003)*step(a,.39));
    return half4(lerp(base*.20,col,_Reveal),1);
   }
   ENDHLSL
  }
 }
}
