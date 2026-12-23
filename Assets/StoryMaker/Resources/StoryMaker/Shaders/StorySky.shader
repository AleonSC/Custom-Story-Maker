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
                float4 _SunDir, _MoonDir;
                float _Clouds, _Stars, _Drift, _Flash;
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

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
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
                col += _SunColor.rgb * (pow(saturate(s), 1400.0) * 9.0 + pow(saturate(s), 60.0) * 0.22 + pow(saturate(s), 7.0) * 0.1) * above * (1.0 - _Clouds * 0.7);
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
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
