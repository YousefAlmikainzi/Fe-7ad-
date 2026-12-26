Shader "Riyadh/Door Indicator"
{
 Properties
 {
  [MainColor] _Color("Color",Color)=(0.2,0.96,0.88,1)
  _Opacity("Opacity",Range(0,1))=0.15
  _Fade("Fade toward top",Range(0,1))=0.87
  _EdgeOpacity("Edge opacity",Range(0,1))=0.78
  _Width("Edge width",Range(0.001,0.04))=0.008
  _Glow("Glow intensity",Range(0,5))=1.45
  _Pulse("Pulse amount",Range(0,1))=0.16
  _Speed("Pulse cycles per second",Range(0,3))=0.55
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Name "Indicator"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Color;
   float _Opacity, _Fade, _EdgeOpacity, _Width, _Glow, _Pulse, _Speed;
   CBUFFER_END
   struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   Output vert(Input v)
   {
    Output o;
    o.pos=TransformObjectToHClip(v.vertex.xyz);
    o.uv=v.uv;
    return o;
   }
   half4 frag(Output i):SV_Target
   {
    float y=saturate(i.uv.y);
    float x=min(i.uv.x,1-i.uv.x);
    float pulse=1-_Pulse*(0.5-0.5*cos(_Time.y*6.2831853*_Speed));
    float fade=1-_Fade*smoothstep(0,1,y);
    float d=min(x,min(y,1-y));
    float aa=max(0.0001,0.65*fwidth(d));
    float borderMask=1-smoothstep(_Width-aa,_Width+aa,d);
    float corner=1-smoothstep(0.08,0.11,max(x,min(y,1-y)));
    float edge=borderMask*max(corner,fade);
    float alpha=lerp(_Opacity*fade,_EdgeOpacity,edge)*pulse;
    return half4(_Color.rgb*(1+_Glow*(edge+0.22*fade)*pulse),saturate(alpha*_Color.a));
   }
   ENDHLSL
  }
 }
}