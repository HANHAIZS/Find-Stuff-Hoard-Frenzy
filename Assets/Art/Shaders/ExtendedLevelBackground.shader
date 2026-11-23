Shader "ClutterHunt/ExtendedLevelBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original Background", 2D) = "white" {}
        _BottomTex ("Painted Bottom Continuation", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SourceHeight ("Original Height In Pixels", Float) = 1560
        _BottomUvMaxY ("Continuation Crop Upper UV", Float) = 1
        _ExtensionPixels ("Continuation Height In Source Pixels", Float) = 480
        _SeamPixels ("Seam Blend Below Source", Float) = 24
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 localPosition:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex, _BottomTex;
            fixed4 _Color, _TextureSampleAdd;
            float _SourceHeight, _ExtensionPixels, _SeamPixels, _BottomUvMaxY;
            float4 _ClipRect, _BottomTex_TexelSize;
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.localPosition=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 color;
                if(i.uv.y<0)
                {
                    float depth=-i.uv.y*max(1,_SourceHeight);
                    float2 bottomUV=float2(i.uv.x,(1-depth/max(1,_ExtensionPixels))*_BottomUvMaxY);
                    // Clamp to texel centers INSIDE the selected crop; bilinear filtering
                    // must not pull the retained source context into the continuation.
                    float lastRow=(floor(_BottomUvMaxY/_BottomTex_TexelSize.y)-.5)*_BottomTex_TexelSize.y;
                    bottomUV.y=clamp(bottomUV.y,.5*_BottomTex_TexelSize.y,lastRow);
                    fixed4 painted=tex2D(_BottomTex,bottomUV);
                    fixed4 edge=tex2D(_MainTex,float2(i.uv.x,0));
                    // Blend wholly BELOW the source edge; every original valid-UV pixel is untouched.
                    float blend=smoothstep(0,max(1,_SeamPixels),depth);
                    color=lerp(edge,painted,blend);
                }
                else color=tex2D(_MainTex,i.uv);
                color=(color+_TextureSampleAdd)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.localPosition.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
