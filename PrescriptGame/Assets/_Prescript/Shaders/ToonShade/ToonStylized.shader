// Experiment: stylised toon for the witch game (URP, Unity 6).
// Prescript copy: adds street lamps (additional lights), fog, a DepthNormals pass for the screen outline, darkness that
// follows how much light there is (the original keeps the shadow side bright even at night), and faint brush strokes.
// Fixes the two things that felt off in Magic/ToonCharacter:
//  * Colours/shadows: shadows are not a flat blue multiply. They are a hue-shifted, slightly more saturated version of the albedo
//    (cool-shifted), with a warm light side, a soft painted core-shadow band, and a bounce-light tint in the darkest part.
//  * Outline: constant width in PIXELS (not world units), coloured from the albedo instead of one dark blue for everything, and it uses
//    smoothed normals (blend of mesh normal and direction from the pivot) so hard-edged low-poly models do not split open.
Shader "ToonShade/Stylized"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Toggle] _UseVertexColor ("Use Vertex Colour", Float) = 0
        _PaintedLight ("Painted Texture (light and shadow are in the texture)", Range(0, 1)) = 0

        [Header(Light)]
        _LightWarmth ("Lit Side Warm Tint", Color) = (1.0, 0.96, 0.88, 1)
        _ShadowHueShift ("Shadow Hue Shift (cool)", Range(0, 1)) = 0.55
        _ShadowTint ("Shadow Colour (multiplied)", Color) = (0.62, 0.62, 0.9, 1)
        _ShadowSaturation ("Shadow Saturation Boost", Range(0.5, 2)) = 1.25
        _ShadowDepth ("Shadow Depth", Range(0, 1)) = 0.5
        _TerminatorPos ("Shadow Edge Position", Range(0.2, 0.8)) = 0.5
        _TerminatorSoftness ("Shadow Edge Softness", Range(0.005, 0.6)) = 0.3
        _CastSoftness ("Cast Shadow Softness", Range(0, 1)) = 0.8
        _ReceiveShadow ("Receive Cast Shadows (0 = none)", Range(0, 1)) = 1
        _ShadeAmount ("Form Shading Amount (0 = flat, no shadow side)", Range(0, 1)) = 1
        _CoreShadowPos ("Core Shadow Position", Range(0.0, 0.5)) = 0.22
        _CoreShadowStrength ("Core Shadow Strength", Range(0, 1)) = 0.35
        _BounceColor ("Bounce Light Colour", Color) = (0.95, 0.7, 0.8, 1)
        _BounceStrength ("Bounce Strength", Range(0, 1)) = 0.1
        _AmbientLift ("Ambient Lift", Range(0, 1)) = 0.3

        [Header(Shadow Style)]
        [Enum(Smooth, 0, Hard Cel, 1, Painterly Edge, 2)] _ShadowStyle ("Shadow Style", Float) = 0
        _PaintAmount ("Painterly: Edge Breakup", Range(0, 1)) = 0.35
        _PaintScale ("Painterly: Brush Size (higher = smaller)", Range(0.5, 20)) = 4

        [Header(Brush Strokes)]
        _StrokeStrength ("Stroke Strength (0 = flat colour)", Range(0, 0.4)) = 0
        _StrokeScale ("Stroke Size (higher = finer)", Range(1, 60)) = 22

        [Header(Kake ami Hatching)]
        _HatchStrength ("Hatching Strength (0 = off)", Range(0, 1)) = 0
        _HatchColor ("Hatch Line Colour", Color) = (0.16, 0.1, 0.3, 1)
        _HatchSpacing ("Hatch Spacing (pixels)", Range(3, 40)) = 9
        _HatchAngle ("Hatch Angle (degrees)", Range(0, 180)) = 45
        _HatchThickness ("Hatch Line Thickness", Range(0.05, 1)) = 0.5
        _HatchStart ("Hatch Starts Where Light Below", Range(0, 1)) = 0.5
        _HatchGap ("Light Drop Between Layers", Range(0.05, 0.5)) = 0.18

        [Header(Halftone)]
        _Halftone ("Halftone Look: cel light from the sun, dots in the shadow (0 = off)", Range(0, 1)) = 1
        _HalftoneEdge ("Halftone: Shadow Edge (facing the sun)", Range(-1, 1)) = 0.05
        _HalftoneSoftness ("Halftone: Edge Softness", Range(0.001, 0.3)) = 0.02
        _HalftoneShadow ("Halftone: Shadow Colour (multiplied)", Color) = (0.76, 0.72, 0.86, 1)
        _HalftoneColor ("Halftone: Dot Colour", Color) = (0.12, 0.1, 0.16, 1)
        _HalftoneSpacing ("Halftone: Dot Spacing (pixels at 1080p)", Range(3, 30)) = 7
        _HalftoneMax ("Halftone: Biggest Dot", Range(0, 1)) = 0.75
        _HalftoneInk ("Halftone: Dots Take the Dot Colour (0 = a darker shade of the surface)", Range(0, 1)) = 0.3
        _HalftoneDepth ("Halftone: How Dark the Dots Are", Range(0, 1)) = 0.5

        [Header(Specular and Rim)]
        _SpecColor2 ("Highlight Colour", Color) = (1, 0.97, 0.9, 1)
        _SpecSize ("Highlight Size", Range(0, 1)) = 0.12
        _SpecSoftness ("Highlight Softness", Range(0.001, 0.3)) = 0.03
        _SpecStrength ("Highlight Strength", Range(0, 1)) = 0.5
        _RimColor ("Rim Colour", Color) = (0.8, 0.9, 1, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.25

        [Header(Hair)]
        _HairStrands ("Hair: Painted Strand Lines (0 = off)", Range(0, 1)) = 0
        _HairStrandFreq ("Hair: Strand Count Around Head", Range(4, 80)) = 34
        _HairBand ("Hair: Highlight Band Strength (0 = off)", Range(0, 1)) = 0
        _HairBandHeight ("Hair: Band Height (normal facing up)", Range(-0.5, 1)) = 0.45
        _HairBandWidth ("Hair: Band Width", Range(0.02, 0.5)) = 0.12
        _HairBandLift ("Hair: Band Brightness", Range(0, 1)) = 0.45

        [Header(Outline)]
        _OutlineColor ("Outline Colour", Color) = (0.1, 0.08, 0.2, 1)
        _OutlineFromAlbedo ("Outline Takes Albedo Colour", Range(0, 1)) = 0.6
        _OutlineWidth ("Outline Width (pixels)", Range(0, 20)) = 5
        _OutlineSmooth ("Outline Normal Smoothing", Range(0, 1)) = 0.6
        _OutlineVariation ("Stroke Variation (thick/thin like ink)", Range(0, 1)) = 0.8
        _OutlineThinMin ("Thinnest Stroke (x width)", Range(0, 1)) = 0.25
        _OutlineThickMax ("Thickest Stroke (x width)", Range(1, 4)) = 2.2
        _OutlineVarFreq ("Stroke Variation Frequency", Range(0.2, 12)) = 2.5
        [Toggle] _OutlineShiftFromLight ("Shift Line Away From Light (ignores X/Y below)", Float) = 0
        _OutlineShiftAmount ("Shift Amount When Following Light", Range(0, 1)) = 1
        _OutlineShiftX ("Stroke Shift X on screen (- left, + right, max +-1)", Range(-1, 1)) = 0
        _OutlineShiftY ("Stroke Shift Y on screen (- down, + up, max +-1)", Range(-1, 1)) = 0
        _OutlineOffset ("Stroke Offset (slides the thick/thin pattern, same frequency, max +-1)", Range(-1, 1)) = 0
        _OutlineFadeStart ("Far Shrink Starts At Distance", Range(1, 100)) = 8
        _OutlineFarMin ("Far Minimum Width (x)", Range(0, 1)) = 0.15
        _OutlineDepthPush ("Outline Push Back (keeps it out of neighbours)", Range(0, 20)) = 6
        [IntRange] _OutlineGroup ("Outline Group (same number = no lines between them)", Range(1, 255)) = 1

        [Header(Glow)]
        [HDR] _EmissionColor ("Glow Colour", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _LightWarmth, _ShadowTint, _BounceColor, _SpecColor2, _RimColor, _OutlineColor, _EmissionColor;
            half _CastSoftness, _ReceiveShadow, _ShadeAmount, _UseVertexColor, _ShadowHueShift, _ShadowSaturation, _ShadowDepth, _TerminatorPos, _TerminatorSoftness;
            half _CoreShadowPos, _CoreShadowStrength, _BounceStrength, _AmbientLift;
            half _SpecSize, _SpecSoftness, _SpecStrength, _RimPower, _RimStrength;
            half _PaintedLight;
            half _OutlineFromAlbedo, _OutlineWidth, _OutlineSmooth, _OutlineDepthPush;
            half _OutlineVariation, _OutlineThinMin, _OutlineThickMax, _OutlineVarFreq, _OutlineShiftFromLight, _OutlineShiftAmount;
            half _OutlineShiftX, _OutlineShiftY, _OutlineFadeStart, _OutlineFarMin, _OutlineOffset;
            half4 _HatchColor;
            half _ShadowStyle, _PaintAmount, _PaintScale, _StrokeStrength, _StrokeScale;
            half _HatchStrength, _HatchSpacing, _HatchAngle, _HatchThickness, _HatchStart, _HatchGap;
            half _HairStrands, _HairStrandFreq, _HairBand, _HairBandHeight, _HairBandWidth, _HairBandLift;
            half4 _HalftoneShadow, _HalftoneColor;
            half _Halftone, _HalftoneEdge, _HalftoneSoftness, _HalftoneSpacing, _HalftoneMax, _HalftoneInk, _HalftoneDepth;
        CBUFFER_END
        ENDHLSL

        // ---------------- toon colour ----------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            // marks every pixel of this object's body with its outline group; the outline pass refuses to draw on those pixels,
            // so parts of one object (and any objects sharing the group) never get outline lines running over each other
            Stencil { Ref [_OutlineGroup] Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "ToonOutline.hlsl"      // only for the noise helpers (Noise3)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 posOS : TEXCOORD3;
                half4 color : COLOR;
                half fog : TEXCOORD4;
            };

            // one set of parallel lines in screen pixels; depth (0..1) says how deep into the shadow we are and thickens the line
            half HatchLine(float2 pix, float ang, float spacing, half depth)
            {
                if (depth <= 0.001) return 0;
                float v = dot(pix, float2(cos(ang), sin(ang))) / spacing;
                float f = abs(frac(v) - 0.5) * 2.0;                       // 1 on the line centre, 0 half way between lines
                float th = lerp(0.12, 1.0, depth) * _HatchThickness;
                float aa = max(fwidth(v) * 2.0, 0.02);
                return smoothstep(1.0 - th - aa, 1.0 - th + aa, f);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.posOS = i.positionOS.xyz;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = i.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Brush streaks stuck to the object: long along its height, thin across, a few centimetres wide.
            half Strokes(float3 p, half3 nOS)
            {
                float3 w = pow(abs(nOS), 4.0);
                w /= (w.x + w.y + w.z + 1e-4);
                float s = _StrokeScale;
                float x = Noise3(float3(p.z * s, p.y * s * 0.16, 1.3)) * 0.65 + Noise3(float3(p.z * s * 2.3, p.y * s * 0.35, 4.1)) * 0.35;
                float z = Noise3(float3(p.x * s, p.y * s * 0.16, 2.7)) * 0.65 + Noise3(float3(p.x * s * 2.3, p.y * s * 0.35, 5.9)) * 0.35;
                float y = Noise3(float3(p.x * s, p.z * s * 0.16, 3.9)) * 0.65 + Noise3(float3(p.x * s * 2.3, p.z * s * 0.35, 6.2)) * 0.35;
                return x * w.x + y * w.y + z * w.z;
            }

            half Luma(half3 c) { return dot(c, half3(0.299, 0.587, 0.114)); }

            // shadow colour: rotate the albedo towards cool, saturate it, then multiply by the tint. Never a grey/black stain.
            half3 ShadowOf(half3 albedo)
            {
                half l = Luma(albedo);
                half3 sat = lerp(half3(l, l, l), albedo, _ShadowSaturation);
                // a cool shift: pull red down, push blue up in proportion to how much we shift
                half3 cool = half3(sat.r * 0.82, sat.g * 0.92, sat.b * 1.08);
                half3 s = lerp(sat, cool, _ShadowHueShift) * _ShadowTint.rgb;
                return lerp(albedo, s, _ShadowDepth * 2.0 > 1.0 ? 1.0 : _ShadowDepth * 2.0) * lerp(1.0, 0.82, saturate(_ShadowDepth * 2.0 - 1.0));
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb * lerp(half3(1, 1, 1), i.color.rgb, _UseVertexColor);
                if (_StrokeStrength > 0.001)
                    albedo *= 1.0 + (Strokes(i.posOS, TransformWorldToObjectDir(n)) - 0.5) * 2.0 * _StrokeStrength;

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS + n * 0.03);
                Light l = GetMainLight(shadowCoord);

                half ndl = dot(n, l.direction) * 0.5 + 0.5;                          // half-lambert
                half cast = smoothstep(0.0, 1.0, l.shadowAttenuation);               // soft-shadow filter already blurs the edge; this widens it
                cast = lerp(step(0.5, l.shadowAttenuation), cast, _CastSoftness);
                cast = lerp(1.0, cast, _ReceiveShadow);                              // 0 = ignore all cast shadows
                half lit = lerp(1.0, ndl, _ShadeAmount) * lerp(0.45, 1.0, cast);                             // cast shadows ease a surface into the shadow band

                // two-step painted look: lit / shadow with a soft edge, plus a darker core shadow band inside the shadow
                // shadow style: Smooth keeps the soft gradient; Hard Cel makes the edges crisp (like anime key art);
                // Painterly Edge breaks the edge up with brush-like noise that sticks to the object
                half soft = _TerminatorSoftness;
                half litS = lit;
                if (_ShadowStyle > 1.5)
                {
                    float nz = Noise3(i.posOS * _PaintScale) * 0.65 + Noise3(i.posOS * _PaintScale * 2.7 + 7.3) * 0.35;
                    litS += (nz - 0.5) * _PaintAmount;
                    soft = min(soft, 0.07);
                }
                else if (_ShadowStyle > 0.5) soft = 0.012;

                half toLit = smoothstep(_TerminatorPos - soft, _TerminatorPos + soft, litS);
                half core = smoothstep(_CoreShadowPos - soft, _CoreShadowPos + soft, litS);

                half3 shadowCol = ShadowOf(albedo);
                half3 coreCol = shadowCol * lerp(1.0, 0.7, _CoreShadowStrength);
                half3 darkSide = lerp(coreCol, shadowCol, core);

                // reflected bounce light tints the darkest part so shadows feel lit from the ground
                half bounceMask = saturate(-n.y * 0.5 + 0.5) * (1.0 - core * 0.6) * (1.0 - toLit);
                darkSide += _BounceColor.rgb * albedo * bounceMask * _BounceStrength;

                // The shadow side is lit by the sky and some sun spill: darker at night, full in daylight.
                // Never below 60%, so night walls stay deep blue beside the ground (which takes the full sky light).
                half3 sky = SampleSH(n);
                darkSide *= lerp(0.6, 1.0, saturate(Luma(sky) * 1.6 + Luma(l.color) * 0.45));

                half3 litCol = albedo * lerp(half3(1, 1, 1), _LightWarmth.rgb, 0.8) * (l.color * 0.9 + 0.1);
                half3 col = lerp(darkSide, litCol, toLit);
                col += albedo * sky * _AmbientLift * 0.5;

                // A hand-painted texture already holds its light and shadow: show it as painted, only as bright as the
                // scene (so it darkens at night), and let the lamps, highlight, rim and outline go on top.
                half exposure = clamp(0.3 + Luma(l.color) * 0.55 + Luma(sky) * 0.8, 0.32, 1.05);
                col = lerp(col, albedo * exposure * lerp(0.62, 1.0, cast), _PaintedLight);   // the sun's cast shadows still fall on it

                // Halftone look: a crisp two-tone light from the sun over the painted colour, with print dots in the shadow
                // that grow as it deepens. The shadow side follows the scene's brightness so it still darkens at night.
                half celLit = 1, dark = 0;
                if (_Halftone > 0.001)
                {
                    half ndlR = dot(n, l.direction);
                    half castH = step(0.5, l.shadowAttenuation);
                    castH = lerp(1.0, castH, _ReceiveShadow);
                    celLit = smoothstep(_HalftoneEdge - _HalftoneSoftness, _HalftoneEdge + _HalftoneSoftness, ndlR) * castH;
                    dark = saturate((_HalftoneEdge - ndlR) * 1.5 + (1.0 - castH) * 0.6);
                    half3 hue = l.color / max(max(l.color.r, max(l.color.g, l.color.b)), 0.01);
                    half3 litSide = albedo * max(exposure * 1.08, Luma(l.color) * 0.95) * lerp(half3(1, 1, 1), hue, 0.35);
                    half3 celCol = lerp(albedo * _HalftoneShadow.rgb * exposure, litSide, celLit);
                    celCol += albedo * sky * 0.25;
                    col = lerp(col, celCol, _Halftone);
                    toLit = lerp(toLit, celLit, _Halftone);
                }

                // Street lamps and other lights: their own falloff, banded by facing with the same painted edge.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                half4 shadowMask = half4(1, 1, 1, 1);
                half paintEdge = _ShadowStyle > 1.5 ? (Noise3(i.posOS * _PaintScale) - 0.5) * _PaintAmount : 0;
                // A painted texture already carries its brushwork: there the lamp's edge is a soft, wide falloff, as a
                // brush noise on a surface the lamp only grazes breaks up into blotches.
                paintEdge *= 1.0 - _PaintedLight;
                half edgeLo = lerp(0.45, 0.3, _PaintedLight), edgeHi = lerp(0.55, 0.7, _PaintedLight);
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light al = GetAdditionalLight(lightIndex, i.positionWS, shadowMask);
                    half f = smoothstep(edgeLo, edgeHi, dot(n, al.direction) * 0.5 + 0.5 + paintEdge);
                    col += albedo * al.color * al.distanceAttenuation * al.shadowAttenuation * lerp(0.3, 1.0, f);
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light al = GetAdditionalLight(lightIndex, i.positionWS, shadowMask);
                    half f = smoothstep(edgeLo, edgeHi, dot(n, al.direction) * 0.5 + 0.5 + paintEdge);
                    col += albedo * al.color * al.distanceAttenuation * al.shadowAttenuation * lerp(0.3, 1.0, f);
                LIGHT_LOOP_END
                #endif

                // stylised highlight: a crisp blob that only appears on the lit side
                half3 hv = normalize(l.direction + v);
                half spec = pow(saturate(dot(n, hv)), lerp(300.0, 8.0, _SpecSize));
                spec = smoothstep(0.5 - _SpecSoftness, 0.5 + _SpecSoftness, spec) * toLit * cast;
                col = lerp(col, _SpecColor2.rgb, spec * _SpecStrength);

                // Hair: the strands are painted, not modelled. Streaks run down from the crown (around the head's vertical
                // axis), and a comb-toothed highlight band sits where the hair turns up toward the viewer, like anime hair.
                if (_HairStrands > 0.001 || _HairBand > 0.001)
                {
                    half3 nOS = TransformWorldToObjectDir(n);
                    float az = atan2(nOS.x, nOS.z) / 6.2832 + 0.5;
                    float streak = Noise3(float3(az * _HairStrandFreq, nOS.y * 1.6, 0.7)) * 0.7 + Noise3(float3(az * _HairStrandFreq * 2.3, nOS.y * 3.0, 3.1)) * 0.3;
                    half gap = smoothstep(0.36, 0.22, streak);
                    col *= 1.0 - gap * _HairStrands * 0.45;
                    half ny = dot(n, half3(0, 1, 0)) + (streak - 0.5) * 0.22;
                    half band = saturate(1.0 - abs(ny - _HairBandHeight) / _HairBandWidth);
                    band = smoothstep(0.35, 0.6, band) * saturate(dot(n, v) * 1.5) * (1.0 - gap);
                    half3 shine = lerp(albedo * (1.0 + _HairBandLift), half3(0.8, 0.86, 1.0), _HairBandLift * 0.45);
                    col = lerp(col, shine * (l.color * 0.7 + 0.3), band * _HairBand * lerp(0.45, 1.0, toLit));
                }

                // rim light that respects the light direction
                half rim = pow(1.0 - saturate(dot(n, v)), _RimPower);
                rim *= _RimStrength * saturate(dot(n, l.direction) * 0.5 + 0.6);
                col += _RimColor.rgb * rim * 0.6;

                // kake-ami: crossing ink hatch lines in the shadow. The deeper the shadow, the more layers cross and the thicker they get:
                // layer 1 (angle), layer 2 (crossing it at 90 degrees) one step darker, layer 3 (45 degrees between) in the deepest part
                if (_HatchStrength > 0.001)
                {
                    float2 pix = i.positionCS.xy;
                    float a0 = radians(_HatchAngle);
                    half d1 = saturate((_HatchStart - litS) / _HatchGap);
                    half d2 = saturate((_HatchStart - _HatchGap - litS) / _HatchGap);
                    half d3 = saturate((_HatchStart - _HatchGap * 2.0 - litS) / _HatchGap);
                    half hatch = HatchLine(pix, a0, _HatchSpacing, d1);
                    hatch = max(hatch, HatchLine(pix, a0 + 1.5708, _HatchSpacing, d2));
                    hatch = max(hatch, HatchLine(pix, a0 + 0.7854, _HatchSpacing * 0.8, d3));
                    col = lerp(col, _HatchColor.rgb, hatch * _HatchStrength);
                }

                if (_Halftone > 0.001 && dark > 0.001)
                {
                    float2 cell = i.positionCS.xy / (_HalftoneSpacing * _ScreenParams.y / 1080.0);
                    float2 rot = float2(cell.x - cell.y, cell.x + cell.y) * 0.7071;
                    half d = length(frac(rot) - 0.5) * 2.0;
                    half r = dark * _HalftoneMax;
                    half dotMask = (1.0 - celLit) * (1.0 - smoothstep(r - 0.08, r + 0.08, d));
                    half3 dotCol = lerp(col * (1.0 - _HalftoneDepth), _HalftoneColor.rgb, _HalftoneInk);
                    col = lerp(col, dotCol, dotMask * _Halftone);
                }

                col += _EmissionColor.rgb;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // ---------------- outline: drawn by the "ToonOutline" Render Objects renderer feature AFTER all opaque bodies ----------------
        // so every body has already stamped the stencil and the outline never depends on which object Unity happened to draw first.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "ToonOutline" }
            Cull Front
            Stencil { Ref [_OutlineGroup] Comp NotEqual Pass Keep }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "ToonOutline.hlsl"
            OutlineVaryings vert(OutlineAttributes i) { return OutlineVert(i); }
            half4 frag(OutlineVaryings i) : SV_Target { return OutlineFrag(i); }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    Fallback "Universal Render Pipeline/Lit"
}
