Shader "Hidden/SimplePostProcess"
{
    Properties { _MainTex ("", 2D) = "white" {} }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex   vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4    _MainTex_TexelSize;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);

                // 9-tap soft bloom — 3x3 gather, only pixels above luminance threshold contribute
                float4 bloom = 0;
                for (int bx = -1; bx <= 1; bx++)
                for (int by = -1; by <= 1; by++)
                {
                    float2 off = float2(bx, by) * _MainTex_TexelSize.xy * 3.5;
                    float4 s   = tex2D(_MainTex, i.uv + off);
                    float  blum = dot(s.rgb, float3(0.299, 0.587, 0.114));
                    bloom += s * step(0.70, blum);
                }
                c.rgb += bloom.rgb * (0.18 / 9.0);

                // Contrast — pull values away from mid-grey
                c.rgb = saturate((c.rgb - 0.5) * 1.22 + 0.5);

                // Desaturate 16% toward luminance — cold look
                float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                c.rgb = lerp(c.rgb, lum.xxx, 0.16);

                // Vignette — subtle radial darkening
                float2 uv  = i.uv - 0.5;
                float  vig = saturate(1.0 - dot(uv, uv) * 2.8);
                c.rgb *= lerp(0.80, 1.0, vig);

                return c;
            }
            ENDCG
        }
    }
}
