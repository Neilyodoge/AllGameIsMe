Shader "AllGame/SinkingStar/Overworld"{
 Properties{
 _MainTex("原版漫反射和粗糙度 A",2D)="white"{} _Layer("漫反射和粗糙度 B",2D)="white"{}
 _NormalA("原版法线 A",2D)="gray"{} _NormalB("原版法线 B",2D)="gray"{}
 _Mask("混层",2D)="gray"{} _Coverage("剪影",2D)="white"{} _ColMask("染色遮罩",2D)="white"{}
 _TintA("区域染色 A",2D)="white"{} _TintB("区域染色 B",2D)="white"{} _Grid("地砖轮廓",2D)="white"{}
 _Paint("实例顶点绘制",2D)="black"{} _Irr("烘焙照明",2D)="black"{}
 _EntityA("实例色 A",Vector)=(1,1,1,1) _EntityB("实例色 B",Vector)=(1,1,1,1)
 _PaintBase("绘制起点",Float)=-1 _IrrRect("光照图矩形",Vector)=(0,0,0,0)
 _Params("混合参数",Vector)=(1,0,0,1) _World("染色坐标",Vector)=(0,0,0,0)
 _Map("世界贴图坐标",Vector)=(0,0,1,1) _Mode("混层/人/植被/地表",Vector)=(0,0,0,0)
 _Opt("裁切/染色图/副染色/色罩",Vector)=(0,0,0,0) _GridInfo("地砖参数",Vector)=(3,0,1,0)
 _MatA("材质色 A",Vector)=(1,1,1,1) _MatB("材质色 B",Vector)=(1,1,1,1)
 _Surf("金属/粗糙下限/上限/特效",Vector)=(0,.25,.95,0)
 _Src("Src",Float)=1 _Dst("Dst",Float)=0 _Write("ZWrite",Float)=1
 }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(surface_trilinear_repeat_sampler);TEXTURE2D(_Layer);TEXTURE2D(_NormalA);TEXTURE2D(_NormalB);
 TEXTURE2D(_Mask);TEXTURE2D(_Coverage);TEXTURE2D(_ColMask);TEXTURE2D(_TintA);TEXTURE2D(_TintB);TEXTURE2D(_Grid);
 TEXTURE2D(_Paint);TEXTURE2D(_Irr);SAMPLER(sampler_Irr);
 #define S(T,U) SAMPLE_TEXTURE2D(T,surface_trilinear_repeat_sampler,U)
 CBUFFER_START(UnityPerMaterial)
 float4 _EntityA,_EntityB,_IrrRect,_Params,_World,_Map,_Mode,_Opt,_GridInfo,_MatA,_MatB,_Surf;
 float _PaintBase,_Src,_Dst,_Write;
 CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;float4 col:COLOR;uint id:SV_VertexID;};
 struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 t:TEXCOORD2;float2 uv:TEXCOORD3;float2 lm:TEXCOORD4;float4 color:TEXCOORD5;float fog:TEXCOORD6;};
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.t=TransformObjectToWorldDir(a.t.xyz);o.uv=a.uv;o.lm=a.uv2;o.color=a.col;
 if(_PaintBase>=0){uint k=(uint)_PaintBase+a.id;o.color=LOAD_TEXTURE2D(_Paint,int2(k%2048u,k/2048u));}o.fog=ComputeFogFactor(o.pos.z);return o;}
 float ch(float4 v,float i){return i<.5?v.r:i<1.5?v.g:i<2.5?v.b:v.a;}
 void silhouette(float2 uv){if(_Opt.x>.5)clip(ch(S(_Coverage,uv),_Params.z)-.42);}
 ENDHLSL
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "DisableBatching"="True"}
 Pass{Name "Surface" Tags{"LightMode"="UniversalForward"} Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fog
 half4 frag(V i):SV_Target{
 silhouette(i.uv);float2 world=i.w.xz+float2(80,69);float s,c;sincos(_World.w*1.57079633,s,c);float2 r=float2(c*world.x+s*world.y,c*world.y-s*world.x);
 float2 tile=float2(r.x+.5,r.y-.5)*.25;float2 mapUV=float2(r.x-_World.x,r.y-_World.y)/max(.01,_World.z)+float2(0,1);
 float2 aUV=lerp(i.uv,tile,_Map.x)*_Map.z;float2 bUV=lerp(i.uv,tile,_Map.y)*_Map.w;
 float4 a=S(_MainTex,aUV),b=S(_Layer,bUV);float4 mk=S(_Mask,_Mode.w>.5?tile*_GridInfo.z:i.uv);
 float blend=_Mode.x*saturate(i.color.r+max(.001,_Params.x)*(i.color.r+ch(mk,_Params.y)-1));
 float3 ta=_Opt.y>.5?S(_TintA,_Map.x>.5?mapUV:i.uv).rgb:float3(1,1,1);float3 tb=_Opt.z>.5?S(_TintB,_Map.y>.5?mapUV:i.uv).rgb:ta;
 float3 ea=max(0,_EntityA.rgb),eb=max(0,_EntityB.rgb);float4 cm=S(_ColMask,i.uv);
 float3 entity=lerp(ea*_MatA.rgb,eb*_MatB.rgb,_Opt.w*cm.r);if(_Mode.y>.5)entity=lerp(float3(1,1,1),lerp(ea,eb,cm.g),saturate(cm.r+cm.g));
 float3 albedo=lerp(a.rgb*ta,b.rgb*tb,blend)*entity;float rough=lerp(_Surf.y,_Surf.z,lerp(a.a,b.a,blend));
 if(_GridInfo.y>0 && _Mode.w>.5){float grid=ch(S(_Grid,tile*_GridInfo.z),_GridInfo.x);albedo*=1-_GridInfo.y*(1-grid)*(1-i.color.g)*.42;}
 float3 n=normalize(i.n),t=normalize(i.t-n*dot(i.t,n)+1e-6);float2 xy=(lerp(S(_NormalA,aUV).rg,S(_NormalB,bUV).rg,blend)*2-1)*_Params.w;
 n=normalize(n*sqrt(saturate(1-dot(xy,xy)))+t*xy.x+cross(n,t)*xy.y);
 float3 v=GetWorldSpaceNormalizeViewDir(i.w);Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));float nl=saturate(dot(n,sun.direction));
 float3 sky=lerp(float3(.29,.27,.31),float3(.50,.57,.74),saturate(n.y*.5+.5));float3 baked=0;
 if(_IrrRect.z>0){float2 lm=clamp(float2(i.lm.x,1-i.lm.y),.5/(1024*_IrrRect.zw),1-.5/(1024*_IrrRect.zw));baked=SAMPLE_TEXTURE2D(_Irr,sampler_Irr,_IrrRect.xy+lm*_IrrRect.zw).rgb;sky=lerp(sky,clamp(baked*.32,.025,2),.62);}
 float att=sun.shadowAttenuation;float3 h=SafeNormalize(sun.direction+v);float spec=pow(saturate(dot(n,h)),lerp(110,8,rough))*lerp(.65,.055,rough);
 float3 lit=albedo*(sky+sun.color*nl*att)+sun.color*spec*att*lerp(.13,albedo,saturate(_Surf.x)) + albedo*_Surf.x*.10;
 if(_Surf.w>.5){float f=saturate(1-abs(dot(n,v)));float3 e=_Surf.w>1.5?lerp(float3(.12,.42,.63),float3(.55,.95,.74),i.color.r):max(ea,float3(.012,.002,.003));float opacity=_Surf.w>1.5?ch(S(_Coverage,i.uv),0)*(.10+.45*f):(.22+.50*f);return half4(e*(1.8+2*f),opacity);}
 return half4(MixFog(lit,i.fog),1);}
 ENDHLSL}
 Pass{Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} Cull Off ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex shadow
 #pragma fragment depth
 float3 _LightDirection;
 V shadow(A a){V o=vert(a);float3 w=ApplyShadowBias(o.w,normalize(o.n),_LightDirection);o.pos=TransformWorldToHClip(w);
 #if UNITY_REVERSED_Z
 o.pos.z=min(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
 #else
 o.pos.z=max(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
 #endif
 return o;}
 half4 depth(V i):SV_Target{clip(.5-_Surf.w);silhouette(i.uv);return 0;}
 ENDHLSL}
 Pass{Name "DepthOnly" Tags{"LightMode"="DepthOnly"} Cull Off ZWrite On ColorMask R
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment depth
 half4 depth(V i):SV_Target{clip(.5-_Surf.w);silhouette(i.uv);return i.pos.z;}
 ENDHLSL}
 }
}
