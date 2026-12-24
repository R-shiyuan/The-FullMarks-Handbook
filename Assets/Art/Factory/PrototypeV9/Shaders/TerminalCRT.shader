Shader "Factory/Terminal CRT Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PanelSize ("Panel design size", Vector) = (1056,738,0,0)
        _PixelSize ("Panel screen size", Vector) = (1056,738,0,0)
        _ScanOpacity ("Scan opacity", Range(0,1)) = 0.3406667
        _ScanPeriod ("Scan period in screen pixels", Float) = 4
        _VignetteStrength ("Vignette strength", Range(0,1)) = 1
        _CornerRadius ("Corner radius", Float) = 27
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float4 _PanelSize, _PixelSize, _ClipRect;
            float _ScanOpacity, _ScanPeriod, _VignetteStrength, _CornerRadius;
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o;
            }
            // Integral of the one-pixel dark band, including fractional pixel coverage.
            float bandIntegral(float y)
            {
                float period=max(1,_ScanPeriod); float cycle=floor(y/period);
                return cycle+clamp(y-cycle*period-period*.5,0,1);
            }
            fixed4 frag(v2f i):SV_Target
            {
                float top=1-i.uv.y;
                float row=top*_PixelSize.y;
                float coverage=saturate(bandIntegral(row+.5)-bandIntegral(row-.5));
                float scan=coverage*_ScanOpacity;
                // CSS radial-gradient(ellipse at 50% 46%, ...), farthest-corner sizing.
                float2 p=float2((i.uv.x-.5)/.70710678,(top-.46)/.76367532);
                float d=length(p);
                float shade=d<.66?lerp(0,34.0/255,saturate((d-.45)/.21)):
                    d<.94?lerp(34.0/255,145.0/255,(d-.66)/.28):lerp(145.0/255,201.0/255,saturate((d-.94)/.06));
                shade*=_VignetteStrength;
                float3 glass=d<.94?float3(5,3,7)/255.0:lerp(float3(5,3,7),float3(3,2,5),saturate((d-.94)/.06))/255.0;
                float alpha=shade+scan*(1-shade);
                float3 rgb=glass*shade/max(alpha,.00001);
                float2 q=abs((i.uv-.5)*_PanelSize.xy)-(_PanelSize.xy*.5-_CornerRadius);
                float distance=length(max(q,0))+min(max(q.x,q.y),0)-_CornerRadius;
                float edge=max(.001,fwidth(distance));
                alpha*=saturate(.5-distance/edge)*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                // CSS blends this black veil in display space. Match its visible transmission
                // in Unity's linear framebuffer (rather than leaving a 32% veil visibly too weak).
                alpha=1-GammaToLinearSpaceExact(1-saturate(alpha));
                rgb=GammaToLinearSpace(rgb);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha-.001);
                #endif
                return fixed4(rgb,alpha);
            }
            ENDCG
        }
    }
}
