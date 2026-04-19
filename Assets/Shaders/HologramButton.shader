Shader "Custom/VR/HologramButton"
{
    Properties
    {
        [HDR] _BaseColor ("Base Color", Color) = (0.1, 0.6, 1.0, 0.4)
        [HDR] _GlowColor ("Hover Glow Color", Color) = (0.0, 1.0, 1.0, 1.0)
        _FresnelPower ("Edge Glow Power", Range(0.1, 10.0)) = 3.0
        _ScanSpeed ("Scanline Speed", Float) = 3.0
        _ScanDensity ("Scanline Density", Float) = 60.0
        
        // This will be controlled by our C# script when you gaze at it
        _HoverGlow ("Hover Glow Intensity", Range(0.0, 1.0)) = 0.0
        _PulseSpeed ("Selection Pulse Speed", Float) = 6.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GlowColor;
                float _FresnelPower;
                float _ScanSpeed;
                float _ScanDensity;
                float _HoverGlow;
                float _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. Edge Glow (Fresnel Effect) - makes it look hollow and sci-fi
                float3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                float fresnel = pow(1.0 - saturate(dot(normalize(input.normalWS), viewDir)), _FresnelPower);

                // 2. Scanlines (Moving up the Y axis in world space)
                float scanline = sin((input.positionWS.y * _ScanDensity) - (_Time.y * _ScanSpeed));
                scanline = smoothstep(0.9, 1.0, scanline); // Keep the lines very sharp and thin
                
                // 3. Hover Energy Pulse (Oscillates rapidly when hovered)
                float hoverPulse = (sin(_Time.y * _PulseSpeed) * 0.5 + 0.5) * _HoverGlow;

                // 4. Combine Effects
                half4 base = _BaseColor;
                half4 edgeHighlight = _BaseColor * fresnel * 1.5;
                half4 scanEffect = _BaseColor * scanline * 0.8;
                
                // Blast the glow color when hovered
                half4 hoverEffect = _GlowColor * (_HoverGlow * 1.2 + hoverPulse);

                half4 finalColor = base + edgeHighlight + scanEffect + hoverEffect;
                
                // Adjust opacity so edges and active scanlines are more solid than the center
                finalColor.a = saturate(base.a + fresnel + scanline * 0.3 + _HoverGlow);

                return finalColor;
            }
            ENDHLSL
        }
    }
}
