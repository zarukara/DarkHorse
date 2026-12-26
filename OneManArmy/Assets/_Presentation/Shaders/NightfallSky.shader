Shader "One Man Army/Nightfall Sky"
{
    Properties
    {
        [NoScaleOffset] _Weather ("Cloud noise", 2D) = "gray" {}
        _Zenith ("Upper sky", Color) = (.095,.09,.116,1)
        _Horizon ("Horizon", Color) = (.54,.45,.44,1)
        _Moon ("Moon direction", Vector) = (.40,.32,1,0)
        _Radius ("Moon angular radius", Range(.004,.07)) = .026
        [HDR] _Light ("Moonlight", Color) = (1,.84,.67,1)
        _Coverage ("Cloud cover", Range(0,1)) = .52
        _Wind ("Drift speed", Range(0,.01)) = .00135
        _Lightning ("Lightning intensity", Range(0,2)) = 1
        _Interval ("Average interval (seconds)", Range(6,30)) = 10
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Weather);
            SAMPLER(sampler_Weather);
            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _Horizon, _Moon, _Light;
                float _Radius, _Wind, _Coverage, _Lightning, _Interval;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.ray = positionOS;
                return o;
            }

            half4 Weather(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv);
            }

            // Piecewise linear noise keeps the sharp bends fixed through a flash.
            float Jitter(float t)
            {
                float2 k = frac((floor(t) + float2(0, 1)) * .1031);
                k *= k + 33.33;
                float2 ends = frac(2 * k * k);
                return lerp(ends.x, ends.y, frac(t)) - .5;
            }

            float Channel(float t, float seed)
            {
                return .050 * Jitter(t * 6 + seed) + .032 * Jitter(t * 16 + seed + 14)
                     + .014 * Jitter(t * 41 + seed) + .006 * Jitter(t * 97 + seed + 28)
                     + .0024 * Jitter(t * 215 + seed);
            }

            float Filament(float offset, float width, float pixel)
            {
                float scale = max(width, pixel);
                float r = offset / scale;
                return (width / scale) * exp2(-r * r) + .046 * exp2(-abs(offset) * 208);
            }

            float3 Lightning(float3 ray, float depth, float edge, float turbulence)
            {
                float period = max(6, _Interval);
                float eventTime = _Time.y / period;
                float index = floor(eventTime);
                float age = (frac(eventTime) - .31 - .32 * Jitter(index + 11)) * period;
                float2 p = ray.xy / max(.1, ray.z);
                float pixel = max(.0001, fwidth(p.x));
                UNITY_BRANCH
                if (_Lightning <= 0 || age < 0 || age > .95 || ray.z < .55)
                    return 0;

                // A glow inside the cloud precedes the stroke and lingers after it.
                float pulse = smoothstep(0, .14, age) * exp2(-6.5 * max(0, age - .18));
                float stroke = smoothstep(.105, .15, age) * exp2(-14 * max(0, age - .21));
                float seed = 7 + 61 * frac(index * .618034);
                float side = frac(.381966 * index + .32) > .67 ? 1 : 0;
                float2 origin = float2(.084 + .222 * side + .072 * Jitter(seed), .356 + .058 * Jitter(seed + 3));
                float slope = -.106 + .105 * Jitter(seed + 9) + side * .17;
                float2 delta = p - origin;
                float t = -delta.y / .36;
                float glow = exp2(-length(delta * float2(1, .74)) * 14);
                float light = glow * pulse * (.084 + .42 * (1 - depth) + .36 * edge) * (.44 + turbulence);
                UNITY_BRANCH
                if (stroke > .004 && t > 0 && t < 1 && abs(delta.x) < .24)
                {
                    float trunk = t * slope + Channel(t, seed);
                    float x = delta.x - trunk;
                    float arc = Filament(x, .00091, pixel);
                    arc += .128 * exp2(-abs(x) * 56);
                    // Each fork starts exactly on the trunk and fades to a fine tip.
                    [unroll]
                    for (int j = 0; j < 5; j++)
                    {
                        float key = seed + j * 13;
                        float start = .14 + j * .132 + .095 * Jitter(key);
                        float u = (t - start) / (.27 + .24 * Jitter(key + 7));
                        if (u > 0 && u < 1)
                        {
                            float root = start * slope + Channel(start, seed);
                            float direction = j % 2 == 0 ? 1 : -1;
                            float spread = direction * (.088 + .071 * Jitter(key + 5));
                            float fork = root + u * spread + .46 * (Channel(.4 * u, key) - Channel(0, key));
                            // Keep branches on their side when the main stroke doubles back.
                            fork = trunk + direction * max((fork - trunk) * direction, u * .04);
                            arc += .65 * (1 - u * u) * Filament(delta.x - fork, .00059, pixel);
                        }
                    }
                    float veil = smoothstep(0, .17, t) * (1 - smoothstep(.72, 1, t));
                    light += stroke * arc * veil * (1.65 - .8 * depth);
                }
                return light * _Lightning * float3(.56, .69, 1);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float3 moon = normalize(_Moon.xyz);
                float radius = length(ray - moon);
                float disk = radius / _Radius;
                float halo = exp(-radius * 5.85);
                float core = exp(-radius * 21);
                float2 drift = float2(1, -.074) * (_Time.y * _Wind);
                float2 uv = ray.xy * float2(.85, 1.14) + ray.z * float2(.184, .802);
                half4 veil = Weather(uv * .65 + drift * .55);
                half4 bank = Weather(uv + drift + .09 * (veil.gb - .5));
                half4 billow = Weather(uv * 2.43 + drift * 1.78 + bank.gb * .077);
                half4 wisps = Weather(uv * 5.2 + drift * 3.65 + billow.rr * .068);
                float density = .5 * bank.r + .25 * billow.g + .13 * wisps.r + .12 * veil.g;
                density += .048 * (billow.a - .5) + _Coverage - .5;
                // Keep a moving break in the storm over the moon.
                density -= .125 * exp(-disk * disk * .32);
                float2 lunar = (ray.xy - moon.xy) / _Radius;
                float breakUp = .087 * (wisps.r - .5) + .21 * (billow.r - .5);
                float notch = smoothstep(.25, .75, -lunar.y - lunar.x * .37 + 3 * breakUp);
                density = lerp(density, .40 + breakUp * .53 + notch * .135, 1 - smoothstep(.55, 1.65, disk));
                density += .07 * smoothstep(.5, 1.35, disk) * exp(-disk * .23);
                float cover = smoothstep(.467, .53, density);
                float depth = smoothstep(.46, .74, density);
                float edge = exp(-abs(density - .487) * 50);
                float horizon = 1 - smoothstep(-.19, .29, ray.y);
                half3 sky = lerp(_Zenith.rgb, _Horizon.rgb, horizon * horizon);
                half3 moonlight = _Light.rgb;
                sky += moonlight * (.115 * halo + .51 * core);
                float regolith = Weather(lunar * .18).g * .56 + Weather(lunar * .45).b * .25 + .16;
                float mask = 1 - smoothstep(.985, 1.016, disk);
                sky = lerp(sky, moonlight * (.48 + regolith * regolith * 1.27), mask);
                half3 clouds = lerp(_Zenith.rgb * .55, _Horizon.rgb * .59, horizon * horizon);
                clouds *= .74 + .65 * veil.r + .62 * (1 - depth);
                clouds += half3(.041,.032,.05) * halo * (1.3 - depth);
                clouds += moonlight * (halo * .075 + core * .55) * (1 - depth) * (.43 + 2.84 * edge);
                half3 col = lerp(sky, clouds, cover);
                col *= lerp(half3(1,.865,.81),half3(1,1,1),smoothstep(.05,.29,radius));
                col += moonlight * (core * .075 + .027 * halo) * (.77 + .23 * bank.r);
                col += half3(.012,.009,.014) * (veil.r * .66 + bank.b * .4) * (.45 + horizon);
                col += Lightning(ray, depth, edge, .56 * billow.r + .44 * wisps.g);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
