Shader "SkinSelection/BrushStencil"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Main Tex", 2D) = "white" {}
        _Brightness ("Brightness", Range(0, 1)) = 0.785
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Glossiness ("Glossiness", Range(0, 1)) = 0

        _Stencil ("Stencil ID", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Float) = 3
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilOp ("Stencil Operation", Float) = 0
        _StencilReadMask ("Stencil Read Mask", Float) = 1
        _StencilWriteMask ("Stencil Write Mask", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Transparent+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode" = "ForwardBase" }

            Blend One Zero
            ZWrite On
            Cull Back

            Stencil
            {
                Ref [_Stencil]
                Comp [_StencilComp]
                Pass [_StencilOp]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "UnityStandardUtils.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Brightness;
            float _Metallic;
            float _Glossiness;

            UNITY_INSTANCING_BUFFER_START(UnityPerRenderer)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_INSTANCING_BUFFER_END(UnityPerRenderer)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                fixed4 color = UNITY_ACCESS_INSTANCED_PROP(UnityPerRenderer, _Color);
                fixed3 normal = normalize(i.worldNormal);
                fixed3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                fixed3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                fixed diffuseFactor = saturate(dot(normal, lightDir));

                fixed3 albedo = tex2D(_MainTex, i.uv).rgb * color.rgb;
                fixed3 lighting = UNITY_LIGHTMODEL_AMBIENT.rgb + _LightColor0.rgb * diffuseFactor;
                lighting *= _Brightness;

                fixed metallic = saturate(_Metallic);
                fixed glossiness = saturate(_Glossiness);
                fixed3 specColor = lerp(fixed3(0.04, 0.04, 0.04), albedo, metallic);

                fixed3 halfDir = normalize(lightDir + viewDir);
                fixed specPower = lerp(16.0, 256.0, glossiness);
                fixed specTerm = pow(saturate(dot(normal, halfDir)), specPower) * (specPower + 8.0) * 0.0397887;
                fixed3 directSpec = specColor * _LightColor0.rgb * specTerm * diffuseFactor * _Brightness;

                fixed3 reflectDir = reflect(-viewDir, normal);
                fixed4 envSample = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflectDir, (1.0 - glossiness) * 6.0);
                fixed3 envColor = max(DecodeHDR(envSample, unity_SpecCube0_HDR), UNITY_LIGHTMODEL_AMBIENT.rgb);
                fixed fresnel = pow(1.0 - saturate(dot(normal, viewDir)), 5.0);
                fixed3 envSpec = envColor * lerp(specColor, fixed3(1.0, 1.0, 1.0), fresnel) * _Brightness;

                fixed3 result = albedo * lighting * (1.0 - metallic) + (envSpec + directSpec) * metallic;
                return fixed4(result, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
