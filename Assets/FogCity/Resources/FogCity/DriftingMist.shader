Shader "Fog City/Drifting Mist"
{
    Properties
    {
        _FogTint ("Mist tint", Color) = (.76, .83, .89, 1)
        _FogData ("Density, seed, local fade, stretch", Vector) = (.6, 0, 1, 4)
        _FogFocus ("Player position", Vector) = (0, 0, 0, 0)
        _FogDrift ("Elapsed weather time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ FOG_SOFT
            #include "UnityCG.cginc"

            float4 _FogTint;
            float4 _FogData;
            float4 _FogFocus;
            float _FogDrift;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                #if defined(FOG_SOFT)
                float4 screen : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                #endif
            };

            Fragment Vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.world = mul(unity_ObjectToWorld, input.position).xz;
                #if defined(FOG_SOFT)
                output.screen = ComputeScreenPos(output.position);
                output.eyeDepth = -UnityObjectToViewPos(input.position).z;
                #endif
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 position)
            {
                float2 cell = floor(position);
                float2 local = frac(position);
                float2 weight = local * local * (3 - 2 * local);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), weight.x),
                            weight.y);
            }

            fixed4 Frag(Fragment fragment) : SV_Target
            {
                float local = _FogData.z;
                float2 uv = fragment.uv;
                float2 pattern = float2(uv.x * _FogData.w, uv.y * 3.6) + _FogData.y * 23.83;
                float2 flow = float2(_FogDrift * .16, _FogDrift * -.029);
                float slow = Noise(pattern + flow);
                float detail = Noise(pattern * 2.09 - flow * .36 + float2(11.73, 4.41));
                float structure = slow * .69 + detail * .31;
                #if defined(FOG_SOFT)
                structure = lerp(structure, Noise(pattern * 4.07 + flow * .57), .096);
                #endif

                float edgeX = smoothstep(0, lerp(.07, .24, local), min(uv.x, 1 - uv.x));
                float centerY = .5 + (slow - .5) * lerp(.09, .27, local);
                float edgeY = 1 - smoothstep(lerp(.29, .11, local), .49, abs(uv.y - centerY));
                edgeY *= smoothstep(0, .135, min(uv.y, 1 - uv.y));
                float billows = smoothstep(.19, .79, structure);
                float alpha = _FogData.x * edgeX * edgeY * lerp(.26, .99, billows);

                if (local > .5)
                {
                    float distanceToPlayer = length(fragment.world - _FogFocus.xz);
                    alpha *= smoothstep(2.7, 5.1, distanceToPlayer);
                    alpha *= 1 - smoothstep(11, 21, distanceToPlayer);
                }

                #if defined(FOG_SOFT)
                float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(fragment.screen)));
                alpha *= saturate((depth - fragment.eyeDepth) * 1.18 + .15);
                #endif

                float light = lerp(.81, 1.15, billows);
                return fixed4(_FogTint.rgb * light, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
