Shader "Hidden/NavalThermal"
{
    Properties { _MainTex("Base",2D)="white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed3 src=tex2D(_MainTex,i.uv).rgb;
                float luminance=dot(src,float3(.25,.60,.15));
                float bright=saturate(pow(luminance,0.73)*1.18);
                float edge1=dot(tex2D(_MainTex,i.uv+float2(.0015,0)).rgb,float3(.25,.60,.15));
                float edge2=dot(tex2D(_MainTex,i.uv-float2(.0015,0)).rgb,float3(.25,.60,.15));
                bright+=abs(edge1-edge2)*.9;
                float scan=sin(i.uv.y*1150 + _Time.y*2.7)*.012;
                float noise=frac(sin(dot(i.uv*float2(867.2,127.1),float2(12.9898,78.233)))*43758.5453)*.026;
                float2 uv=i.uv*2-1;
                float vignette=1-saturate(dot(uv,uv)*.34);
                bright=saturate((bright+scan+noise)*vignette);
                return fixed4(bright,bright,bright,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
