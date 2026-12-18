// Thin ink outlines over the whole frame (art bible), found from jumps in depth and in surface direction.
// Drawn by a Full Screen Pass renderer feature before post-processing, so fog, bloom and the blindfold filter sit on top.
Shader "Prescript/Outline"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off
        // Characters mark the stencil with their outline group and draw their own outline around the silhouette
        // only, so the screen outline leaves them alone: no second, offset line, and no lines inside the hair.
        Stencil { Ref 0 Comp Equal }

        Pass
        {
            Name "Outline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            // Ink: Palette.Shadow, kept blue-black. Width in pixels at 1080p.
            static const half3 Ink = half3(0.0549, 0.0667, 0.0863);
            static const float Width = 1.25;

            float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float2 px = Width * (_ScreenParams.y / 1080.0) / _ScreenParams.xy;
                float d = Eye(uv);
                float dl = Eye(uv - float2(px.x, 0)), dr = Eye(uv + float2(px.x, 0));
                float dd = Eye(uv - float2(0, px.y)), du = Eye(uv + float2(0, px.y));
                // Relative depth jump, so near and far edges read alike.
                float depthEdge = (abs(dl - d) + abs(dr - d) + abs(dd - d) + abs(du - d)) / max(d, 0.001);
                depthEdge = smoothstep(0.18, 0.35, depthEdge);

                half3 n = SampleSceneNormals(uv);
                half3 nl = SampleSceneNormals(uv - float2(px.x, 0)), nr = SampleSceneNormals(uv + float2(px.x, 0));
                half3 nd = SampleSceneNormals(uv - float2(0, px.y)), nu = SampleSceneNormals(uv + float2(0, px.y));
                half normalEdge = (1 - dot(n, nl)) + (1 - dot(n, nr)) + (1 - dot(n, nd)) + (1 - dot(n, nu));
                normalEdge = smoothstep(0.5, 0.9, normalEdge);

                half edge = max(depthEdge, normalEdge);
                // Thin out with distance and leave the sky alone.
                edge *= 1 - smoothstep(30.0, 70.0, d);
                edge *= 1 - step(_ProjectionParams.z * 0.98, d);
                // Ink only ever darkens, so lines never read as pale wires on a black night street.
                return half4(lerp(scene.rgb, min(scene.rgb * 0.3, Ink), edge * 0.9), scene.a);
            }
            ENDHLSL
        }
    }
}
