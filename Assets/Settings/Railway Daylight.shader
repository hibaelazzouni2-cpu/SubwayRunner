Shader "Subway Runner/Railway Daylight"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.24, 0.54, 0.91, 1)
        _Horizon ("Horizon", Color) = (0.70, 0.86, 0.94, 1)
        _Ground ("Below Horizon", Color) = (0.54, 0.69, 0.77, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Horizon;
                half4 _Ground;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half elevation = normalize(input.direction).y;
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0, 0.72, elevation));
                half3 color = lerp(sky, _Ground.rgb, smoothstep(0, 0.36, -elevation));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
