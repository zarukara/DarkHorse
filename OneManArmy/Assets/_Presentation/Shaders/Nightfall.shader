Shader "One Man Army/Nightfall"
{
    Properties
    {
        [NoScaleOffset] _Weather ("Stone and mist noise", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Shade ("Twilight", Color) = (.35,.34,.40,1)
        _Haze ("Valley mist", Color) = (.505,.424,.424,1)
        _Air ("High mist", Color) = (.337,.305,.34,1)
        _Density ("Haze density", Range(0,2)) = 1
        _MistSpeed ("Mist drift", Range(0,.15)) = .035
        _Scale ("Grain frequency", Float) = .3
        _Wind ("Wind strength", Range(0,2)) = 1
        [Toggle(_LEDGE)] _Near ("Foreground shadows", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Weather);
            SAMPLER(sampler_Weather);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _Shade, _Haze, _Air;
                float _MistSpeed, _Density, _Wind, _Scale;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 motion : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS);
                // The motion channel grows from zero at the root of a stem or the top of a banner.
                float phase = dot(p, float3(2.16, 1.36, .75)) + _Time.y * 1.5;
                float wind = v.motion.x * _Wind;
                p.x += wind * (.7 * sin(phase) + .3 * sin(2.53 * phase + p.x));
                p.z += wind * .53 * cos(phase + p.y);
                o.positionCS = TransformWorldToHClip(p);
                o.positionWS = p;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }

            half4 Weather(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Weather,sampler_Weather,uv);
            }

        ENDHLSL
        Pass
        {
            Name "Twilight"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LEDGE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 ray = p - _WorldSpaceCameraPos;
                float d = length(ray);
                float3 dir = ray / d;
                half3 n = normalize(i.normalWS);
                half3 base = i.color.rgb * i.color.rgb * _Tint.rgb;
                float2 uv = float2(p.x + p.z * .43, p.y - p.z * .68 - p.x * .17) * _Scale;
                half4 rock = Weather(uv);
                half3 lit;
                #if defined(_LEDGE)
                    Light key = GetMainLight(TransformWorldToShadowCoord(p));
                    half ndl = saturate(dot(n,key.direction));
                    half4 vein = Weather(uv * float2(2.45,7) + rock.rg * .11);
                    half grain = rock.r * .8 + vein.b * .64 + abs(vein.a - .5) * .54;
                    half split = (1 - smoothstep(.02, .13, abs(vein.g - .41))) * saturate(rock.b * 2 - .3);
                    half rim = pow(saturate(1 + dot(n,dir)), 4) * saturate(.48 + n.x);
                    lit = base * (_Shade.rgb * (.56 + .48 * n.y) + ndl * key.color * key.shadowAttenuation * .37);
                    lit += base * half3(.26,.32,.49) * rim;
                    lit *= (.27 + grain) * (1.0 - .38 * split);
                    lit += base * half3(.15,.128,.097) * saturate(.74 + n.y) * vein.r;
                #else
                    half light = saturate(dot(n, half3(.59,.72,-.36)));
                    half crest = pow(saturate(.65 * n.x + .68 * n.y), 4);
                    lit = base * (_Shade.rgb + half3(.28,.26,.31) * light + half3(.46,.36,.33) * crest);
                    lit *= .58 + rock.r * .83;
                    lit += i.color.a * half3(2.7,.76,.18);
                    // Two drifting banks of fog sampled at different heights and depths.
                    float2 field = float2(p.x + .31 * p.z, p.y * 1.54) / (20 + d * .66);
                    float2 offset = float2(_Time.y * _MistSpeed, 0) * .13;
                    half4 mist = Weather(field * .68 + offset);
                    half4 cloud = Weather(field * 1.65 + offset * 1.86 + .085 * mist.gr);
                    float billow = (mist.r - .5) * .43 + (cloud.g - .5) * .15;
                    float air = .84 * (1 - exp(-.009 * d)) * _Density;
                    half3 fog = _Air.rgb * (.84 + .24 * mist.b);
                    float valley = 1 - smoothstep(-.24,.19, dir.y + billow + .05);
                    float level = saturate((d - 9) * .014 + .32) * valley;
                    half3 low = _Haze.rgb * (.56 + .61 * mist.g + .23 * cloud.r);
                    float drift = 1 - smoothstep(-.21,-.064,dir.y + billow * .53);
                    lit = lerp(lit,fog,saturate(air * (.64 + billow)));
                    float bankDepth = lerp(.24, 1, smoothstep(18, 33, d));
                    lit = lerp(lit,low,saturate(_Density * bankDepth * (level * .53 + drift * .19)));
                    // Soften distant silhouettes where the ravine drops into the lowest fog bank.
                    float fringe = 1 - smoothstep(-.215, .035, dir.y + billow * .36);
                    float valleyDepth = saturate((d - 13) / 46);
                    lit = lerp(lit, low * .81, fringe * valleyDepth * .86);
                    lit *= lerp(.5,1,smoothstep(-.19,.13,dir.x));
                #endif
                return half4(lit,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment Shadow
            float3 _LightDirection;

            float4 ShadowVertex(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection)));
            }

            half4 Shadow() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half Depth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Normals(Varyings i) : SV_Target
            {
                half3 normalWS = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(normalWS) * .5 + .5;
                    return half4(PackFloat2To888(saturate(oct)), 0);
                #else
                    return half4(normalWS, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
