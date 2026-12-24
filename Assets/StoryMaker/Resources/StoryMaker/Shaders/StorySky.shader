Shader "StoryMaker/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.24, 0.48, 0.78, 1)
        _Horizon ("Horizon", Color) = (0.76, 0.86, 0.93, 1)
        _Below ("Below", Color) = (0.55, 0.58, 0.56, 1)
        _SunColor ("Sun colour", Color) = (1, 0.95, 0.87, 1)
        _CloudColor ("Cloud colour", Color) = (1, 1, 1, 1)
        _SunDir ("Towards sun", Vector) = (0, 1, 0, 0)
        _MoonDir ("Towards moon", Vector) = (0, -1, 0, 0)
        _Clouds ("Clouds", Range(0, 1)) = 0.4
        _Stars ("Stars", Range(0, 1)) = 0
        _Drift ("Cloud drift", Float) = 0
        _Flash ("Lightning", Range(0, 1)) = 0
        _Bolt ("Bolt: direction, shape", Vector) = (0, 0, 0, 0)
        _Space ("In space", Range(0, 1)) = 0
        _Planet ("Planet: Earth, Moon, Mars, gas giant, ringed", Float) = 0
        _PlanetSize ("Planet radius in radians", Float) = 0.2
        _PlanetDir ("Towards planet", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Below, _SunColor, _CloudColor;
                float4 _SunDir, _MoonDir, _PlanetDir, _Bolt;
                float _Clouds, _Stars, _Drift, _Flash, _Space, _Planet, _PlanetSize;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash2(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
            }

            float CloudNoise(float2 p)
            {
                float sum = 0.0, amp = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    sum += amp * ValueNoise(p);
                    p = p * 2.03 + 17.3;
                    amp *= 0.5;
                }
                return sum;
            }

            // How far a bolt has wandered sideways at a height from 0 (the horizon) to 1 (the clouds).
            float Wander(float y, float seed)
            {
                return (ValueNoise(float2(y * 4.0, seed)) - 0.5) * 0.2 + (ValueNoise(float2(y * 13.0, seed + 5.0)) - 0.5) * 0.08 + (ValueNoise(float2(y * 41.0, seed + 9.0)) - 0.5) * 0.025;
            }

            // Lightning: a jagged line from the clouds to the horizon with two forks, and a glow around it.
            float Lightning(float3 d, float pixel)
            {
                float turn = atan2(d.x, d.z) - _Bolt.x, y = d.y / 0.42;
                turn -= 6.2831853 * floor(turn / 6.2831853 + 0.5);
                float path = Wander(y, _Bolt.y), wide = 0.0016 + 0.0016 * saturate(y), off = abs(turn - path);
                float sum = saturate((wide - off) / pixel + 0.5) + 0.22 * exp(-off * 45.0);
                for (int k = 0; k < 2; k++)
                {
                    float from = 0.8 - 0.3 * k, fall = from - y, side = k == 0 ? 1.0 : -1.0;
                    float fork = abs(turn - path - side * fall * 0.42 - (Wander(y, _Bolt.y + 20.0 + k) - Wander(from, _Bolt.y + 20.0 + k)) * 0.6);
                    sum += step(0.0, fall) * smoothstep(0.42, 0.1, fall) * (saturate((wide * 0.55 - fork) / pixel + 0.5) * 0.8 + 0.08 * exp(-fork * 60.0));
                }
                return sum * smoothstep(-0.3, 0.02, y) * smoothstep(1.0, 0.8, y);
            }

            float Hash3(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float4 a = float4(Hash3(i), Hash3(i + float3(1, 0, 0)), Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)));
                float4 b = float4(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)));
                float4 c = lerp(a, b, f.z);
                return lerp(lerp(c.x, c.y, f.x), lerp(c.z, c.w, f.x), f.y);
            }

            float Fbm3(float3 p, int octaves)
            {
                float sum = 0.0, amp = 0.5, all = 0.0;
                for (int i = 0; i < octaves; i++)
                {
                    sum += amp * ValueNoise3(p);
                    all += amp;
                    p = p * 2.07 + 11.7;
                    amp *= 0.5;
                }
                return sum / all;
            }

            // Round craters scattered over a ball: a dark bowl with a bright rim.
            float Craters(float3 n, float scale)
            {
                float3 p = n * scale, cell = floor(p);
                float shade = 0.0;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                {
                    float3 c = cell + float3(x, y, z);
                    float r = 0.16 + 0.3 * Hash3(c + 5.3);
                    float3 at = c + 0.5 + 0.5 * (float3(Hash3(c), Hash3(c + 17.1), Hash3(c + 31.7)) - 0.5);
                    float k = length(p - at) / r;
                    shade += 0.1 * exp(-(k - 1.0) * (k - 1.0) * 30.0) - 0.13 * smoothstep(1.0, 0.5, k);
                }
                return shade;
            }

            // Small stars, spread evenly by drawing them on the six faces of a cube.
            float3 StarField(float3 d, float density, float rare, float seed)
            {
                float3 a = abs(d);
                float2 uv = a.x > a.y && a.x > a.z ? d.yz / a.x : a.y > a.z ? d.xz / a.y : d.xy / a.z;
                float face = a.x > a.y && a.x > a.z ? (d.x > 0.0 ? 1.0 : 2.0) : a.y > a.z ? (d.y > 0.0 ? 3.0 : 4.0) : (d.z > 0.0 ? 5.0 : 6.0);
                float2 p = uv * density + face * 57.0, cell = floor(p);
                float h = Hash3(float3(cell, seed)), warm = Hash3(float3(cell, seed + 9.0));
                float2 off = frac(p) - 0.5 - 0.5 * (float2(Hash3(float3(cell, seed + 3.0)), Hash3(float3(cell, seed + 6.0))) - 0.5);
                float size = 26.0 + 90.0 * frac(h * 77.0);
                float glow = step(rare, h) * saturate(1.0 - dot(off, off) * size);
                return glow * glow * (0.25 + 1.2 * frac(h * 913.0)) * lerp(float3(0.72, 0.84, 1.0), float3(1.0, 0.86, 0.7), warm);
            }

            // The colour of a planet at a point on its surface, before sunlight.
            float3 Surface(float3 n, float kind, out float cloud)
            {
                cloud = 0.0;
                if (kind < 1.5)
                {
                    float land = Fbm3(n * 1.9 + 4.1, 6), dry = Fbm3(n * 3.7 + 9.0, 4), pole = abs(n.y) + 0.08 * (dry - 0.5);
                    float3 sea = lerp(float3(0.01, 0.045, 0.16), float3(0.02, 0.13, 0.27), smoothstep(0.4, 0.53, land));
                    float3 ground = lerp(float3(0.05, 0.13, 0.035), float3(0.34, 0.25, 0.12), smoothstep(0.42, 0.62, dry + 0.18 * (0.5 - abs(n.y))));
                    float3 c = lerp(sea, ground, smoothstep(0.525, 0.545, land));
                    c = lerp(c, float3(0.85, 0.9, 0.95), smoothstep(0.84, 0.89, pole));
                    float3 q = n * 2.6 + Fbm3(n * 2.1 + _Drift * 0.004, 3) * 1.6;
                    cloud = smoothstep(0.5, 0.74, Fbm3(q * float3(1.0, 1.7, 1.0) + _Drift * 0.006, 6));
                    return lerp(c, float3(0.9, 0.92, 0.95), cloud * 0.92);
                }
                if (kind < 2.5)
                {
                    float seas = smoothstep(0.47, 0.6, Fbm3(n * 1.7 + 2.0, 4));
                    return (lerp(0.34, 0.15, seas) + 0.12 * (Fbm3(n * 9.0, 4) - 0.5) + Craters(n, 3.0) + 0.7 * Craters(n + 3.0, 7.0) + 0.5 * Craters(n + 7.0, 15.0)) * float3(1.0, 0.98, 0.95);
                }
                if (kind < 3.5)
                {
                    float a = Fbm3(n * 2.1 + 6.0, 6), b = Fbm3(n * 6.0, 4);
                    float3 c = lerp(float3(0.42, 0.16, 0.07), float3(0.2, 0.08, 0.05), smoothstep(0.45, 0.62, a)) * (0.75 + 0.5 * b) + 0.35 * Craters(n, 6.0) * float3(1.0, 0.6, 0.4);
                    return lerp(c, float3(0.85, 0.82, 0.8), smoothstep(0.93, 0.955, abs(n.y) + 0.04 * (b - 0.5)));
                }
                // Bands of cloud, stirred a little at their edges.
                float swirl = Fbm3(n * float3(3.0, 9.0, 3.0) + 3.0, 5) - 0.5, y = n.y * (kind < 4.5 ? 9.0 : 7.0) + swirl * 1.5;
                float band = 0.5 + 0.5 * sin(y * 2.0) * (0.6 + 0.4 * sin(y * 0.7 + 1.0)), fine = 0.5 + 0.5 * sin(y * 7.0 + swirl * 6.0);
                if (kind > 4.5) return lerp(float3(0.5, 0.38, 0.22), float3(0.75, 0.62, 0.42), band) * (0.9 + 0.12 * fine);
                float3 e = lerp(float3(0.38, 0.18, 0.09), float3(0.78, 0.65, 0.5), band) * (0.85 + 0.2 * fine);
                float2 spot = float2(atan2(n.x, -n.z) - 0.5, (n.y + 0.33) * 2.0);
                return lerp(e, float3(0.5, 0.12, 0.05) * (0.9 + 0.3 * fine), smoothstep(0.32, 0.2, length(spot)));
            }

            // Everything beyond the air: stars, the Milky Way, the sun and one planet.
            float3 Space(float3 d, float3 col, float pixel)
            {
                float3 toSun = normalize(_SunDir.xyz);
                float band = dot(d, normalize(float3(0.45, 0.62, -0.64)));
                float milky = exp(-band * band * 16.0), dust = Fbm3(d * 5.0, 5);
                col += milky * smoothstep(0.32, 0.75, dust) * lerp(float3(0.05, 0.06, 0.1), float3(0.11, 0.085, 0.08), Fbm3(d * 2.3 + 5.0, 3)) * (1.0 - 0.75 * smoothstep(0.45, 0.62, Fbm3(d * 8.0 + 20.0, 4)) * exp(-band * band * 90.0));
                col += (StarField(d, 46.0, 0.93, 1.0) * 1.6 + StarField(d, 110.0, 0.93 - 0.12 * milky, 2.0) * 0.8) * _Stars;
                float s = saturate(dot(d, toSun));
                col += _SunColor.rgb * (smoothstep(0.99985, 0.9999, s) * 12.0 + pow(s, 2600.0) * 3.0 + pow(s, 240.0) * 0.22 + pow(s, 24.0) * 0.03);
                if (_Planet < 0.5) return col;

                // A ball far away is a disc: work out where on it we are looking, then stand the surface up from there.
                float3 to = normalize(_PlanetDir.xyz), right = normalize(cross(abs(to.y) > 0.99 ? float3(0, 0, 1) : float3(0, 1, 0), to)), above = cross(to, right);
                float ahead = dot(d, to), wide = sin(_PlanetSize);
                float2 q = float2(dot(d, right), dot(d, above)) / wide;
                float r = length(q), edge = max(pixel / wide, 0.0005);
                if (ahead <= 0.0) return col;
                float air = _Planet < 1.5 ? 1.0 : _Planet < 2.5 ? 0.0 : _Planet < 3.5 ? 0.25 : 0.3;
                float3 haze = _Planet < 1.5 ? float3(0.25, 0.5, 1.0) : _Planet < 3.5 ? float3(0.9, 0.5, 0.3) : float3(0.9, 0.75, 0.5);
                if (r < 1.0 + edge)
                {
                    float2 k = q / max(r, 1.0);
                    float z = sqrt(saturate(1.0 - dot(k, k)));
                    float3 n = normalize(right * k.x + above * k.y - to * z);
                    // The planet leans a little and turns slowly.
                    float lean = _Planet < 1.5 ? 0.41 : 0.2, turn = _Drift * 0.003 + 1.2;
                    float3 m = float3(k.x * cos(lean) + k.y * sin(lean), k.y * cos(lean) - k.x * sin(lean), -z);
                    m = float3(m.x * cos(turn) - m.z * sin(turn), m.y, m.x * sin(turn) + m.z * cos(turn));
                    float cloud, light = dot(n, toSun), day = _Planet > 1.5 && _Planet < 2.5 ? smoothstep(-0.02, 0.1, light) * (0.35 + 0.65 * saturate(light)) : smoothstep(-0.12, 0.3, light) * (0.3 + 0.7 * saturate(light));
                    float3 lit = Surface(m, _Planet, cloud) * (day * 1.9 + 0.012);
                    if (_Planet < 1.5)
                    {
                        // Sun glinting off the sea.
                        float3 h = normalize(toSun - d);
                        lit += pow(saturate(dot(n, h)), 90.0) * 0.35 * (1.0 - cloud) * day;
                    }
                    float rim = pow(1.0 - z, 3.0);
                    lit = lerp(lit, haze * (day * 1.1 + 0.01), saturate(rim * air * 0.85));
                    if (_Planet > 4.5) lit *= 1.0 - 0.55 * smoothstep(0.07, 0.03, abs(k.y - 0.16 + 0.32 * k.x)) * step(0.0, z);
                    col = lerp(col, lit, smoothstep(1.0 + edge, 1.0 - edge, r));
                }
                if (r > 1.0) col += haze * air * exp(-(r - 1.0) * 26.0) * 0.55 * smoothstep(-0.35, 0.5, dot(normalize(right * q.x + above * q.y), toSun)) * smoothstep(1.0 - edge, 1.0 + edge, r);
                if (_Planet > 4.5)
                {
                    // Rings: a flat disc seen at a slant, in front of the lower half of the ball and behind the upper half.
                    float2 t = float2(q.x * 0.954 - q.y * 0.3, (q.y * 0.954 + q.x * 0.3) / 0.27);
                    float k = length(t);
                    float ring = smoothstep(1.28, 1.34, k) * smoothstep(2.3, 2.24, k) * (0.55 + 0.45 * ValueNoise(float2(k * 26.0, 3.0))) * (1.0 - 0.85 * smoothstep(0.05, 0.02, abs(k - 1.93)));
                    float hidden = step(0.0, t.y) * smoothstep(1.0 + edge, 1.0 - edge, r);
                    col = lerp(col, float3(0.78, 0.68, 0.52) * (0.6 + 0.35 * ValueNoise(float2(k * 9.0, 7.0))), ring * 0.85 * (1.0 - hidden));
                }
                return col;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float pixel = length(fwidth(d));
                if (_Space > 0.5) return half4(Space(d, _Zenith.rgb, pixel), 1.0);
                float up = saturate(d.y), down = saturate(-d.y);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.55));
                col = lerp(col, _Below.rgb, saturate(down * 6.0));

                // Stars twinkle in cells on the sky.
                float2 cell = float2(atan2(d.x, d.z) * 60.0, asin(clamp(d.y, -1.0, 1.0)) * 60.0);
                float seed = Hash2(floor(cell));
                float2 off = frac(cell) - 0.5;
                float star = step(0.965, seed) * saturate(1.0 - dot(off, off) * 22.0) * (0.55 + 0.45 * sin(_Time.y * 2.0 + seed * 400.0));
                col += star * _Stars * saturate(d.y * 5.0);

                // Sun and moon
                float s = dot(d, normalize(_SunDir.xyz)), m = dot(d, normalize(_MoonDir.xyz));
                float above = saturate(d.y * 20.0 + 0.6);
                col += _SunColor.rgb * (pow(saturate(s), 1400.0) * 9.0 + pow(saturate(s), 60.0) * 0.22 + pow(saturate(s), 7.0) * 0.1) * above * (1.0 - _Clouds * 0.7 - pow(_Clouds, 4.0) * 0.3);
                col += float3(0.75, 0.82, 1.0) * (smoothstep(0.99955, 0.9997, m) * 0.9 + pow(saturate(m), 220.0) * 0.12) * _Stars * above;

                // Two layers of drifting cloud
                if (d.y > 0.01)
                {
                    float2 p = d.xz / (d.y + 0.12);
                    float n = CloudNoise(p * 0.9 + float2(_Drift, _Drift * 0.35)) * 0.7 + CloudNoise(p * 2.1 - float2(_Drift * 0.6, 0.0)) * 0.3;
                    float edge = lerp(0.74, 0.2, _Clouds);
                    float cover = smoothstep(edge, edge + 0.24, n) * smoothstep(0.01, 0.16, d.y);
                    float3 lit = _CloudColor.rgb * (0.8 + 0.3 * smoothstep(edge, edge + 0.4, n)) + _SunColor.rgb * pow(saturate(s), 10.0) * 0.18 * (1.0 - _Clouds);
                    col = lerp(col, lit, cover * 0.92);
                }
                col += _Flash * float3(0.7, 0.78, 1.0) * (0.25 + 0.75 * up);
                if (_Flash > 0.002) col += Lightning(d, pixel) * saturate(_Flash * 2.5) * float3(1.7, 1.8, 2.2);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
