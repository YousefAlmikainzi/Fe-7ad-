Shader "Mystery/Laptop Beacon"
{
 Properties {
  [HDR] _Color ("Glow color",Color) = (0.16,0.80,1,1)
  _Speed ("Pulse speed",Range(0,5))=2.6
  _Glow ("Halo intensity",Range(0,1))=.35
  _Size ("Size",Range(.3,1.5))=1
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass {
   Cull Off ZWrite Off ZTest LEqual
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Speed, _Glow, _Size;
   CBUFFER_END
   struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;float pulse:TEXCOORD1;};
   V vert(float3 pos:POSITION,float2 uv:TEXCOORD0){
    V o;
    float3 p=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
    float t=sin(_Time.y*_Speed);
    p.xy+=pos.xy*.42*_Size*clamp(-p.z*.15,1,1.55);
    p.y+=t*.016;
    o.position=mul(UNITY_MATRIX_P,float4(p,1));
    o.uv=uv*2-1; o.pulse=t*.5+.5; return o;
   }
   half4 frag(V i):SV_Target {
    float d=abs(i.uv.x)+abs(i.uv.y);
    float aa=max(fwidth(d)*.7,.006);
    float ring=1-smoothstep(.038,.038+aa,abs(d-.44));
    float dotShape=1-smoothstep(.10,.10+aa,d);
    float halo=exp(-6*abs(d-.44))*_Glow*(.55+.45*i.pulse);
    float a=saturate(max(ring,dotShape)*(.78+.22*i.pulse)+halo);
    return half4(lerp(_Color.rgb,1.0,dotShape*.8)*(1+.45*i.pulse),a*_Color.a);
   }
   ENDHLSL
  }
 }
}
