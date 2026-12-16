Shader "MarrowFood/MobileLiquid"
{
    Properties
    {
        _Color("Liquid color", Color)=(0.5,0.75,0.95,1)
        _FillAmount("Fill", Range(0,1))=0
        _LiquidPlane("Plane (unit cylinder)", Vector)=(0,1,0,0)
        _SurfaceColor("Surface tint", Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        Pass
        {
            Name "Liquid"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color,_LiquidPlane,_SurfaceColor;
            float _FillAmount;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 q:TEXCOORD0; float surface:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 q=v.positionOS.xyz*float3(2,1,2);
                if(v.uv.x>.5)
                {
                    float3 n=normalize(_LiquidPlane.xyz);
                    float3 axis=abs(n.y)>.9?float3(1,0,0):float3(0,1,0);
                    float3 u=normalize(cross(n,axis));
                    float3 w=cross(n,u);
                    q=n*_LiquidPlane.w + (u*v.positionOS.x+w*v.positionOS.z)*1.5;
                }
                o.q=q; o.surface=v.uv.x;
                o.positionCS=TransformObjectToHClip(q*float3(.5,1,.5));
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(_FillAmount-.0001);
                if(i.surface>.5)
                {
                    clip(1-dot(i.q.xz,i.q.xz));
                    clip(1-abs(i.q.y));
                    return half4(saturate(_Color.rgb*_SurfaceColor.rgb*1.12h),1);
                }
                clip(_LiquidPlane.w-dot(_LiquidPlane.xyz,i.q)+.0001);
                half shade=.78h+.18h*saturate(i.q.y*.5h+.5h);
                return half4(_Color.rgb*shade,1);
            }
            ENDHLSL
        }
    }
}