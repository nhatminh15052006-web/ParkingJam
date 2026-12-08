Shader "Clear The Lot/Vehicle Paint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle] _JadeBody ("Jade body", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex PaintVertex
            #pragma fragment PaintFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 paint : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _JadeBody;
            CBUFFER_END

            Varyings PaintVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.paint = input.color * unity_SpriteColor;
                return output;
            }

            half4 PaintFragment(Varyings input) : SV_Target
            {
                half4 original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 rgb = original.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = LinearToSRGB(rgb);
                #endif
                // Select only the original purple or jade lacquer. The glass, decals,
                // wheels, and lights retain their own pigments and highlights.
                half chroma = _JadeBody > 0.5
                    ? min(rgb.g - rgb.r, rgb.b - rgb.r)
                    : min(rgb.b - rgb.g, rgb.r - rgb.g);
                half mask = smoothstep(0.025h, 0.15h, chroma);
                half brightness = max(rgb.r, max(rgb.g, rgb.b));
                half shade = brightness / lerp(0.76h, 0.65h, _JadeBody);
                half3 target = input.paint.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    target = LinearToSRGB(target);
                #endif
                half3 recolored = saturate(target * min(1.0h, shade));
                recolored = lerp(recolored, half3(1,1,1), saturate((shade - 1.0h) * 0.7h));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    recolored = SRGBToLinear(recolored);
                #endif
                return half4(lerp(original.rgb, recolored, mask), original.a * input.paint.a);
            }
            ENDHLSL
        }
    }
}
