Shader "LiveStage/LightBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1
        _EdgeFade ("Edge Fade Power", Float) = 2      // 大きいほど、縁が早く消える
        _LengthFade ("Length Fade Power", Float) = 1.5 // 大きいほど、先端が早く消える
        _NearFade ("Near Fade Distance", Float) = 3    // カメラに近いほど透明にする距離
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Beam"
            Tags { "LightMode"="UniversalForward" }

            // ★重要: 加算合成。背景の色に、ビームの光を「足す」。
            //   重なった部分ほど明るくなり、光の筋らしい見た目になる。
            Blend One One
            ZWrite Off // 透明なものは、深度を書き込まない
            Cull Off   // 円すいの外側も内側も描く

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _EdgeFade;
                float _LengthFade;
                float _NearFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1; // 面からカメラへの向き（長さは距離）
                float  along      : TEXCOORD2; // 0 = 光源側、1 = 先端
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(pos.positionWS);
                output.along = input.uv.y;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 viewDir = normalize(input.viewDirWS);

                // ★中心ほど明るく、縁は透明にする。
                //   面の向きとカメラの向きが一致するほど（真正面から見ているほど）1に近づく。
                //   abs() を使うので、円すいの内側から見ても同じように働く。
                float edge = pow(saturate(abs(dot(normal, viewDir))), _EdgeFade);

                // 光源側は明るく、先端に向かって消えていく
                float lengthFade = pow(saturate(1.0 - input.along), _LengthFade);

                // カメラに近すぎる部分は透明にする（画面いっぱいに光が広がるのを防ぐ）
                float nearFade = saturate(length(input.viewDirWS) / _NearFade);

                float brightness = edge * lengthFade * nearFade * _Intensity;
                return half4(_Color.rgb * brightness, 1);
            }
            ENDHLSL
        }
    }
}