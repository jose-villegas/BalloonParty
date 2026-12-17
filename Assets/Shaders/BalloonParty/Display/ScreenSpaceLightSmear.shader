Shader "Hidden/BalloonParty/Display/ScreenSpaceLightSmear"
{
    // The bounce light's buffer (see the package's BounceGather.cginc), where shadows land on the game's backdrop: on the
    // clouds in the sky, and on the grass everywhere on a ground level. _CloudGateStrength says how much of a shadow
    // is lost where there is no cloud; with no cloud field, none is.
    Properties
    {
        _MainTex ("Scene copy", 2D) = "black" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment BounceGatherFrag
            #pragma target 3.0
            #pragma multi_compile_local _ BL2D_LOW_QUALITY
            #include "../Include/BackgroundField.cginc"
            #include "../Include/Ground.cginc"

            half _CloudGateStrength;

            half ShadowReceived(float2 worldPos)
            {
                half surface = max(BackgroundFieldGate(worldPos), GroundCoverageAt(worldPos));
                return lerp(1.0, surface, _CloudGateStrength);
            }

            #define BL2D_SHADOW_RECEIVED(worldPos) ShadowReceived(worldPos)
            #include "Packages/com.baiyuandian.bouncelight2d/ShaderLibrary/BounceGather.cginc"
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment BounceSoftenFrag
            #pragma target 3.0
            #include "Packages/com.baiyuandian.bouncelight2d/ShaderLibrary/BounceGather.cginc"
            ENDCG
        }
    }
}
