Shader "Sunfall/Scales" {
Properties { _Tint("Tint", Color)=(1,1,1,1) _Wave("Wave",Float)=0 _Flash("Flash",Float)=0 }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct In { float4 p:POSITION; float4 c:COLOR; float2 w:TEXCOORD0; };
 struct Out { float4 p:SV_POSITION; float4 c:COLOR; };
 float4 _Tint; float _Wave,_Flash;
 Out vert(In i) {
    Out o;
    i.p.y += i.w.x * _Wave * sin(_Time.y*4.5-i.w.y);
    o.p=UnityObjectToClipPos(i.p);
    o.c=i.c;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.c.rgb=GammaToLinearSpace(o.c.rgb);
    #endif
    o.c*=_Tint;
    o.c.rgb=lerp(o.c.rgb,float3(1,1,1),_Flash);
    return o;
 }
 float4 frag(Out i):SV_Target {return i.c;}
 ENDCG
 }
}
}
