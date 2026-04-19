Shader "Hidden/URP BarrelDistortion"
{
    Properties
    {
        _Distortion ("Distortion", Float) = 0.2
        _CubicDistortion ("Cubic Distortion", Float) = 0.05
        _Scale ("Scale", Float) = 0.85
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "BarrelDistortionPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // URP FullScreen Renderer Feature injects the camera's viewport content into _BlitTexture automatically
            TEXTURE2D(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            float _Distortion;
            float _CubicDistortion;
            float _Scale;

            Varyings vert(Attributes input)
            {
                Varyings output;
                // Generate a full screen triangle automatically using the vertex ID
                float x = -1.0 + 2.0 * ((input.vertexID & 1) << 1);
                float y = -1.0 + 2.0 * ((input.vertexID & 2));
                output.positionCS = float4(x, y, 0.0, 1.0);
                
                output.uv = float2((x + 1.0) * 0.5, (y + 1.0) * 0.5);

                #if UNITY_UV_STARTS_AT_TOP
                output.uv.y = 1.0 - output.uv.y;
                #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                
                // URP FullScreen Renderer Features execute *PER CAMERA*, not functionally per-screen.
                // Because our script spawns an independent Left and Right camera, this shader physically runs twice.
                // Therefore, 'uv' is already locally constrained to each individual eye's isolated viewport!
                
                // Remap local viewport (0 to 1) to radial math space (-1 to 1)
                float2 radialUV = uv * 2.0 - 1.0;
                
                float rsq = radialUV.x * radialUV.x + radialUV.y * radialUV.y;
                float f = 1.0 + _Distortion * rsq + _CubicDistortion * (rsq * rsq);
                
                float2 distortedRadialUV = radialUV * f * _Scale;
                
                // Map back to 0 to 1 local viewport space
                float2 finalUV = (distortedRadialUV + 1.0) * 0.5;
                
                // Clip bounds to prevent bleeding/ghosting at the edges of the individual lenses
                if (finalUV.x < 0.0 || finalUV.x > 1.0 || finalUV.y < 0.0 || finalUV.y > 1.0)
                {
                    return half4(0, 0, 0, 1.0);
                }
                
                return SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, finalUV);
            }
            ENDHLSL
        }
    }
}
