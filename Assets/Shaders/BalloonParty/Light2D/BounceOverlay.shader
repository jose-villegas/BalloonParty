Shader "Hidden/BalloonParty/Light2D/BounceOverlay"
{
    // The bounce light laid over the frame with no hooks: see BounceOverlay.cginc.
    Properties
    {
        [NoScaleOffset] _LightTex ("Light Buffer", 2D) = "gray" {}
        _ShadowTint     ("Shadow Tint",     Color)       = (0.55, 0.6, 0.75, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.35
        _BounceStrength ("Bounce Strength", Range(0, 2)) = 0.25
        // What the bounce is measured against, set from the camera's background: open background gets no tint.
        _AmbientColor   ("Ambient Color",   Color)       = (0.6, 0.8, 0.95, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType"      = "Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend DstColor SrcColor

        Pass
        {
            CGPROGRAM
            #pragma vertex BounceOverlayVert
            #pragma fragment BounceOverlayFrag
            #include "BounceOverlay.cginc"
            ENDCG
        }
    }
}
