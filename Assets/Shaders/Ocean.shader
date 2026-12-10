Shader "Naval/Ocean"
{
    Properties
    {
        _DeepColor ("Deep Atlantic", Color) = (.023,.155,.23,1)
        _SurfaceColor ("Foamy Wave Color", Color) = (.12,.32,.39,1)
        _NormalTex ("Ocean Detail Normal", 2D) = "bump" {}
        _FoamTex ("Foam texture", 2D) = "white" {}
        _WaveScale ("Wave Scale", Range(.1,5)) = 1.0
        _Glossiness ("Water Smoothness", Range(0,1)) = .84
        _Metallic ("Metallic", Range(0,1)) = .02
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        LOD 400
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #include "UnityCG.cginc"

        sampler2D _NormalTex;
        sampler2D _FoamTex;
        fixed4 _DeepColor;
        fixed4 _SurfaceColor;
        half _WaveScale;
        half _Glossiness;
        half _Metallic;
        struct Input {float3 worldPos; float3 viewDir;};
        void vert(inout appdata_full v)
        {
            float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y;
            float h = sin(world.x * .024 + t * 1.25) * .66 +
                      sin(world.z * .019 + t * .91 + world.x * .005) * .56 +
                      sin((world.x+world.z)*.067 + t*2.10)*.14;
            v.vertex.y += h * _WaveScale;
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float t=_Time.y;
            float2 uv=IN.worldPos.xz * .006;
            half3 n1=UnpackNormal(tex2D(_NormalTex,uv+float2(t*.013,t*.007)));
            half3 n2=UnpackNormal(tex2D(_NormalTex,uv*1.61+float2(-t*.011,t*.008)));
            half3 finalNormal=normalize(half3(n1.xy*.45+n2.xy*.42,1));
            float wave=sin(IN.worldPos.x*.024+t*1.25)+sin(IN.worldPos.z*.019+t*.91+IN.worldPos.x*.005);
            float foamMask=saturate((wave-.85)*.47);
            float foamDetail=tex2D(_FoamTex,uv*1.25+float2(t*.007,-t*.012)).r;
            half foam=saturate(foamMask*foamDetail*.75);
            float horizon=saturate(1-dot(normalize(IN.viewDir),float3(0,0,1)));
            o.Albedo=lerp(_DeepColor.rgb,_SurfaceColor.rgb,saturate(.15+wave*.11+foam*.44));
            o.Normal=finalNormal;
            o.Metallic=_Metallic;
            o.Smoothness=saturate(_Glossiness-foam*.24);
            o.Occlusion=1;
            o.Emission=foam*_SurfaceColor.rgb*.16;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
