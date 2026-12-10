// Only used by the editor evidence recorder to combine genuine camera and UI Toolkit renders.
Shader "Hidden/SpriteFlight/ScoreCapture"
{
    Properties { _MainTex ("UI Toolkit panel", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex,i.uv); }
            ENDCG
        }
    }
}
