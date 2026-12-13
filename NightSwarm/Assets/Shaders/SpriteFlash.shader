// Night Swarm - shader sprite untuk karakter & musuh (URP 2D).
// - Unlit: karakter tetap terbaca walau arena gelap (pilar desain "ramai tapi terbaca").
// - _Flash: kilat putih saat terkena damage (diatur per-objek lewat MaterialPropertyBlock).
// - _Brightness: sedikit menggelapkan musuh biasa agar pemain lebih menonjol.
// - Rim/outline tipis berwarna di tepi alpha, membantu siluet di atas tanah gelap.
Shader "NightSwarm/SpriteFlash"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _Brightness ("Brightness", Range(0,2)) = 1
        _RimColor ("Rim Color", Color) = (0,0,0,0)
        _RimSize ("Rim Size (texel)", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                half4 _FlashColor;
                half _Flash;
                half _Brightness;
                half4 _RimColor;
                float _RimSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                // Rim: piksel transparan yang bertetangga dengan piksel solid diberi warna rim.
                if (c.a < 0.5 && _RimColor.a > 0)
                {
                    float2 t = _MainTex_TexelSize.xy * _RimSize;
                    half n = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(t.x, 0)).a
                           + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - float2(t.x, 0)).a
                           + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(0, t.y)).a
                           + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - float2(0, t.y)).a;
                    if (n > 0.5)
                        return half4(lerp(_RimColor.rgb, _FlashColor.rgb, _Flash), _RimColor.a * i.color.a);
                }

                c *= i.color;
                c.rgb *= _Brightness;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c;
            }
            ENDHLSL
        }
    }
}
