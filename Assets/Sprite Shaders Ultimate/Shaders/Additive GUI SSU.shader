// Made with Amplify Shader Editor v1.9.9.12
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Sprite Shaders Ultimate/Additive GUI SSU"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0

        [Toggle( _ISTEXT_ON )] _IsText( "Is Text", Float ) = 0
        [Toggle( _ISTEXTMESHPRO_ON )] _IsTextMeshPro( "Is Text Mesh Pro", Float ) = 0
        _TMPThickness( "TMP: Thickness", Range( -0.99, 0 ) ) = -0.45
        _TMPSmoothness( "TMP: Smoothness", Float ) = 5
        [HideInInspector] _UIVertexColorAlwaysGammaSpace( "UIVertexColorAlwaysGammaSpace", Int ) = 0
        [Toggle( _VERTEXTINTFIRST_ON )] _VertexTintFirst( "Vertex Tint First", Float ) = 0
        [Toggle( _PIXELPERFECTSPACE_ON )] _PixelPerfectSpace( "Pixel Perfect Space", Float ) = 0
        [Toggle( _PIXELPERFECTUV_ON )] _PixelPerfectUV( "Pixel Perfect UV", Float ) = 0
        [Toggle( _SPRITESHEETFIX_ON )] _SpriteSheetFix( "Sprite Sheet Fix", Float ) = 0
        _SpriteSheetRect( "Sprite Sheet Rect", Vector ) = ( 0, 0, 1, 1 )
        [Toggle( _TILINGFIX_ON )] _TilingFix( "Tiling Fix", Float ) = 0
        [Toggle( _RESIZABLETEXTURE_ON )] _ResizableTexture( "Resizable Texture", Float ) = 0
        [Toggle( _BAKEDMATERIAL_ON )] _BakedMaterial( "Baked Material", Float ) = 0
        [KeywordEnum( UV,UV_Raw,Object,Object_Scaled,World,UI_Graphic,Screen )] _ShaderSpace( "Shader Space", Float ) = 0
        _PixelsPerUnit( "Pixels Per Unit", Float ) = 100
        _ScreenWidthUnits( "Screen Width Units", Float ) = 10
        _RectWidth( "Rect Width", Float ) = 100
        _RectHeight( "Rect Height", Float ) = 100
        _ShaderSpaceOffset( "Shader Space: Offset", Vector ) = ( 0, 0, 0, 0 )
        [Toggle( _SHADERSPACEPIXELATE_ON )] _ShaderSpacePixelate( "Shader Space: Pixelate", Float ) = 0
        _ShaderSpacePixelation( "Shader Space: Pixelation", Float ) = 16
        [KeywordEnum( None,Full,Mask,Dissolve,Spread )] _ShaderFading( "Shader Fading", Float ) = 0
        _FadingFade( "Fading: Fade", Range( 0, 1 ) ) = 1
        _FadingPosition( "Fading: Position", Vector ) = ( 0, 0, 0, 0 )
        _FadingWidth( "Fading: Width", Float ) = 0.3
        _FadingNoiseFactor( "Fading: Noise Factor", Float ) = 0.2
        _FadingNoiseScale( "Fading: Noise Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        _FadingMask( "Fading: Mask", 2D ) = "white" {}
        [Toggle( _TOGGLEUNSCALEDTIME_ON )] _ToggleUnscaledTime( "Toggle: Unscaled Time", Float ) = 0
        [Toggle( _TOGGLECUSTOMTIME_ON )] _ToggleCustomTime( "Toggle: Custom Time", Float ) = 0
        _TimeValue( "Time: Value", Float ) = 0
        [Toggle( _TOGGLETIMESPEED_ON )] _ToggleTimeSpeed( "Toggle: Time Speed", Float ) = 0
        _TimeSpeed( "Time: Speed", Float ) = 1
        [Toggle( _TOGGLETIMEFPS_ON )] _ToggleTimeFPS( "Toggle: Time FPS", Float ) = 0
        _TimeFPS( "Time: FPS", Float ) = 5
        [Toggle( _TOGGLETIMEFREQUENCY_ON )] _ToggleTimeFrequency( "Toggle: Time Frequency", Float ) = 0
        _TimeFrequency( "Time: Frequency", Float ) = 2
        _TimeRange( "Time: Range", Float ) = 0.5
        _UberNoiseTexture( "Uber Noise Texture", 2D ) = "white" {}
        [Toggle( _ENABLESTRONGTINT_ON )] _EnableStrongTint( "Enable Strong Tint", Float ) = 0
        _StrongTintFade( "Strong Tint: Fade", Range( 0, 1 ) ) = 1
        [HDR][NoAlpha] _StrongTintTint( "Strong Tint: Tint", Color ) = ( 1, 1, 1, 1 )
        [Toggle( _STRONGTINTCONTRASTTOGGLE_ON )] _StrongTintContrastToggle( "Strong Tint: Contrast Toggle", Float ) = 0
        _StrongTintContrast( "Strong Tint: Contrast", Float ) = 0
        [Toggle( _STRONGTINTMASKTOGGLE_ON )] _StrongTintMaskToggle( "Strong Tint: Mask Toggle", Float ) = 0
        _StrongTintMask( "Strong Tint: Mask", 2D ) = "white" {}
        [Toggle( _ENABLEADDCOLOR_ON )] _EnableAddColor( "Enable Add Color", Float ) = 0
        _AddColorFade( "Add Color: Fade", Range( 0, 1 ) ) = 1
        [HDR] _AddColorColor( "Add Color: Color", Color ) = ( 2.996078, 0, 0, 0 )
        [Toggle( _ADDCOLORCONTRASTTOGGLE_ON )] _AddColorContrastToggle( "Add Color: Contrast Toggle", Float ) = 0
        _AddColorContrast( "Add Color: Contrast", Float ) = 0.5
        [Toggle( _ADDCOLORMASKTOGGLE_ON )] _AddColorMaskToggle( "Add Color: Mask Toggle", Float ) = 0
        _AddColorMask( "Add Color: Mask", 2D ) = "white" {}
        [Toggle( _ENABLEALPHATINT_ON )] _EnableAlphaTint( "Enable Alpha Tint", Float ) = 0
        _AlphaTintFade( "Alpha Tint: Fade", Range( 0, 1 ) ) = 1
        [HDR] _AlphaTintColor( "Alpha Tint: Color", Color ) = ( 95.87451, 5.019608, 95.87451, 0 )
        _AlphaTintMinAlpha( "Alpha Tint: Min Alpha", Range( 0, 1 ) ) = 0.02
        [Toggle( _ENABLESHADOW_ON )] _EnableShadow( "Enable Shadow", Float ) = 0
        _ShadowFade( "Shadow: Fade", Range( 0, 1 ) ) = 1
        _ShadowOffset( "Shadow: Offset", Vector ) = ( 0.05, -0.05, 0, 0 )
        _ShadowColor( "Shadow: Color", Color ) = ( 0, 0, 0, 0 )
        [Toggle( _ENABLEBRIGHTNESS_ON )] _EnableBrightness( "Enable Brightness", Float ) = 0
        _Brightness( "Brightness", Float ) = 1
        [Toggle( _ENABLECONTRAST_ON )] _EnableContrast( "Enable Contrast", Float ) = 0
        _Contrast( "Contrast", Float ) = 1
        [Toggle( _ENABLESATURATION_ON )] _EnableSaturation( "Enable Saturation", Float ) = 0
        _Saturation( "Saturation", Float ) = 1
        [Toggle( _ENABLEHUE_ON )] _EnableHue( "Enable Hue", Float ) = 0
        _Hue( "Hue", Range( -1, 1 ) ) = 0
        [Toggle( _ENABLEGRADIENT_ON )] _EnableGradient( "Enable Gradient", Float ) = 0
        _GradientFade( "Gradient: Fade", Range( 0, 1 ) ) = 1
        _GradientContrast( "Gradient: Contrast", Float ) = 0.5
        _GradientRotation( "Gradient: Rotation", Range( 0, 360 ) ) = 0
        _GradientWidth( "Gradient: Width", Float ) = 1.5
        _GradientOffset( "Gradient: Offset", Float ) = 0
        [HDR][Gamma] _GradientFromColor( "Gradient: From Color", Color ) = ( 0, 0.1666665, 1, 1 )
        [HDR][Gamma] _GradientToColor( "Gradient: To Color", Color ) = ( 1, 0, 0, 1 )
        [Toggle( _GRADIENTUSESHADERSPACE_ON )] _GradientUseShaderSpace( "Gradient: Use Shader Space", Float ) = 0
        [Toggle( _GRADIENTMIRROR_ON )] _GradientMirror( "Gradient: Mirror", Float ) = 0
        [Toggle( _GRADIENTBOOSTSATURATION_ON )] _GradientBoostSaturation( "Gradient: Boost Saturation", Float ) = 0
        _GradientSaturationBoost( "Gradient: Saturation Boost", Range( 0, 1 ) ) = 0.5
        [Toggle( _ENABLERECOLORRGB_ON )] _EnableRecolorRGB( "Enable Recolor RGB", Float ) = 0
        _RecolorRGBFade( "Recolor RGB: Fade", Range( 0, 1 ) ) = 1
        [HDR] _RecolorRGBRedTint( "Recolor RGB: Red Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBGreenTint( "Recolor RGB: Green Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBBlueTint( "Recolor RGB: Blue Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [Toggle( _RECOLORRGBTEXTURETOGGLE_ON )] _RecolorRGBTextureToggle( "Recolor RGB: Texture Toggle", Float ) = 0
        _RecolorRGBTexture( "Recolor RGB: Texture", 2D ) = "white" {}
        [Toggle( _ENABLERECOLORRGBYCP_ON )] _EnableRecolorRGBYCP( "Enable Recolor RGBYCP", Float ) = 0
        _RecolorRGBYCPFade( "Recolor RGBYCP: Fade", Range( 0, 1 ) ) = 1
        [HDR] _RecolorRGBYCPRedTint( "Recolor RGBYCP: Red Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBYCPYellowTint( "Recolor RGBYCP: Yellow Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBYCPGreenTint( "Recolor RGBYCP: Green Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBYCPCyanTint( "Recolor RGBYCP: Cyan Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBYCPBlueTint( "Recolor RGBYCP: Blue Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [HDR] _RecolorRGBYCPPurpleTint( "Recolor RGBYCP: Purple Tint", Color ) = ( 1, 1, 1, 0.5019608 )
        [Toggle( _RECOLORRGBYCPTEXTURETOGGLE_ON )] _RecolorRGBYCPTextureToggle( "Recolor RGBYCP: Texture Toggle", Float ) = 0
        _RecolorRGBYCPTexture( "Recolor RGBYCP: Texture", 2D ) = "white" {}
        [Toggle( _ENABLEINNEROUTLINE_ON )] _EnableInnerOutline( "Enable Inner Outline", Float ) = 0
        _InnerOutlineFade( "Inner Outline: Fade", Range( 0, 1 ) ) = 1
        [HDR] _InnerOutlineColor( "Inner Outline: Color", Color ) = ( 11.98431, 1.254902, 1.254902, 1 )
        _InnerOutlineWidth( "Inner Outline: Width", Float ) = 0.02
        [Toggle( _INNEROUTLINEDISTORTIONTOGGLE_ON )] _InnerOutlineDistortionToggle( "Inner Outline: Distortion Toggle", Float ) = 0
        _InnerOutlineDistortionIntensity( "Inner Outline: Distortion Intensity", Vector ) = ( 0.01, 0.01, 0, 0 )
        _InnerOutlineNoiseScale( "Inner Outline: Noise Scale", Vector ) = ( 4, 4, 0, 0 )
        _InnerOutlineNoiseSpeed( "Inner Outline: Noise Speed", Vector ) = ( 0, 0.1, 0, 0 )
        [Toggle( _INNEROUTLINETEXTURETOGGLE_ON )] _InnerOutlineTextureToggle( "Inner Outline: Texture Toggle", Float ) = 0
        _InnerOutlineTintTexture( "Inner Outline: Tint Texture", 2D ) = "white" {}
        _InnerOutlineTextureSpeed( "Inner Outline: Texture Speed", Vector ) = ( 0.5, 0, 0, 0 )
        [Toggle( _INNEROUTLINEOUTLINEONLYTOGGLE_ON )] _InnerOutlineOutlineOnlyToggle( "Inner Outline: Outline Only Toggle", Float ) = 0
        [Toggle( _ENABLEOUTEROUTLINE_ON )] _EnableOuterOutline( "Enable Outer Outline", Float ) = 0
        _OuterOutlineFade( "Outer Outline: Fade", Range( 0, 1 ) ) = 1
        [HDR] _OuterOutlineColor( "Outer Outline: Color", Color ) = ( 0, 0, 0, 1 )
        _OuterOutlineWidth( "Outer Outline: Width", Float ) = 0.04
        [Toggle( _OUTEROUTLINEDISTORTIONTOGGLE_ON )] _OuterOutlineDistortionToggle( "Outer Outline: Distortion Toggle", Float ) = 0
        _OuterOutlineDistortionIntensity( "Outer Outline: Distortion Intensity", Vector ) = ( 0.01, 0.01, 0, 0 )
        _OuterOutlineNoiseScale( "Outer Outline: Noise Scale", Vector ) = ( 4, 4, 0, 0 )
        _OuterOutlineNoiseSpeed( "Outer Outline: Noise Speed", Vector ) = ( 0, 0.1, 0, 0 )
        [Toggle( _OUTEROUTLINETEXTURETOGGLE_ON )] _OuterOutlineTextureToggle( "Outer Outline: Texture Toggle", Float ) = 0
        _OuterOutlineTintTexture( "Outer Outline: Tint Texture", 2D ) = "white" {}
        _OuterOutlineTextureSpeed( "Outer Outline: Texture Speed", Vector ) = ( 0.5, 0, 0, 0 )
        [Toggle( _OUTEROUTLINEOUTLINEONLYTOGGLE_ON )] _OuterOutlineOutlineOnlyToggle( "Outer Outline: Outline Only Toggle", Float ) = 0
        [Toggle( _ENABLEPIXELOUTLINE_ON )] _EnablePixelOutline( "Enable Pixel Outline", Float ) = 0
        _PixelOutlineFade( "Pixel Outline: Fade", Range( 0, 1 ) ) = 1
        [HDR] _PixelOutlineColor( "Pixel Outline: Color", Color ) = ( 0, 0, 0, 1 )
        _PixelOutlineWidth( "Pixel Outline: Width", Float ) = 1
        _PixelOutlineAlphaLimit( "Pixel Outline: Alpha Limit", Range( 0, 1 ) ) = 0.5
        [Toggle( _PIXELOUTLINETEXTURETOGGLE_ON )] _PixelOutlineTextureToggle( "Pixel Outline: Texture Toggle", Float ) = 0
        _PixelOutlineTintTexture( "Pixel Outline: Tint Texture", 2D ) = "white" {}
        _PixelOutlineTextureSpeed( "Pixel Outline: Texture Speed", Vector ) = ( 0.5, 0, 0, 0 )
        [Toggle( _PIXELOUTLINEOUTLINEONLYTOGGLE_ON )] _PixelOutlineOutlineOnlyToggle( "Pixel Outline: Outline Only Toggle", Float ) = 0
        [Toggle( _ENABLEADDHUE_ON )] _EnableAddHue( "Enable Add Hue", Float ) = 0
        _AddHueFade( "Add Hue: Fade", Range( 0, 1 ) ) = 1
        _AddHueSpeed( "Add Hue: Speed", Float ) = 1
        _AddHueBrightness( "Add Hue: Brightness", Float ) = 2
        _AddHueSaturation( "Add Hue: Saturation", Range( 0, 1 ) ) = 1
        _AddHueContrast( "Add Hue: Contrast", Float ) = 0.5
        [Toggle( _ADDHUEMASKTOGGLE_ON )] _AddHueMaskToggle( "Add Hue: Mask Toggle", Float ) = 0
        _AddHueMask( "Add Hue: Mask", 2D ) = "white" {}
        [Toggle( _ENABLEPINGPONGGLOW_ON )] _EnablePingPongGlow( "Enable Ping-Pong Glow", Float ) = 0
        _PingPongGlowFade( "Ping-Pong Glow: Fade", Range( 0, 1 ) ) = 1
        [HDR] _PingPongGlowFrom( "Ping-Pong Glow: From", Color ) = ( 5.992157, 0.1882353, 0.1882353, 0 )
        [HDR] _PingPongGlowTo( "Ping-Pong Glow: To", Color ) = ( 0.1882353, 0.1882353, 5.992157, 0 )
        _PingPongGlowFrequency( "Ping-Pong Glow: Frequency", Float ) = 3
        _PingPongGlowContrast( "Ping-Pong Glow: Contrast", Float ) = 1
        [Toggle( _ENABLESHIFTHUE_ON )] _EnableShiftHue( "Enable Shift Hue", Float ) = 0
        _ShiftHueSpeed( "Shift Hue: Speed", Float ) = 0.5
        [Toggle( _ENABLEINKSPREAD_ON )] _EnableInkSpread( "Enable Ink Spread", Float ) = 0
        _InkSpreadFade( "Ink Spread: Fade", Range( 0, 1 ) ) = 1
        [HDR] _InkSpreadColor( "Ink Spread: Color", Color ) = ( 8.47419, 5.013525, 0.08873497, 0 )
        _InkSpreadContrast( "Ink Spread: Contrast", Float ) = 2
        _InkSpreadDistance( "Ink Spread: Distance", Float ) = 3
        _InkSpreadPosition( "Ink Spread: Position", Vector ) = ( 0.5, -1, 0, 0 )
        _InkSpreadWidth( "Ink Spread: Width", Float ) = 0.2
        _InkSpreadNoiseScale( "Ink Spread: Noise Scale", Vector ) = ( 0.4, 0.4, 0, 0 )
        _InkSpreadNoiseFactor( "Ink Spread: Noise Factor", Float ) = 0.5
        [Toggle( _ENABLEBLACKTINT_ON )] _EnableBlackTint( "Enable Black Tint", Float ) = 0
        _BlackTintFade( "Black Tint: Fade", Range( 0, 1 ) ) = 1
        [HDR] _BlackTintColor( "Black Tint: Color", Color ) = ( 0, 0, 1, 0 )
        _BlackTintPower( "Black Tint: Power", Float ) = 4
        [Toggle( _ENABLESINEGLOW_ON )] _EnableSineGlow( "Enable Sine Glow", Float ) = 0
        _SineGlowFade( "Sine Glow: Fade", Range( 0, 1 ) ) = 1
        [HDR] _SineGlowColor( "Sine Glow: Color", Color ) = ( 0, 2.007843, 2.996078, 0 )
        _SineGlowContrast( "Sine Glow: Contrast", Float ) = 1
        _SineGlowFrequency( "Sine Glow: Frequency", Float ) = 4
        _SineGlowMin( "Sine Glow: Min", Float ) = 0
        _SineGlowMax( "Sine Glow: Max", Float ) = 1
        [Toggle( _SINEGLOWMASKTOGGLE_ON )] _SineGlowMaskToggle( "Sine Glow: Mask Toggle", Float ) = 0
        _SineGlowMask( "Sine Glow: Mask", 2D ) = "white" {}
        [Toggle( _ENABLESPLITTONING_ON )] _EnableSplitToning( "Enable Split Toning", Float ) = 0
        _SplitToningFade( "Split Toning: Fade", Range( 0, 1 ) ) = 1
        [HDR] _SplitToningHighlightsColor( "Split Toning: Highlights Color", Color ) = ( 1, 0.1, 0.1, 0 )
        [HDR] _SplitToningShadowsColor( "Split Toning: Shadows Color", Color ) = ( 0.1, 0.4000002, 1, 0 )
        _SplitToningContrast( "Split Toning: Contrast", Float ) = 1
        _SplitToningBalance( "Split Toning: Balance", Float ) = 1
        _SplitToningShift( "Split Toning: Shift", Range( -1, 1 ) ) = 0
        [Toggle( _ENABLECOLORREPLACE_ON )] _EnableColorReplace( "Enable Color Replace", Float ) = 0
        _ColorReplaceFade( "Color Replace: Fade", Range( 0, 1 ) ) = 1
        _ColorReplaceFromColor( "Color Replace: From Color", Color ) = ( 0, 0, 0, 0 )
        [HDR] _ColorReplaceToColor( "Color Replace: To Color", Color ) = ( 0, 0, 0.2, 0 )
        _ColorReplaceRange( "Color Replace: Range", Float ) = 0.05
        _ColorReplaceSmoothness( "Color Replace: Smoothness", Float ) = 0.1
        _ColorReplaceContrast( "Color Replace: Contrast", Float ) = 1
        [Toggle( _ENABLENEGATIVE_ON )] _EnableNegative( "Enable Negative", Float ) = 0
        _NegativeFade( "Negative: Fade", Range( 0, 1 ) ) = 1
        [Toggle( _ENABLEHOLOGRAM_ON )] _EnableHologram( "Enable Hologram", Float ) = 0
        _HologramFade( "Hologram: Fade", Range( 0, 1 ) ) = 1
        [HDR] _HologramTint( "Hologram: Tint", Color ) = ( 0.3137255, 1.662745, 2.996078, 1 )
        _HologramContrast( "Hologram: Contrast", Float ) = 1
        _HologramLineFrequency( "Hologram: Line Frequency", Float ) = 500
        _HologramLineGap( "Hologram: Line Gap", Range( 0, 5 ) ) = 3
        _HologramLineSpeed( "Hologram: Line Speed", Float ) = 0.01
        _HologramMinAlpha( "Hologram: Min Alpha", Range( 0, 1 ) ) = 0.2
        _HologramDistortionOffset( "Hologram: Distortion Offset", Float ) = 0.5
        _HologramDistortionSpeed( "Hologram: Distortion Speed", Float ) = 2
        _HologramDistortionDensity( "Hologram: Distortion Density", Float ) = 0.5
        _HologramDistortionScale( "Hologram: Distortion Scale", Float ) = 10
        [Toggle( _ENABLEGLITCH_ON )] _EnableGlitch( "Enable Glitch", Float ) = 0
        _GlitchFade( "Glitch: Fade", Range( 0, 1 ) ) = 1
        _GlitchMaskMin( "Glitch: Mask Min", Range( 0, 1 ) ) = 0.4
        _GlitchMaskScale( "Glitch: Mask Scale", Vector ) = ( 0, 0.2, 0, 0 )
        _GlitchMaskSpeed( "Glitch: Mask Speed", Vector ) = ( 0, 4, 0, 0 )
        _GlitchHueSpeed( "Glitch: Hue Speed", Float ) = 1
        _GlitchBrightness( "Glitch: Brightness", Float ) = 4
        _GlitchNoiseScale( "Glitch: Noise Scale", Vector ) = ( 0, 3, 0, 0 )
        _GlitchNoiseSpeed( "Glitch: Noise Speed", Vector ) = ( 0, 1, 0, 0 )
        _GlitchDistortion( "Glitch: Distortion", Vector ) = ( 0.1, 0, 0, 0 )
        _GlitchDistortionScale( "Glitch: Distortion Scale", Vector ) = ( 0, 3, 0, 0 )
        _GlitchDistortionSpeed( "Glitch: Distortion Speed", Vector ) = ( 0, 1, 0, 0 )
        [Toggle( _ENABLEFROZEN_ON )] _EnableFrozen( "Enable Frozen", Float ) = 0
        _FrozenFade( "Frozen: Fade", Range( 0, 1 ) ) = 1
        [HDR] _FrozenTint( "Frozen: Tint", Color ) = ( 1.819608, 4.611765, 5.992157, 0 )
        _FrozenContrast( "Frozen: Contrast", Float ) = 2
        [HDR] _FrozenSnowColor( "Frozen: Snow Color", Color ) = ( 1.123529, 1.373203, 1.498039, 0 )
        _FrozenSnowContrast( "Frozen: Snow Contrast", Float ) = 1
        _FrozenSnowDensity( "Frozen: Snow Density", Range( 0, 1 ) ) = 0.25
        _FrozenSnowScale( "Frozen: Snow Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        [HDR] _FrozenHighlightColor( "Frozen: Highlight Color", Color ) = ( 1.797647, 4.604501, 5.992157, 1 )
        _FrozenHighlightContrast( "Frozen: Highlight Contrast", Float ) = 2
        _FrozenHighlightDensity( "Frozen: Highlight Density", Range( 0, 1 ) ) = 1
        _FrozenHighlightSpeed( "Frozen: Highlight Speed", Vector ) = ( 0.1, 0.1, 0, 0 )
        _FrozenHighlightScale( "Frozen: Highlight Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        _FrozenHighlightDistortion( "Frozen: Highlight Distortion", Vector ) = ( 0.5, 0.5, 0, 0 )
        _FrozenHighlightDistortionSpeed( "Frozen: Highlight Distortion Speed", Vector ) = ( -0.05, -0.05, 0, 0 )
        _FrozenHighlightDistortionScale( "Frozen: Highlight Distortion Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        [Toggle( _ENABLERAINBOW_ON )] _EnableRainbow( "Enable Rainbow", Float ) = 0
        _RainbowFade( "Rainbow: Fade", Range( 0, 1 ) ) = 1
        _RainbowBrightness( "Rainbow: Brightness", Float ) = 2
        _RainbowSaturation( "Rainbow: Saturation", Range( 0, 1 ) ) = 1
        _RainbowContrast( "Rainbow: Contrast", Float ) = 1
        _RainbowSpeed( "Rainbow: Speed", Float ) = 1
        _RainbowDensity( "Rainbow: Density", Float ) = 0.5
        _RainbowCenter( "Rainbow: Center", Vector ) = ( 0, 0, 0, 0 )
        _RainbowNoiseScale( "Rainbow: Noise Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        _RainbowNoiseFactor( "Rainbow: Noise Factor", Float ) = 0.2
        [Toggle( _ENABLECAMOUFLAGE_ON )] _EnableCamouflage( "Enable Camouflage", Float ) = 0
        _CamouflageFade( "Camouflage: Fade", Range( 0, 1 ) ) = 1
        _CamouflageBaseColor( "Camouflage: Base Color", Color ) = ( 0.7450981, 0.7254902, 0.5686275, 0 )
        _CamouflageContrast( "Camouflage: Contrast", Float ) = 1
        _CamouflageColorA( "Camouflage: Color A", Color ) = ( 0.627451, 0.5882353, 0.4313726, 0 )
        _CamouflageDensityA( "Camouflage: Density A", Range( 0, 1 ) ) = 0.4
        _CamouflageSmoothnessA( "Camouflage: Smoothness A", Range( 0, 1 ) ) = 0.2
        _CamouflageNoiseScaleA( "Camouflage: Noise Scale A", Vector ) = ( 0.25, 0.25, 0, 0 )
        _CamouflageColorB( "Camouflage: Color B", Color ) = ( 0.4705882, 0.4313726, 0.3137255, 0 )
        _CamouflageDensityB( "Camouflage: Density B", Range( 0, 1 ) ) = 0.4
        _CamouflageSmoothnessB( "Camouflage: Smoothness B", Range( 0, 1 ) ) = 0.2
        _CamouflageNoiseScaleB( "Camouflage: Noise Scale B", Vector ) = ( 0.25, 0.25, 0, 0 )
        [Toggle( _CAMOUFLAGEANIMATIONTOGGLE_ON )] _CamouflageAnimationToggle( "Camouflage: Animation Toggle", Float ) = 0
        _CamouflageDistortionSpeed( "Camouflage: Distortion Speed", Vector ) = ( 0.1, 0.1, 0, 0 )
        _CamouflageDistortionIntensity( "Camouflage: Distortion Intensity", Vector ) = ( 0.1, 0.1, 0, 0 )
        _CamouflageDistortionScale( "Camouflage: Distortion Scale", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLEMETAL_ON )] _EnableMetal( "Enable Metal", Float ) = 0
        _MetalFade( "Metal: Fade", Range( 0, 1 ) ) = 1
        [HDR] _MetalColor( "Metal: Color", Color ) = ( 5.992157, 3.639216, 0.3137255, 1 )
        _MetalContrast( "Metal: Contrast", Float ) = 2
        [HDR] _MetalHighlightColor( "Metal: Highlight Color", Color ) = ( 5.992157, 3.796078, 0.6588235, 1 )
        _MetalHighlightDensity( "Metal: Highlight Density", Range( 0, 1 ) ) = 1
        _MetalHighlightContrast( "Metal: Highlight Contrast", Float ) = 2
        _MetalNoiseScale( "Metal: Noise Scale", Vector ) = ( 0.25, 0.25, 0, 0 )
        _MetalNoiseSpeed( "Metal: Noise Speed", Vector ) = ( 0.05, 0.05, 0, 0 )
        _MetalNoiseDistortionScale( "Metal: Noise Distortion Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        _MetalNoiseDistortionSpeed( "Metal: Noise Distortion Speed", Vector ) = ( -0.05, -0.05, 0, 0 )
        _MetalNoiseDistortion( "Metal: Noise Distortion", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _METALMASKTOGGLE_ON )] _MetalMaskToggle( "Metal: Mask Toggle", Float ) = 0
        [NoScaleOffset] _MetalMask( "Metal: Mask", 2D ) = "white" {}
        [Toggle( _ENABLESHINE_ON )] _EnableShine( "Enable Shine", Float ) = 0
        _ShineFade( "Shine: Fade", Range( 0, 1 ) ) = 1
        [HDR] _ShineColor( "Shine: Color", Color ) = ( 11.98431, 11.98431, 11.98431, 0 )
        _ShineSaturation( "Shine: Saturation", Range( 0, 1 ) ) = 0.5
        _ShineContrast( "Shine: Contrast", Float ) = 2
        _ShineWidth( "Shine: Width", Float ) = 0.1
        _ShineSpeed( "Shine: Speed", Float ) = 5
        _ShineRotation( "Shine: Rotation", Range( 0, 360 ) ) = 30
        _ShineSmooth( "Shine: Smoothness", Float ) = 1
        _ShineFrequency( "Shine: Frequency", Float ) = 0.3
        [Toggle( _SHINEMASKTOGGLE_ON )] _ShineMaskToggle( "Shine: Mask Toggle", Float ) = 0
        [NoScaleOffset] _ShineMask( "Shine: Mask", 2D ) = "white" {}
        [Toggle( _ENABLEBURN_ON )] _EnableBurn( "Enable Burn", Float ) = 0
        _BurnFade( "Burn: Fade", Range( 0, 1 ) ) = 1
        _BurnPosition( "Burn: Position", Vector ) = ( 0, 5, 0, 0 )
        _BurnRadius( "Burn: Radius", Float ) = 5
        [HDR] _BurnEdgeColor( "Burn: Edge Color", Color ) = ( 11.98431, 1.129412, 0.1254902, 0 )
        _BurnWidth( "Burn: Width", Float ) = 0.1
        _BurnEdgeNoiseScale( "Burn: Edge Noise Scale", Vector ) = ( 0.3, 0.3, 0, 0 )
        _BurnEdgeNoiseFactor( "Burn: Edge Noise Factor", Float ) = 0.5
        [HDR] _BurnInsideColor( "Burn: Inside Color", Color ) = ( 0.75, 0.5625, 0.525, 0 )
        _BurnInsideContrast( "Burn: Inside Contrast", Float ) = 2
        [HDR] _BurnInsideNoiseColor( "Burn: Inside Noise Color", Color ) = ( 3084.047, 257.0039, 0, 0 )
        _BurnInsideNoiseFactor( "Burn: Inside Noise Factor", Float ) = 0.2
        _BurnInsideNoiseScale( "Burn: Inside Noise Scale", Vector ) = ( 0.5, 0.5, 0, 0 )
        _BurnSwirlFactor( "Burn: Swirl Factor", Float ) = 1
        _BurnSwirlNoiseScale( "Burn: Swirl Noise Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        [Toggle( _ENABLEPOISON_ON )] _EnablePoison( "Enable Poison", Float ) = 0
        _PoisonFade( "Poison: Fade", Range( 0, 1 ) ) = 1
        [HDR] _PoisonColor( "Poison: Color", Color ) = ( 0.3137255, 2.996078, 0.3137255, 0 )
        _PoisonDensity( "Poison: Density", Float ) = 3
        _PoisonRecolorFactor( "Poison: Recolor Factor", Range( 0, 1 ) ) = 0.5
        _PoisonShiftSpeed( "Poison: Shift Speed", Float ) = 0.2
        _PoisonNoiseBrightness( "Poison: Noise Brightness", Float ) = 2
        _PoisonNoiseScale( "Poison: Noise Scale", Vector ) = ( 0.2, 0.2, 0, 0 )
        _PoisonNoiseSpeed( "Poison: Noise Speed", Vector ) = ( 0, -0.2, 0, 0 )
        [Toggle( _ENABLEENCHANTED_ON )] _EnableEnchanted( "Enable Enchanted", Float ) = 0
        _EnchantedFade( "Enchanted: Fade", Range( 0, 1 ) ) = 1
        _EnchantedSpeed( "Enchanted: Speed", Vector ) = ( 0, 1, 0, 0 )
        _EnchantedScale( "Enchanted: Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        _EnchantedBrightness( "Enchanted: Brightness", Float ) = 1
        _EnchantedContrast( "Enchanted: Contrast", Float ) = 0.5
        _EnchantedReduce( "Enchanted: Reduce", Range( 0, 2 ) ) = 0
        [Toggle( _ENCHANTEDRAINBOWTOGGLE_ON )] _EnchantedRainbowToggle( "Enchanted: Rainbow Toggle", Float ) = 0
        _EnchantedRainbowSpeed( "Enchanted: Rainbow Speed", Float ) = 0.5
        _EnchantedRainbowDensity( "Enchanted: Rainbow Density", Float ) = 0.5
        _EnchantedRainbowSaturation( "Enchanted: Rainbow Saturation", Float ) = 0.8
        [HDR] _EnchantedLowColor( "Enchanted: Low Color", Color ) = ( 2.996078, 0, 0, 0 )
        [HDR] _EnchantedHighColor( "Enchanted: High Color", Color ) = ( 0, 0.7098798, 4.237095, 0 )
        [Toggle( _ENCHANTEDLERPTOGGLE_ON )] _EnchantedLerpToggle( "Enchanted: Lerp Toggle", Float ) = 0
        [Toggle( _ENABLESHIFTING_ON )] _EnableShifting( "Enable Shifting", Float ) = 0
        _ShiftingFade( "Shifting: Fade", Range( 0, 1 ) ) = 1
        _ShiftingSpeed( "Shifting: Speed", Float ) = 0.5
        _ShiftingDensity( "Shifting: Density", Float ) = 1.5
        _ShiftingBrightness( "Shifting: Brightness", Float ) = 1
        _ShiftingContrast( "Shifting: Contrast", Float ) = 0.5
        [Toggle( _SHIFTINGRAINBOWTOGGLE_ON )] _ShiftingRainbowToggle( "Shifting: Rainbow Toggle", Float ) = 0
        _ShiftingSaturation( "Shifting: Saturation", Float ) = 0.8
        [HDR] _ShiftingColorA( "Shifting: Color A", Color ) = ( 1.498039, 0, 0, 0 )
        [HDR] _ShiftingColorB( "Shifting: Color B", Color ) = ( 1.498039, 0.7490196, 0, 0 )
        [Toggle( _ENABLETEXTURELAYER1_ON )] _EnableTextureLayer1( "Enable Texture Layer 1", Float ) = 0
        _TextureLayer1Fade( "Texture Layer 1: Fade", Range( 0, 1 ) ) = 1
        _TextureLayer1Texture( "Texture Layer 1: Texture", 2D ) = "white" {}
        [HDR] _TextureLayer1Color( "Texture Layer 1: Color", Color ) = ( 0.4494117, 1.298301, 2.996079, 1 )
        _TextureLayer1Scale( "Texture Layer 1: Scale", Vector ) = ( 1, 1, 0, 0 )
        _TextureLayer1Offset( "Texture Layer 1: Offset", Vector ) = ( 0, 0, 0, 0 )
        [Toggle( _TEXTURELAYER1CONTRASTTOGGLE_ON )] _TextureLayer1ContrastToggle( "Texture Layer 1: Contrast Toggle", Float ) = 0
        _TextureLayer1Contrast( "Texture Layer 1: Contrast", Float ) = 1
        [Toggle( _TEXTURELAYER1SCROLLTOGGLE_ON )] _TextureLayer1ScrollToggle( "Texture Layer 1: Scroll Toggle", Float ) = 0
        _TextureLayer1ScrollSpeed( "Texture Layer 1: Scroll Speed", Vector ) = ( 0, 1, 0, 0 )
        [Toggle( _TEXTURELAYER1SHEETTOGGLE_ON )] _TextureLayer1SheetToggle( "Texture Layer 1: Sheet Toggle", Float ) = 1
        _TextureLayer1Columns( "Texture Layer 1: Columns", Int ) = 3
        _TextureLayer1Rows( "Texture Layer 1: Rows", Int ) = 3
        _TextureLayer1Speed( "Texture Layer 1: Speed", Float ) = 20
        _TextureLayer1StartFrame( "Texture Layer 1: Start Frame", Int ) = 0
        _TextureLayer1EdgeClip( "Texture Layer 1: Edge Clip", Range( 0, 1 ) ) = 0.005
        [Toggle( _ENABLETEXTURELAYER2_ON )] _EnableTextureLayer2( "Enable Texture Layer 2", Float ) = 0
        _TextureLayer2Fade( "Texture Layer 2: Fade", Range( 0, 1 ) ) = 1
        _TextureLayer2Texture( "Texture Layer 2: Texture", 2D ) = "white" {}
        [HDR] _TextureLayer2Color( "Texture Layer 2: Color", Color ) = ( 0.4494117, 1.298301, 2.996079, 1 )
        _TextureLayer2Scale( "Texture Layer 2: Scale", Vector ) = ( 1, 1, 0, 0 )
        _TextureLayer2Offset( "Texture Layer 2: Offset", Vector ) = ( 0, 0, 0, 0 )
        [Toggle( _TEXTURELAYER2CONTRASTTOGGLE_ON )] _TextureLayer2ContrastToggle( "Texture Layer 2: Contrast Toggle", Float ) = 0
        _TextureLayer2Contrast( "Texture Layer 2: Contrast", Float ) = 1
        [Toggle( _TEXTURELAYER2SCROLLTOGGLE_ON )] _TextureLayer2ScrollToggle( "Texture Layer 2: Scroll Toggle", Float ) = 0
        _TextureLayer2ScrollSpeed( "Texture Layer 2: Scroll Speed", Vector ) = ( 0, 1, 0, 0 )
        [Toggle( _TEXTURELAYER2SHEETTOGGLE_ON )] _TextureLayer2SheetToggle( "Texture Layer 2: Sheet Toggle", Float ) = 1
        _TextureLayer2Columns( "Texture Layer 2: Columns", Int ) = 3
        _TextureLayer2Rows( "Texture Layer 2: Rows", Int ) = 3
        _TextureLayer2Speed( "Texture Layer 2: Speed", Float ) = 20
        _TextureLayer2StartFrame( "Texture Layer 2: Start Frame", Int ) = 0
        _TextureLayer2EdgeClip( "Texture Layer 2: Edge Clip", Range( 0, 1 ) ) = 0.005
        [Toggle( _ENABLEFULLALPHADISSOLVE_ON )] _EnableFullAlphaDissolve( "Enable Full Alpha Dissolve", Float ) = 0
        _FullAlphaDissolveFade( "Full Alpha Dissolve: Fade", Range( 0, 1 ) ) = 0.5
        _FullAlphaDissolveWidth( "Full Alpha Dissolve: Width", Float ) = 0.5
        _FullAlphaDissolveNoiseScale( "Full Alpha Dissolve: Noise Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        [Toggle( _ENABLEFULLGLOWDISSOLVE_ON )] _EnableFullGlowDissolve( "Enable Full Glow Dissolve", Float ) = 0
        _FullGlowDissolveFade( "Full Glow Dissolve: Fade", Range( 0, 1 ) ) = 0.5
        _FullGlowDissolveWidth( "Full Glow Dissolve: Width", Float ) = 0.5
        [HDR] _FullGlowDissolveEdgeColor( "Full Glow Dissolve: Edge Color", Color ) = ( 11.98431, 0.627451, 0.627451, 0 )
        _FullGlowDissolveNoiseScale( "Full Glow Dissolve: Noise Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        [Toggle( _ENABLESOURCEALPHADISSOLVE_ON )] _EnableSourceAlphaDissolve( "Enable Source Alpha Dissolve", Float ) = 0
        _SourceAlphaDissolveFade( "Source Alpha Dissolve: Fade", Float ) = 1
        _SourceAlphaDissolvePosition( "Source Alpha Dissolve: Position", Vector ) = ( 0, 0, 0, 0 )
        _SourceAlphaDissolveWidth( "Source Alpha Dissolve: Width", Float ) = 0.2
        _SourceAlphaDissolveNoiseScale( "Source Alpha Dissolve: Noise Scale", Vector ) = ( 0.3, 0.3, 0, 0 )
        _SourceAlphaDissolveNoiseFactor( "Source Alpha Dissolve: Noise Factor", Float ) = 0.2
        [Toggle] _SourceAlphaDissolveInvert( "Source Alpha Dissolve: Invert", Float ) = 0
        [Toggle( _ENABLESOURCEGLOWDISSOLVE_ON )] _EnableSourceGlowDissolve( "Enable Source Glow Dissolve", Float ) = 0
        _SourceGlowDissolveFade( "Source Glow Dissolve: Fade", Float ) = 1
        _SourceGlowDissolvePosition( "Source Glow Dissolve: Position", Vector ) = ( 0, 0, 0, 0 )
        _SourceGlowDissolveWidth( "Source Glow Dissolve: Width", Float ) = 0.1
        [HDR] _SourceGlowDissolveEdgeColor( "Source Glow Dissolve: Edge Color", Color ) = ( 11.98431, 0.627451, 0.627451, 0 )
        _SourceGlowDissolveNoiseScale( "Source Glow Dissolve: Noise Scale", Vector ) = ( 0.3, 0.3, 0, 0 )
        _SourceGlowDissolveNoiseFactor( "Source Glow Dissolve: Noise Factor", Float ) = 0.2
        [Toggle] _SourceGlowDissolveInvert( "Source Glow Dissolve: Invert", Float ) = 0
        [Toggle( _ENABLEHALFTONE_ON )] _EnableHalftone( "Enable Halftone", Float ) = 0
        _HalftoneFade( "Halftone: Fade", Float ) = 1
        _HalftonePosition( "Halftone: Position", Vector ) = ( 0, 0, 0, 0 )
        _HalftoneTiling( "Halftone: Tiling", Float ) = 4
        _HalftoneFadeWidth( "Halftone: Width", Float ) = 1.5
        [Toggle] _HalftoneInvert( "Halftone: Invert", Float ) = 0
        [Toggle( _ENABLEDIRECTIONALALPHAFADE_ON )] _EnableDirectionalAlphaFade( "Enable Directional Alpha Fade", Float ) = 0
        _DirectionalAlphaFadeFade( "Directional Alpha Fade: Fade", Float ) = 0
        _DirectionalAlphaFadeRotation( "Directional Alpha Fade: Rotation", Range( 0, 360 ) ) = 0
        _DirectionalAlphaFadeWidth( "Directional Alpha Fade: Width", Float ) = 0.2
        _DirectionalAlphaFadeNoiseScale( "Directional Alpha Fade: Noise Scale", Vector ) = ( 0.3, 0.3, 0, 0 )
        _DirectionalAlphaFadeNoiseFactor( "Directional Alpha Fade: Noise Factor", Float ) = 0.2
        [Toggle] _DirectionalAlphaFadeInvert( "Directional Alpha Fade: Invert", Float ) = 0
        [Toggle( _ENABLEDIRECTIONALGLOWFADE_ON )] _EnableDirectionalGlowFade( "Enable Directional Glow Fade", Float ) = 0
        _DirectionalGlowFadeFade( "Directional Glow Fade: Fade", Float ) = 0
        _DirectionalGlowFadeRotation( "Directional Glow Fade: Rotation", Range( 0, 360 ) ) = 0
        [HDR] _DirectionalGlowFadeEdgeColor( "Directional Glow Fade: Edge Color", Color ) = ( 11.98431, 0.6901961, 0.6901961, 0 )
        _DirectionalGlowFadeWidth( "Directional Glow Fade: Width", Float ) = 0.1
        _DirectionalGlowFadeNoiseScale( "Directional Glow Fade: Noise Scale", Vector ) = ( 0.4, 0.4, 0, 0 )
        _DirectionalGlowFadeNoiseFactor( "Directional Glow Fade: Noise Factor", Float ) = 0.2
        [Toggle] _DirectionalGlowFadeInvert( "Directional Glow Fade: Invert", Float ) = 0
        [Toggle( _ENABLEDIRECTIONALDISTORTION_ON )] _EnableDirectionalDistortion( "Enable Directional Distortion", Float ) = 0
        _DirectionalDistortionFade( "Directional Distortion: Fade", Float ) = 0
        _DirectionalDistortionRotation( "Directional Distortion: Rotation", Range( 0, 360 ) ) = 0
        _DirectionalDistortionWidth( "Directional Distortion: Width", Float ) = 0.5
        _DirectionalDistortionNoiseScale( "Directional Distortion: Noise Scale", Vector ) = ( 0.4, 0.4, 0, 0 )
        _DirectionalDistortionNoiseFactor( "Directional Distortion: Noise Factor", Float ) = 0.2
        _DirectionalDistortionDistortion( "Directional Distortion: Distortion", Vector ) = ( 0, 0.1, 0, 0 )
        _DirectionalDistortionRandomDirection( "Directional Distortion: Random Direction", Range( 0, 1 ) ) = 0.1
        _DirectionalDistortionDistortionScale( "Directional Distortion: Distortion Scale", Vector ) = ( 1, 1, 0, 0 )
        [Toggle] _DirectionalDistortionInvert( "Directional Distortion: Invert", Float ) = 0
        [Toggle( _ENABLEFULLDISTORTION_ON )] _EnableFullDistortion( "Enable Full Distortion", Float ) = 0
        _FullDistortionFade( "Full Distortion: Fade", Range( 0, 1 ) ) = 1
        _FullDistortionDistortion( "Full Distortion: Distortion", Vector ) = ( 0.2, 0.2, 0, 0 )
        _FullDistortionNoiseScale( "Full Distortion: Noise Scale", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLEPIXELATE_ON )] _EnablePixelate( "Enable Pixelate", Float ) = 0
        _PixelateFade( "Pixelate: Fade", Range( 0, 1 ) ) = 1
        _PixelatePixelsPerUnit( "Pixelate: Pixels Per Unit", Float ) = 100
        _PixelatePixelDensity( "Pixelate: Pixel Density", Float ) = 16
        [Toggle( _ENABLESQUEEZE_ON )] _EnableSqueeze( "Enable Squeeze", Float ) = 0
        _SqueezeFade( "Squeeze: Fade", Range( 0, 1 ) ) = 1
        _SqueezeScale( "Squeeze: Scale", Vector ) = ( 2, 0, 0, 0 )
        _SqueezePower( "Squeeze: Power", Float ) = 1
        _SqueezeCenter( "Squeeze: Center", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLEUVDISTORT_ON )] _EnableUVDistort( "Enable UV Distort", Float ) = 0
        _UVDistortFade( "UV Distort: Fade", Range( 0, 1 ) ) = 1
        _UVDistortFrom( "UV Distort: From", Vector ) = ( -0.02, -0.02, 0, 0 )
        _UVDistortTo( "UV Distort: To", Vector ) = ( 0.02, 0.02, 0, 0 )
        _UVDistortSpeed( "UV Distort: Speed", Vector ) = ( 2, 2, 0, 0 )
        _UVDistortNoiseScale( "UV Distort: Noise Scale", Vector ) = ( 0.1, 0.1, 0, 0 )
        [Toggle( _UVDISTORTMASKTOGGLE_ON )] _UVDistortMaskToggle( "UV Distort: Mask Toggle", Float ) = 0
        [NoScaleOffset] _UVDistortMask( "UV Distort: Mask", 2D ) = "white" {}
        [Toggle( _ENABLEUVSCROLL_ON )] _EnableUVScroll( "Enable UV Scroll", Float ) = 0
        _UVScrollSpeed( "UV Scroll: Speed", Vector ) = ( 0.2, 0, 0, 0 )
        [Toggle( _ENABLEUVROTATE_ON )] _EnableUVRotate( "Enable UV Rotate", Float ) = 0
        _UVRotateSpeed( "UV Rotate: Speed", Float ) = 1
        _UVRotatePivot( "UV Rotate: Pivot", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLESINEROTATE_ON )] _EnableSineRotate( "Enable Sine Rotate", Float ) = 0
        _SineRotateFade( "Sine Rotate: Fade", Range( 0, 1 ) ) = 1
        _SineRotateAngle( "Sine Rotate: Angle", Float ) = 15
        _SineRotateFrequency( "Sine Rotate: Frequency", Float ) = 1
        _SineRotatePivot( "Sine Rotate: Pivot", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLEWIGGLE_ON )] _EnableWiggle( "Enable Wiggle", Float ) = 0
        _WiggleFade( "Wiggle: Fade", Range( 0, 1 ) ) = 1
        _WiggleSpeed( "Wiggle: Speed", Float ) = 2
        _WiggleFrequency( "Wiggle: Frequency", Float ) = 2
        _WiggleOffset( "Wiggle: Offset", Float ) = 0.02
        [Toggle( _WIGGLEFIXEDGROUNDTOGGLE_ON )] _WiggleFixedGroundToggle( "Wiggle: Fixed Ground Toggle", Float ) = 0
        [Toggle( _ENABLEUVSCALE_ON )] _EnableUVScale( "Enable UV Scale", Float ) = 0
        _UVScaleScale( "UV Scale: Scale", Vector ) = ( 1, 1, 0, 0 )
        _UVScalePivot( "UV Scale: Pivot", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLESWIRL_ON )] _EnableSwirl( "Enable Swirl", Float ) = 0
        _SwirlSpeed( "Swirl: Speed", Float ) = 180
        _SwirlAngle( "Swirl: Angle", Float ) = 1800
        _SwirlPivot( "Swirl: Pivot", Vector ) = ( 0.5, 0.5, 0, 0 )
        [Toggle( _ENABLESINEMOVE_ON )] _EnableSineMove( "Enable Sine Move", Float ) = 0
        _SineMoveFade( "Sine Move: Fade", Range( 0, 1 ) ) = 1
        _SineMoveOffset( "Sine Move: Offset", Vector ) = ( 0, 0.5, 0, 0 )
        _SineMoveFrequency( "Sine Move: Frequency", Vector ) = ( 1, 1, 0, 0 )
        [Toggle( _ENABLESINESCALE_ON )] _EnableSineScale( "Enable Sine Scale", Float ) = 0
        _SineScaleFrequency( "Sine Scale: Frequency", Float ) = 2
        _SineScaleFactor( "Sine Scale: Factor", Vector ) = ( 0.2, 0.2, 0, 0 )
        [Toggle( _ENABLEVIBRATE_ON )] _EnableVibrate( "Enable Vibrate", Float ) = 0
        _VibrateFade( "Vibrate: Fade", Range( 0, 1 ) ) = 1
        _VibrateOffset( "Vibrate: Offset", Float ) = 0.04
        _VibrateFrequency( "Vibrate: Frequency", Float ) = 100
        _VibrateRotation( "Vibrate: Rotation", Float ) = 4
        [Toggle( _ENABLEWIND_ON )] _EnableWind( "Enable Wind", Float ) = 0
        _WindRotation( "Wind: Rotation", Float ) = 0
        _WindMaxRotation( "Wind: Max Rotation", Float ) = 2
        _WindRotationWindFactor( "Wind: Rotation Wind Factor", Float ) = 1
        _WindSquishFactor( "Wind: Squish Factor", Float ) = 0.3
        _WindSquishWindFactor( "Wind: Squish Wind Factor", Range( 0, 1 ) ) = 0
        [Toggle( _WINDLOCALWIND_ON )] _WindLocalWind( "Wind: Local Wind", Float ) = 0
        _WindNoiseScale( "Wind: Noise Scale", Float ) = 0.1
        _WindNoiseSpeed( "Wind: Noise Speed", Float ) = 1
        _WindMinIntensity( "Wind: Min Intensity", Float ) = -0.4
        _WindMaxIntensity( "Wind: Max Intensity", Float ) = 0.4
        [Toggle( _WINDHIGHQUALITYNOISE_ON )] _WindHighQualityNoise( "Wind: High Quality Noise", Float ) = 0
        [Toggle( _WINDISPARALLAX_ON )] _WindIsParallax( "Wind: Is Parallax", Float ) = 0
        _WindXPosition( "Wind: X Position", Float ) = 0
        _WindFlip( "Wind: Flip", Float ) = 0
        [Toggle( _ENABLESQUISH_ON )] _EnableSquish( "Enable Squish", Float ) = 0
        _SquishFade( "Squish: Fade", Range( 0, 1 ) ) = 1
        _SquishStretch( "Squish: Stretch", Float ) = 0.1
        _SquishSquish( "Squish: Squish", Float ) = 0.1
        _SquishFlip( "Squish: Flip", Range( -1, 0 ) ) = 0
        [Toggle( _ENABLECHECKERBOARD_ON )] _EnableCheckerboard( "Enable Checkerboard", Float ) = 0
        _CheckerboardDarken( "Checkerboard: Darken", Range( 0, 1 ) ) = 0.5
        _CheckerboardTiling( "Checkerboard: Tiling", Vector ) = ( 1, 1, 0, 0 )
        _CheckerboardOffset( "Checkerboard: Offset", Vector ) = ( 0, 0, 0, 0 )
        [Toggle( _ENABLEFLAME_ON )] _EnableFlame( "Enable Flame", Float ) = 0
        _FlameBrightness( "Flame: Brightness", Float ) = 10
        _FlameSmooth( "Flame: Smooth", Float ) = 2
        _FlameRadius( "Flame: Radius", Float ) = 0.2
        _FlameSpeed( "Flame: Speed", Vector ) = ( 0, -0.5, 0, 0 )
        _FlameNoiseFactor( "Flame: Noise Factor", Float ) = 2.5
        _FlameNoiseHeightFactor( "Flame: Noise Height Factor", Float ) = 1.5
        _FlameNoiseScale( "Flame: Noise Scale", Vector ) = ( 1.2, 0.8, 0, 0 )
        [Toggle( _ENABLEGRID_ON )] _EnableGrid( "Enable Grid", Float ) = 0
        _GridFade( "Grid: Fade", Range( 0, 1 ) ) = 1
        [HDR][Gamma] _GridColor( "Grid: Color", Color ) = ( 0, 0, 0, 1 )
        _GridTiling( "Grid: Tiling", Vector ) = ( 1, 1, 0, 0 )
        _GridOffset( "Grid: Offset", Vector ) = ( 0, 0, 0, 0 )
        _GridWidth( "Grid: Width", Range( 0, 0.5 ) ) = 0.025
        _GridSmoothness( "Grid: Smoothness", Float ) = 2
        [Toggle( _ENABLEGAUSSIANBLUR_ON )] _EnableGaussianBlur( "Enable Gaussian Blur", Float ) = 0
        _GaussianBlurFade( "Gaussian Blur: Fade", Range( 0, 1 ) ) = 1
        _GaussianBlurOffset( "Gaussian Blur: Offset", Float ) = 0.5
        [Toggle( _ENABLEMOTIONBLUR_ON )] _EnableMotionBlur( "Enable Motion Blur", Float ) = 0
        _MotionBlurFade( "Motion Blur: Fade", Range( 0, 1 ) ) = 1
        _MotionBlurOffset( "Motion Blur: Offset", Vector ) = ( 4, 0, 0, 0 )
        [Toggle( _ENABLESHARPEN_ON )] _EnableSharpen( "Enable Sharpen", Float ) = 0
        _SharpenFade( "Sharpen: Fade", Range( 0, 1 ) ) = 1
        _SharpenFactor( "Sharpen: Factor", Float ) = 4
        _SharpenOffset( "Sharpen: Offset", Float ) = 2
        [Toggle( _ENABLESMOOTHPIXELART_ON )] _EnableSmoothPixelArt( "Enable Smooth Pixel Art", Float ) = 0
        [Toggle( _ENABLECHROMATICABERRATION_ON )] _EnableChromaticAberration( "Enable Chromatic Aberration", Float ) = 0
        _ChromaticAberrationFade( "Chromatic Aberration: Fade", Range( 0, 1 ) ) = 1
        _ChromaticAberrationOffset( "Chromatic Aberration: Offset", Float ) = 1
        [Toggle( _ENABLESMOKE_ON )] _EnableSmoke( "Enable Smoke", Float ) = 0
        _SmokeAlpha( "Smoke: Alpha", Range( 0, 1 ) ) = 1
        _SmokeSmoothness( "Smoke: Smoothness", Float ) = 1
        _SmokeNoiseScale( "Smoke: Noise Scale", Float ) = 0.5
        _SmokeNoiseFactor( "Smoke: Noise Factor", Range( 0, 1 ) ) = 0.4
        _SmokeDarkEdge( "Smoke: Dark Edge", Range( 0, 1.5 ) ) = 1
        [Toggle] _SmokeVertexSeed( "Smoke: Vertex Seed", Float ) = 0
        [Toggle( _ENABLECUSTOMFADE_ON )] _EnableCustomFade( "Enable Custom Fade", Float ) = 0
        _CustomFadeFadeMask( "Custom Fade: Fade Mask", 2D ) = "white" {}
        _CustomFadeSmoothness( "Custom Fade: Smoothness", Float ) = 2
        _CustomFadeNoiseScale( "Custom Fade: Noise Scale", Vector ) = ( 1, 1, 0, 0 )
        _CustomFadeNoiseFactor( "Custom Fade: Noise Factor", Range( 0, 0.5 ) ) = 0
        _CustomFadeAlpha( "Custom Fade: Alpha", Range( 0, 1 ) ) = 1
        [Toggle( _ENABLEWORLDTILING_ON )] _EnableWorldTiling( "Enable World Tiling", Float ) = 0
        _WorldTilingScale( "World Tiling: Scale", Vector ) = ( 1, 1, 0, 0 )
        _WorldTilingOffset( "World Tiling: Offset", Vector ) = ( 0, 0, 0, 0 )
        _WorldTilingPixelsPerUnit( "World Tiling: Pixels Per Unit", Float ) = 100
        [Toggle( _ENABLESCREENTILING_ON )] _EnableScreenTiling( "Enable Screen Tiling", Float ) = 0
        _ScreenTilingScale( "Screen Tiling: Scale", Vector ) = ( 1, 1, 0, 0 )
        _ScreenTilingOffset( "Screen Tiling: Offset", Vector ) = ( 0, 0, 0, 0 )
        _ScreenTilingPixelsPerUnit( "Screen Tiling: Pixels Per Unit", Float ) = 100

    }

    SubShader
    {
		LOD 0

        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
        	Ref [_Stencil]
        	ReadMask [_StencilReadMask]
        	WriteMask [_StencilWriteMask]
        	CompFront [_StencilComp]
        	PassFront [_StencilOp]
        	FailFront Keep
        	ZFailFront Keep
        	CompBack Always
        	PassBack Keep
        	FailBack Keep
        	ZFailBack Keep
        }


        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        
        Pass
        {
            Name "Default"
        CGPROGRAM
            #define ASE_VERSION 19912

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityShaderVariables.cginc"
            #define ASE_NEEDS_TEXTURE_COORDINATES0
            #define ASE_NEEDS_VERT_TEXTURE_COORDINATES0
            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_FRAG_TEXTURE_COORDINATES0
            #define ASE_NEEDS_FRAG_POSITION
            #define ASE_NEEDS_FRAG_COLOR
            #pragma shader_feature_local _RESIZABLETEXTURE_ON
            #pragma shader_feature_local _SHADERFADING_NONE _SHADERFADING_FULL _SHADERFADING_MASK _SHADERFADING_DISSOLVE _SHADERFADING_SPREAD
            #pragma shader_feature_local _ENABLESINESCALE_ON
            #pragma shader_feature _ENABLEVIBRATE_ON
            #pragma shader_feature _ENABLESINEMOVE_ON
            #pragma shader_feature _ENABLESQUISH_ON
            #pragma shader_feature _SPRITESHEETFIX_ON
            #pragma shader_feature_local _PIXELPERFECTUV_ON
            #pragma shader_feature _ENABLEWORLDTILING_ON
            #pragma shader_feature _ENABLESCREENTILING_ON
            #pragma shader_feature _TOGGLETIMEFREQUENCY_ON
            #pragma shader_feature _TOGGLETIMEFPS_ON
            #pragma shader_feature _TOGGLETIMESPEED_ON
            #pragma shader_feature _TOGGLEUNSCALEDTIME_ON
            #pragma shader_feature _TOGGLECUSTOMTIME_ON
            #pragma shader_feature_local _SHADERSPACEPIXELATE_ON
            #pragma shader_feature _SHADERSPACE_UV _SHADERSPACE_UV_RAW _SHADERSPACE_OBJECT _SHADERSPACE_OBJECT_SCALED _SHADERSPACE_WORLD _SHADERSPACE_UI_GRAPHIC _SHADERSPACE_SCREEN
            #pragma shader_feature _PIXELPERFECTSPACE_ON
            #pragma shader_feature _BAKEDMATERIAL_ON
            #pragma shader_feature _VERTEXTINTFIRST_ON
            #pragma shader_feature _ENABLESHADOW_ON
            #pragma shader_feature _ENABLESTRONGTINT_ON
            #pragma shader_feature _ENABLEALPHATINT_ON
            #pragma shader_feature_local _ENABLEADDCOLOR_ON
            #pragma shader_feature_local _ENABLEHALFTONE_ON
            #pragma shader_feature_local _ENABLEDIRECTIONALGLOWFADE_ON
            #pragma shader_feature_local _ENABLEDIRECTIONALALPHAFADE_ON
            #pragma shader_feature_local _ENABLESOURCEGLOWDISSOLVE_ON
            #pragma shader_feature_local _ENABLESOURCEALPHADISSOLVE_ON
            #pragma shader_feature_local _ENABLEFULLGLOWDISSOLVE_ON
            #pragma shader_feature_local _ENABLEFULLALPHADISSOLVE_ON
            #pragma shader_feature_local _ENABLEDIRECTIONALDISTORTION_ON
            #pragma shader_feature_local _ENABLEFULLDISTORTION_ON
            #pragma shader_feature _ENABLETEXTURELAYER2_ON
            #pragma shader_feature _ENABLETEXTURELAYER1_ON
            #pragma shader_feature _ENABLESHIFTING_ON
            #pragma shader_feature _ENABLEENCHANTED_ON
            #pragma shader_feature_local _ENABLEPOISON_ON
            #pragma shader_feature_local _ENABLESHINE_ON
            #pragma shader_feature_local _ENABLERAINBOW_ON
            #pragma shader_feature_local _ENABLEBURN_ON
            #pragma shader_feature_local _ENABLEFROZEN_ON
            #pragma shader_feature_local _ENABLEMETAL_ON
            #pragma shader_feature_local _ENABLECAMOUFLAGE_ON
            #pragma shader_feature_local _ENABLEGLITCH_ON
            #pragma shader_feature_local _ENABLEHOLOGRAM_ON
            #pragma shader_feature _ENABLEPINGPONGGLOW_ON
            #pragma shader_feature_local _ENABLEPIXELOUTLINE_ON
            #pragma shader_feature_local _ENABLEOUTEROUTLINE_ON
            #pragma shader_feature_local _ENABLEINNEROUTLINE_ON
            #pragma shader_feature_local _ENABLESATURATION_ON
            #pragma shader_feature_local _ENABLESINEGLOW_ON
            #pragma shader_feature_local _ENABLEADDHUE_ON
            #pragma shader_feature_local _ENABLESHIFTHUE_ON
            #pragma shader_feature_local _ENABLEINKSPREAD_ON
            #pragma shader_feature_local _ENABLEBLACKTINT_ON
            #pragma shader_feature_local _ENABLESPLITTONING_ON
            #pragma shader_feature_local _ENABLEHUE_ON
            #pragma shader_feature_local _ENABLEBRIGHTNESS_ON
            #pragma shader_feature_local _ENABLECONTRAST_ON
            #pragma shader_feature _ENABLEGRADIENT_ON
            #pragma shader_feature _ENABLENEGATIVE_ON
            #pragma shader_feature_local _ENABLECOLORREPLACE_ON
            #pragma shader_feature_local _ENABLERECOLORRGBYCP_ON
            #pragma shader_feature _ENABLERECOLORRGB_ON
            #pragma shader_feature_local _ENABLEGRID_ON
            #pragma shader_feature_local _ENABLEFLAME_ON
            #pragma shader_feature_local _ENABLECHECKERBOARD_ON
            #pragma shader_feature_local _ENABLECUSTOMFADE_ON
            #pragma shader_feature_local _ENABLESMOKE_ON
            #pragma shader_feature _ISTEXTMESHPRO_ON
            #pragma shader_feature _ISTEXT_ON
            #pragma shader_feature_local _ENABLECHROMATICABERRATION_ON
            #pragma shader_feature_local _ENABLEMOTIONBLUR_ON
            #pragma shader_feature _ENABLESHARPEN_ON
            #pragma shader_feature _ENABLEGAUSSIANBLUR_ON
            #pragma shader_feature _ENABLESMOOTHPIXELART_ON
            #pragma shader_feature_local _TILINGFIX_ON
            #pragma shader_feature_local _ENABLESWIRL_ON
            #pragma shader_feature _ENABLEWIGGLE_ON
            #pragma shader_feature_local _ENABLEUVSCALE_ON
            #pragma shader_feature_local _ENABLEPIXELATE_ON
            #pragma shader_feature_local _ENABLEUVSCROLL_ON
            #pragma shader_feature_local _ENABLEUVROTATE_ON
            #pragma shader_feature_local _ENABLESINEROTATE_ON
            #pragma shader_feature_local _ENABLESQUEEZE_ON
            #pragma shader_feature_local _ENABLEUVDISTORT_ON
            #pragma shader_feature_local _ENABLEWIND_ON
            #pragma shader_feature_local _WINDLOCALWIND_ON
            #pragma shader_feature_local _WINDHIGHQUALITYNOISE_ON
            #pragma shader_feature_local _WINDISPARALLAX_ON
            #pragma shader_feature _UVDISTORTMASKTOGGLE_ON
            #pragma shader_feature _WIGGLEFIXEDGROUNDTOGGLE_ON
            #pragma shader_feature _RECOLORRGBTEXTURETOGGLE_ON
            #pragma shader_feature _RECOLORRGBYCPTEXTURETOGGLE_ON
            #pragma shader_feature_local _GRADIENTBOOSTSATURATION_ON
            #pragma shader_feature_local _GRADIENTMIRROR_ON
            #pragma shader_feature_local _GRADIENTUSESHADERSPACE_ON
            #pragma shader_feature_local _ADDHUEMASKTOGGLE_ON
            #pragma shader_feature_local _SINEGLOWMASKTOGGLE_ON
            #pragma shader_feature _INNEROUTLINETEXTURETOGGLE_ON
            #pragma shader_feature_local _INNEROUTLINEDISTORTIONTOGGLE_ON
            #pragma shader_feature _INNEROUTLINEOUTLINEONLYTOGGLE_ON
            #pragma shader_feature _OUTEROUTLINETEXTURETOGGLE_ON
            #pragma shader_feature _OUTEROUTLINEOUTLINEONLYTOGGLE_ON
            #pragma shader_feature_local _OUTEROUTLINEDISTORTIONTOGGLE_ON
            #pragma shader_feature _PIXELOUTLINETEXTURETOGGLE_ON
            #pragma shader_feature _PIXELOUTLINEOUTLINEONLYTOGGLE_ON
            #pragma shader_feature _CAMOUFLAGEANIMATIONTOGGLE_ON
            #pragma shader_feature _METALMASKTOGGLE_ON
            #pragma shader_feature _SHINEMASKTOGGLE_ON
            #pragma shader_feature _ENCHANTEDLERPTOGGLE_ON
            #pragma shader_feature _ENCHANTEDRAINBOWTOGGLE_ON
            #pragma shader_feature _SHIFTINGRAINBOWTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER1CONTRASTTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER1SHEETTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER1SCROLLTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER2CONTRASTTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER2SHEETTOGGLE_ON
            #pragma shader_feature _TEXTURELAYER2SCROLLTOGGLE_ON
            #pragma shader_feature _ADDCOLORCONTRASTTOGGLE_ON
            #pragma shader_feature _ADDCOLORMASKTOGGLE_ON
            #pragma shader_feature _STRONGTINTCONTRASTTOGGLE_ON
            #pragma shader_feature _STRONGTINTMASKTOGGLE_ON


            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4  mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
                float4 ase_texcoord3 : TEXCOORD3;
                float4 ase_texcoord4 : TEXCOORD4;
                float4 ase_texcoord5 : TEXCOORD5;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;

            #ifdef _ENABLESQUISH_ON
            uniform float _SquishStretch;
            #endif
            #ifdef _ENABLESCREENTILING_ON
            uniform float2 _ScreenTilingScale;
            uniform float2 _ScreenTilingOffset;
            uniform float _ScreenTilingPixelsPerUnit;
            #endif
            float4 _MainTex_TexelSize;
            #ifdef _ENABLEWORLDTILING_ON
            uniform float2 _WorldTilingScale;
            uniform float2 _WorldTilingOffset;
            uniform float _WorldTilingPixelsPerUnit;
            #endif
            #ifdef _SPRITESHEETFIX_ON
            uniform float4 _SpriteSheetRect;
            #endif
            #ifdef _ENABLESQUISH_ON
            uniform float _SquishFade;
            uniform float _SquishFlip;
            uniform float _SquishSquish;
            #endif
            #ifdef _TOGGLECUSTOMTIME_ON
            uniform float _TimeValue;
            #endif
            #ifdef _TOGGLEUNSCALEDTIME_ON
            uniform float UnscaledTime;
            #endif
            #ifdef _TOGGLETIMESPEED_ON
            uniform float _TimeSpeed;
            #endif
            #ifdef _TOGGLETIMEFPS_ON
            uniform float _TimeFPS;
            #endif
            #ifdef _TOGGLETIMEFREQUENCY_ON
            uniform float _TimeFrequency;
            uniform float _TimeRange;
            #endif
            #ifdef _ENABLESINEMOVE_ON
            uniform float2 _SineMoveFrequency;
            uniform float2 _SineMoveOffset;
            uniform float _SineMoveFade;
            #endif
            #ifdef _ENABLEVIBRATE_ON
            uniform float _VibrateFrequency;
            uniform float _VibrateOffset;
            uniform float _VibrateFade;
            uniform float _VibrateRotation;
            #endif
            #ifdef _ENABLESINESCALE_ON
            uniform float _SineScaleFrequency;
            uniform float2 _SineScaleFactor;
            #endif
            uniform float _FadingFade;
            #ifdef _SHADERFADING_MASK
            uniform sampler2D _FadingMask;
            uniform float4 _FadingMask_ST;
            #endif
            uniform float _FadingWidth;
            uniform sampler2D _UberNoiseTexture;
            uniform float2 _ShaderSpaceOffset;
            uniform float _PixelsPerUnit;
            #ifdef _SHADERSPACE_UI_GRAPHIC
            uniform float _RectWidth;
            uniform float _RectHeight;
            #endif
            uniform float _ScreenWidthUnits;
            #ifdef _SHADERSPACEPIXELATE_ON
            uniform float _ShaderSpacePixelation;
            #endif
            uniform float2 _FadingNoiseScale;
            #ifdef _SHADERFADING_SPREAD
            uniform float2 _FadingPosition;
            uniform float _FadingNoiseFactor;
            #endif
            #ifdef _ENABLEWIND_ON
            uniform float _WindRotationWindFactor;
            uniform float WindMinIntensity;
            uniform float _WindMinIntensity;
            uniform float WindMaxIntensity;
            uniform float _WindMaxIntensity;
            uniform float _WindXPosition;
            uniform float WindNoiseScale;
            uniform float _WindNoiseScale;
            uniform float WindTime;
            uniform float _WindNoiseSpeed;
            uniform float _WindRotation;
            uniform float _WindMaxRotation;
            uniform float _WindFlip;
            uniform float _WindSquishFactor;
            uniform float _WindSquishWindFactor;
            #endif
            #ifdef _ENABLEFULLDISTORTION_ON
            uniform float _FullDistortionFade;
            uniform float2 _FullDistortionNoiseScale;
            uniform float2 _FullDistortionDistortion;
            #endif
            #ifdef _ENABLEDIRECTIONALDISTORTION_ON
            uniform float2 _DirectionalDistortionDistortionScale;
            uniform float _DirectionalDistortionRandomDirection;
            uniform float2 _DirectionalDistortionDistortion;
            uniform float _DirectionalDistortionInvert;
            uniform float _DirectionalDistortionRotation;
            uniform float _DirectionalDistortionFade;
            uniform float2 _DirectionalDistortionNoiseScale;
            uniform float _DirectionalDistortionNoiseFactor;
            uniform float _DirectionalDistortionWidth;
            #endif
            #ifdef _ENABLEHOLOGRAM_ON
            uniform float _HologramDistortionSpeed;
            uniform float _HologramDistortionDensity;
            uniform float _HologramDistortionScale;
            uniform float _HologramDistortionOffset;
            uniform float _HologramFade;
            #endif
            #ifdef _ENABLEGLITCH_ON
            uniform float2 _GlitchDistortionSpeed;
            uniform float2 _GlitchDistortionScale;
            uniform float2 _GlitchDistortion;
            uniform float2 _GlitchMaskSpeed;
            uniform float2 _GlitchMaskScale;
            uniform float _GlitchMaskMin;
            uniform float _GlitchFade;
            #endif
            #ifdef _ENABLEUVDISTORT_ON
            uniform float2 _UVDistortFrom;
            uniform float2 _UVDistortTo;
            uniform float2 _UVDistortSpeed;
            uniform float2 _UVDistortNoiseScale;
            uniform float _UVDistortFade;
            uniform sampler2D _UVDistortMask;
            #endif
            #ifdef _ENABLESQUEEZE_ON
            uniform float2 _SqueezeCenter;
            uniform float _SqueezePower;
            uniform float2 _SqueezeScale;
            uniform float _SqueezeFade;
            #endif
            #ifdef _ENABLESINEROTATE_ON
            uniform float _SineRotateFrequency;
            uniform float _SineRotateAngle;
            uniform float _SineRotateFade;
            uniform float2 _SineRotatePivot;
            #endif
            #ifdef _ENABLEUVROTATE_ON
            uniform float _UVRotateSpeed;
            uniform float2 _UVRotatePivot;
            #endif
            #ifdef _ENABLEUVSCROLL_ON
            uniform float2 _UVScrollSpeed;
            #endif
            #ifdef _ENABLEPIXELATE_ON
            uniform float _PixelatePixelDensity;
            uniform float _PixelatePixelsPerUnit;
            uniform float _PixelateFade;
            #endif
            #ifdef _ENABLEUVSCALE_ON
            uniform float2 _UVScalePivot;
            uniform float2 _UVScaleScale;
            #endif
            #ifdef _ENABLEWIGGLE_ON
            uniform float _WiggleFrequency;
            uniform float _WiggleSpeed;
            uniform float _WiggleOffset;
            uniform float _WiggleFade;
            #endif
            #ifdef _ENABLESWIRL_ON
            uniform float2 _SwirlPivot;
            uniform float _SwirlAngle;
            uniform float _SwirlSpeed;
            #endif
            #ifdef _ENABLEGAUSSIANBLUR_ON
            uniform float _GaussianBlurOffset;
            uniform float _GaussianBlurFade;
            #endif
            #ifdef _ENABLESHARPEN_ON
            uniform float _SharpenOffset;
            uniform float _SharpenFactor;
            uniform float _SharpenFade;
            #endif
            #ifdef _ENABLEMOTIONBLUR_ON
            uniform float2 _MotionBlurOffset;
            uniform float _MotionBlurFade;
            #endif
            #ifdef _ENABLECHROMATICABERRATION_ON
            uniform float _ChromaticAberrationOffset;
            uniform float _ChromaticAberrationFade;
            #endif
            #ifdef _ISTEXTMESHPRO_ON
            uniform float _TMPThickness;
            uniform float _TMPSmoothness;
            #endif
            uniform int _UIVertexColorAlwaysGammaSpace;
            #ifdef _ENABLESMOKE_ON
            uniform float _SmokeVertexSeed;
            uniform float _SmokeNoiseScale;
            uniform float _SmokeNoiseFactor;
            uniform float _SmokeSmoothness;
            uniform float _SmokeDarkEdge;
            uniform float _SmokeAlpha;
            #endif
            #ifdef _ENABLECUSTOMFADE_ON
            uniform sampler2D _CustomFadeFadeMask;
            uniform float2 _CustomFadeNoiseScale;
            uniform float _CustomFadeNoiseFactor;
            uniform float _CustomFadeSmoothness;
            uniform float _CustomFadeAlpha;
            #endif
            #ifdef _ENABLECHECKERBOARD_ON
            uniform float _CheckerboardDarken;
            uniform float2 _CheckerboardOffset;
            uniform float2 _CheckerboardTiling;
            #endif
            #ifdef _ENABLEFLAME_ON
            uniform float2 _FlameSpeed;
            uniform float2 _FlameNoiseScale;
            uniform float _FlameNoiseHeightFactor;
            uniform float _FlameNoiseFactor;
            uniform float _FlameRadius;
            uniform float _FlameSmooth;
            uniform float _FlameBrightness;
            #endif
            #ifdef _ENABLEGRID_ON
            uniform float4 _GridColor;
            uniform float _GridFade;
            uniform float _GridWidth;
            uniform float2 _GridOffset;
            uniform float2 _GridTiling;
            uniform float _GridSmoothness;
            #endif
            #ifdef _ENABLERECOLORRGB_ON
            uniform float4 _RecolorRGBRedTint;
            uniform sampler2D _RecolorRGBTexture;
            uniform float4 _RecolorRGBGreenTint;
            uniform float4 _RecolorRGBBlueTint;
            uniform float _RecolorRGBFade;
            #endif
            #ifdef _RECOLORRGBYCPTEXTURETOGGLE_ON
            uniform sampler2D _RecolorRGBYCPTexture;
            #endif
            uniform float4 _RecolorRGBYCPPurpleTint;
            uniform float4 _RecolorRGBYCPBlueTint;
            uniform float4 _RecolorRGBYCPCyanTint;
            uniform float4 _RecolorRGBYCPGreenTint;
            uniform float4 _RecolorRGBYCPYellowTint;
            uniform float4 _RecolorRGBYCPRedTint;
            #ifdef _ENABLERECOLORRGBYCP_ON
            uniform float _RecolorRGBYCPFade;
            #endif
            #ifdef _ENABLECOLORREPLACE_ON
            uniform float4 _ColorReplaceFromColor;
            uniform float _ColorReplaceContrast;
            uniform float4 _ColorReplaceToColor;
            uniform float _ColorReplaceSmoothness;
            uniform float _ColorReplaceRange;
            uniform float _ColorReplaceFade;
            #endif
            #ifdef _ENABLENEGATIVE_ON
            uniform float _NegativeFade;
            #endif
            #ifdef _ENABLEGRADIENT_ON
            uniform float4 _GradientFromColor;
            uniform float4 _GradientToColor;
            uniform float _GradientRotation;
            uniform float _GradientOffset;
            uniform float _GradientWidth;
            uniform float _GradientSaturationBoost;
            uniform float _GradientContrast;
            uniform float _GradientFade;
            #endif
            #ifdef _ENABLECONTRAST_ON
            uniform float _Contrast;
            #endif
            #ifdef _ENABLEBRIGHTNESS_ON
            uniform float _Brightness;
            #endif
            #ifdef _ENABLEHUE_ON
            uniform float _Hue;
            #endif
            #ifdef _ENABLESPLITTONING_ON
            uniform float4 _SplitToningShadowsColor;
            uniform float4 _SplitToningHighlightsColor;
            uniform float _SplitToningShift;
            uniform float _SplitToningBalance;
            uniform float _SplitToningContrast;
            uniform float _SplitToningFade;
            #endif
            #ifdef _ENABLEBLACKTINT_ON
            uniform float4 _BlackTintColor;
            uniform float _BlackTintPower;
            uniform float _BlackTintFade;
            #endif
            #ifdef _ENABLEINKSPREAD_ON
            uniform float4 _InkSpreadColor;
            uniform float _InkSpreadContrast;
            uniform float _InkSpreadFade;
            uniform float _InkSpreadDistance;
            uniform float2 _InkSpreadPosition;
            uniform float2 _InkSpreadNoiseScale;
            uniform float _InkSpreadNoiseFactor;
            uniform float _InkSpreadWidth;
            #endif
            #ifdef _ENABLESHIFTHUE_ON
            uniform float _ShiftHueSpeed;
            #endif
            #ifdef _ENABLEADDHUE_ON
            uniform float _AddHueSpeed;
            uniform float _AddHueSaturation;
            uniform float _AddHueBrightness;
            uniform float _AddHueContrast;
            uniform float _AddHueFade;
            uniform sampler2D _AddHueMask;
            uniform float4 _AddHueMask_ST;
            #endif
            #ifdef _ENABLESINEGLOW_ON
            uniform float _SineGlowContrast;
            uniform float4 _SineGlowColor;
            uniform sampler2D _SineGlowMask;
            uniform float4 _SineGlowMask_ST;
            uniform float _SineGlowFade;
            uniform float _SineGlowFrequency;
            uniform float _SineGlowMax;
            uniform float _SineGlowMin;
            #endif
            #ifdef _ENABLESATURATION_ON
            uniform float _Saturation;
            #endif
            #ifdef _ENABLEINNEROUTLINE_ON
            uniform float4 _InnerOutlineColor;
            uniform sampler2D _InnerOutlineTintTexture;
            uniform float2 _InnerOutlineTextureSpeed;
            uniform float _InnerOutlineFade;
            uniform float2 _InnerOutlineNoiseSpeed;
            uniform float2 _InnerOutlineNoiseScale;
            uniform float2 _InnerOutlineDistortionIntensity;
            uniform float _InnerOutlineWidth;
            #endif
            #ifdef _ENABLEOUTEROUTLINE_ON
            uniform float4 _OuterOutlineColor;
            uniform sampler2D _OuterOutlineTintTexture;
            uniform float2 _OuterOutlineTextureSpeed;
            uniform float _OuterOutlineFade;
            uniform float2 _OuterOutlineNoiseSpeed;
            uniform float2 _OuterOutlineNoiseScale;
            uniform float2 _OuterOutlineDistortionIntensity;
            uniform float _OuterOutlineWidth;
            #endif
            #ifdef _ENABLEPIXELOUTLINE_ON
            uniform float4 _PixelOutlineColor;
            uniform sampler2D _PixelOutlineTintTexture;
            uniform float2 _PixelOutlineTextureSpeed;
            uniform float _PixelOutlineFade;
            uniform float _PixelOutlineAlphaLimit;
            uniform float _PixelOutlineWidth;
            #endif
            #ifdef _ENABLEPINGPONGGLOW_ON
            uniform float4 _PingPongGlowFrom;
            uniform float4 _PingPongGlowTo;
            uniform float _PingPongGlowFrequency;
            uniform float _PingPongGlowFade;
            uniform float _PingPongGlowContrast;
            #endif
            #ifdef _ENABLEHOLOGRAM_ON
            uniform float4 _HologramTint;
            uniform float _HologramContrast;
            uniform float _HologramLineSpeed;
            uniform float _HologramLineFrequency;
            uniform float _HologramLineGap;
            uniform float _HologramMinAlpha;
            #endif
            #ifdef _ENABLEGLITCH_ON
            uniform float _GlitchBrightness;
            uniform float2 _GlitchNoiseSpeed;
            uniform float2 _GlitchNoiseScale;
            uniform float _GlitchHueSpeed;
            #endif
            #ifdef _ENABLECAMOUFLAGE_ON
            uniform float4 _CamouflageBaseColor;
            uniform float4 _CamouflageColorA;
            uniform float _CamouflageDensityA;
            uniform float2 _CamouflageDistortionSpeed;
            uniform float2 _CamouflageDistortionScale;
            uniform float2 _CamouflageDistortionIntensity;
            uniform float2 _CamouflageNoiseScaleA;
            uniform float _CamouflageSmoothnessA;
            uniform float4 _CamouflageColorB;
            uniform float _CamouflageDensityB;
            uniform float2 _CamouflageNoiseScaleB;
            uniform float _CamouflageSmoothnessB;
            uniform float _CamouflageContrast;
            uniform float _CamouflageFade;
            #endif
            #ifdef _ENABLEMETAL_ON
            uniform float _MetalHighlightDensity;
            uniform float2 _MetalNoiseDistortionSpeed;
            uniform float2 _MetalNoiseDistortionScale;
            uniform float2 _MetalNoiseDistortion;
            uniform float2 _MetalNoiseSpeed;
            uniform float2 _MetalNoiseScale;
            uniform float4 _MetalHighlightColor;
            uniform float _MetalHighlightContrast;
            uniform float _MetalContrast;
            uniform float4 _MetalColor;
            uniform float _MetalFade;
            uniform sampler2D _MetalMask;
            #endif
            #ifdef _ENABLEFROZEN_ON
            uniform float _FrozenContrast;
            uniform float4 _FrozenTint;
            uniform float _FrozenSnowContrast;
            uniform float4 _FrozenSnowColor;
            uniform float _FrozenSnowDensity;
            uniform float2 _FrozenSnowScale;
            uniform float _FrozenHighlightDensity;
            uniform float2 _FrozenHighlightDistortionSpeed;
            uniform float2 _FrozenHighlightDistortionScale;
            uniform float2 _FrozenHighlightDistortion;
            uniform float2 _FrozenHighlightSpeed;
            uniform float2 _FrozenHighlightScale;
            uniform float4 _FrozenHighlightColor;
            uniform float _FrozenHighlightContrast;
            uniform float _FrozenFade;
            #endif
            #ifdef _ENABLEBURN_ON
            uniform float _BurnInsideContrast;
            uniform float4 _BurnInsideNoiseColor;
            uniform float _BurnInsideNoiseFactor;
            uniform float2 _BurnSwirlNoiseScale;
            uniform float _BurnSwirlFactor;
            uniform float2 _BurnInsideNoiseScale;
            uniform float4 _BurnInsideColor;
            uniform float _BurnRadius;
            uniform float2 _BurnPosition;
            uniform float2 _BurnEdgeNoiseScale;
            uniform float _BurnEdgeNoiseFactor;
            uniform float _BurnWidth;
            uniform float4 _BurnEdgeColor;
            uniform float _BurnFade;
            #endif
            #ifdef _ENABLERAINBOW_ON
            uniform float2 _RainbowCenter;
            uniform float2 _RainbowNoiseScale;
            uniform float _RainbowNoiseFactor;
            uniform float _RainbowDensity;
            uniform float _RainbowSpeed;
            uniform float _RainbowSaturation;
            uniform float _RainbowBrightness;
            uniform float _RainbowContrast;
            uniform float _RainbowFade;
            #endif
            #ifdef _ENABLESHINE_ON
            uniform float _ShineSaturation;
            uniform float _ShineContrast;
            uniform float4 _ShineColor;
            uniform float _ShineRotation;
            uniform float _ShineFrequency;
            uniform float _ShineSpeed;
            uniform float _ShineWidth;
            uniform float _ShineSmooth;
            uniform float _ShineFade;
            uniform sampler2D _ShineMask;
            #endif
            #ifdef _ENABLEPOISON_ON
            uniform float2 _PoisonNoiseSpeed;
            uniform float2 _PoisonNoiseScale;
            uniform float _PoisonShiftSpeed;
            uniform float _PoisonDensity;
            uniform float4 _PoisonColor;
            uniform float _PoisonFade;
            uniform float _PoisonNoiseBrightness;
            uniform float _PoisonRecolorFactor;
            #endif
            #ifdef _ENABLEENCHANTED_ON
            uniform float4 _EnchantedLowColor;
            uniform float4 _EnchantedHighColor;
            uniform float2 _EnchantedSpeed;
            uniform float2 _EnchantedScale;
            uniform float _EnchantedRainbowDensity;
            uniform float _EnchantedRainbowSpeed;
            uniform float _EnchantedRainbowSaturation;
            uniform float _EnchantedContrast;
            uniform float _EnchantedBrightness;
            uniform float _EnchantedReduce;
            uniform float _EnchantedFade;
            #endif
            #ifdef _ENABLESHIFTING_ON
            uniform float4 _ShiftingColorA;
            uniform float4 _ShiftingColorB;
            uniform float _ShiftingSpeed;
            uniform float _ShiftingDensity;
            uniform float _ShiftingBrightness;
            uniform float _ShiftingSaturation;
            uniform float _ShiftingContrast;
            uniform float _ShiftingFade;
            #endif
            #ifdef _ENABLETEXTURELAYER1_ON
            uniform sampler2D _TextureLayer1Texture;
            uniform float2 _TextureLayer1Scale;
            uniform float2 _TextureLayer1Offset;
            uniform float2 _TextureLayer1ScrollSpeed;
            uniform float _TextureLayer1EdgeClip;
            #endif
            uniform int _TextureLayer1Columns;
            uniform int _TextureLayer1Rows;
            #ifdef _ENABLETEXTURELAYER1_ON
            uniform float _TextureLayer1Speed;
            #endif
            uniform int _TextureLayer1StartFrame;
            #ifdef _ENABLETEXTURELAYER1_ON
            uniform float4 _TextureLayer1Color;
            uniform float _TextureLayer1Contrast;
            uniform float _TextureLayer1Fade;
            #endif
            #ifdef _ENABLETEXTURELAYER2_ON
            uniform sampler2D _TextureLayer2Texture;
            uniform float2 _TextureLayer2Scale;
            uniform float2 _TextureLayer2Offset;
            uniform float2 _TextureLayer2ScrollSpeed;
            uniform float _TextureLayer2EdgeClip;
            #endif
            uniform int _TextureLayer2Columns;
            uniform int _TextureLayer2Rows;
            #ifdef _ENABLETEXTURELAYER2_ON
            uniform float _TextureLayer2Speed;
            #endif
            uniform int _TextureLayer2StartFrame;
            #ifdef _ENABLETEXTURELAYER2_ON
            uniform float4 _TextureLayer2Color;
            uniform float _TextureLayer2Contrast;
            uniform float _TextureLayer2Fade;
            #endif
            #ifdef _ENABLEFULLALPHADISSOLVE_ON
            uniform float _FullAlphaDissolveFade;
            uniform float _FullAlphaDissolveWidth;
            uniform float2 _FullAlphaDissolveNoiseScale;
            #endif
            #ifdef _ENABLEFULLGLOWDISSOLVE_ON
            uniform float4 _FullGlowDissolveEdgeColor;
            uniform float2 _FullGlowDissolveNoiseScale;
            uniform float _FullGlowDissolveFade;
            uniform float _FullGlowDissolveWidth;
            #endif
            #ifdef _ENABLESOURCEALPHADISSOLVE_ON
            uniform float _SourceAlphaDissolveInvert;
            uniform float _SourceAlphaDissolveFade;
            uniform float2 _SourceAlphaDissolvePosition;
            uniform float2 _SourceAlphaDissolveNoiseScale;
            uniform float _SourceAlphaDissolveNoiseFactor;
            uniform float _SourceAlphaDissolveWidth;
            #endif
            #ifdef _ENABLESOURCEGLOWDISSOLVE_ON
            uniform float2 _SourceGlowDissolvePosition;
            uniform float2 _SourceGlowDissolveNoiseScale;
            uniform float _SourceGlowDissolveNoiseFactor;
            uniform float _SourceGlowDissolveFade;
            uniform float _SourceGlowDissolveWidth;
            uniform float4 _SourceGlowDissolveEdgeColor;
            uniform float _SourceGlowDissolveInvert;
            #endif
            #ifdef _ENABLEDIRECTIONALALPHAFADE_ON
            uniform float _DirectionalAlphaFadeInvert;
            uniform float _DirectionalAlphaFadeRotation;
            uniform float _DirectionalAlphaFadeFade;
            uniform float2 _DirectionalAlphaFadeNoiseScale;
            uniform float _DirectionalAlphaFadeNoiseFactor;
            uniform float _DirectionalAlphaFadeWidth;
            #endif
            #ifdef _ENABLEDIRECTIONALGLOWFADE_ON
            uniform float4 _DirectionalGlowFadeEdgeColor;
            uniform float _DirectionalGlowFadeInvert;
            uniform float _DirectionalGlowFadeRotation;
            uniform float _DirectionalGlowFadeFade;
            uniform float2 _DirectionalGlowFadeNoiseScale;
            uniform float _DirectionalGlowFadeNoiseFactor;
            uniform float _DirectionalGlowFadeWidth;
            #endif
            #ifdef _ENABLEHALFTONE_ON
            uniform float _HalftoneInvert;
            uniform float _HalftoneTiling;
            uniform float _HalftoneFade;
            uniform float2 _HalftonePosition;
            uniform float _HalftoneFadeWidth;
            #endif
            #ifdef _ENABLEADDCOLOR_ON
            uniform float4 _AddColorColor;
            uniform sampler2D _AddColorMask;
            uniform float4 _AddColorMask_ST;
            uniform float _AddColorContrast;
            uniform float _AddColorFade;
            #endif
            #ifdef _ENABLEALPHATINT_ON
            uniform float4 _AlphaTintColor;
            uniform float _AlphaTintMinAlpha;
            uniform float _AlphaTintFade;
            #endif
            #ifdef _ENABLESTRONGTINT_ON
            uniform float4 _StrongTintTint;
            uniform sampler2D _StrongTintMask;
            uniform float4 _StrongTintMask_ST;
            uniform float _StrongTintContrast;
            uniform float _StrongTintFade;
            #endif
            #ifdef _ENABLESHADOW_ON
            uniform float4 _ShadowColor;
            uniform float _ShadowFade;
            uniform float2 _ShadowOffset;
            #endif
            float3 RotateAroundAxis( float3 center, float3 original, float3 u, float angle )
            {
            	original -= center;
            	float C = cos( angle );
            	float S = sin( angle );
            	float t = 1 - C;
            	float m00 = t * u.x * u.x + C;
            	float m01 = t * u.x * u.y - S * u.z;
            	float m02 = t * u.x * u.z + S * u.y;
            	float m10 = t * u.x * u.y + S * u.z;
            	float m11 = t * u.y * u.y + C;
            	float m12 = t * u.y * u.z - S * u.x;
            	float m20 = t * u.x * u.z - S * u.y;
            	float m21 = t * u.y * u.z + S * u.x;
            	float m22 = t * u.z * u.z + C;
            	float3x3 finalMatrix = float3x3( m00, m01, m02, m10, m11, m12, m20, m21, m22 );
            	return mul( finalMatrix, original ) + center;
            }
            
            float MyCustomExpression16_g13131( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13129( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float FastNoise101_g11664( float x )
            {
            	float i = floor(x);
            	float f = frac(x);
            	float s = sign(frac(x/2.0)-0.5);
            	    
            	float k = 0.5+0.5*sin(i);
            	return s*f*(f-1.0)*((16.0*k-4.0)*f*(f-1.0)-1.0);
            }
            
            float3 mod2D289( float3 x ) { return x - floor( x * ( 1.0 / 289.0 ) ) * 289.0; }
            float2 mod2D289( float2 x ) { return x - floor( x * ( 1.0 / 289.0 ) ) * 289.0; }
            float3 permute( float3 x ) { return mod2D289( ( ( x * 34.0 ) + 1.0 ) * x ); }
            float snoise( float2 v )
            {
            	const float4 C = float4( 0.211324865405187, 0.366025403784439, -0.577350269189626, 0.024390243902439 );
            	float2 i = floor( v + dot( v, C.yy ) );
            	float2 x0 = v - i + dot( i, C.xx );
            	float2 i1;
            	i1 = ( x0.x > x0.y ) ? float2( 1.0, 0.0 ) : float2( 0.0, 1.0 );
            	float4 x12 = x0.xyxy + C.xxzz;
            	x12.xy -= i1;
            	i = mod2D289( i );
            	float3 p = permute( permute( i.y + float3( 0.0, i1.y, 1.0 ) ) + i.x + float3( 0.0, i1.x, 1.0 ) );
            	float3 m = max( 0.5 - float3( dot( x0, x0 ), dot( x12.xy, x12.xy ), dot( x12.zw, x12.zw ) ), 0.0 );
            	m = m * m;
            	m = m * m;
            	float3 x = 2.0 * frac( p * C.www ) - 1.0;
            	float3 h = abs( x ) - 0.5;
            	float3 ox = floor( x + 0.5 );
            	float3 a0 = x - ox;
            	m *= 1.79284291400159 - 0.85373472095314 * ( a0 * a0 + h * h );
            	float3 g;
            	g.x = a0.x * x0.x + h.x * x0.y;
            	g.yz = a0.yz * x12.xz + h.yz * x12.yw;
            	return 130.0 * dot( m, g );
            }
            
            float MyCustomExpression16_g13094( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13095( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13123( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13122( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13137( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13138( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13140( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13125( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13160( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float2 MyCustomExpression37_g13163( float2 ShaderPosition, float2 CurrentPosition, float2 TwiPosition, float TwiAngle, float TwiSpeed, float ShaderTime )
            {
            	// Offset from twist center
            	float2 dir = ShaderPosition - TwiPosition;
            	// Twist angle grows with distance, animated over time
            	float angle = radians(length(dir) * TwiAngle - ShaderTime * TwiSpeed);
            	// Rotation
            	float s, c;
            	sincos(angle, s, c);
            	float2 rotated = float2(dir.x * c - dir.y * s, dir.x * s + dir.y * c);
            	// Add twist offset to current position
            	return CurrentPosition + (rotated - dir);
            }
            
            float4 texturePointSmooth( sampler2D tex, float4 textureTexelSize, float2 uvs )
            {
            	float2 size;
            	size.x = textureTexelSize.z;
            	size.y = textureTexelSize.w;
            	float2 pixel = float2(1.0,1.0) / size;
            	uvs -= pixel * float2(0.5,0.5);
            	float2 uv_pixels = uvs * size;
            	float2 delta_pixel = frac(uv_pixels) - float2(0.5,0.5);
            	float2 ddxy = fwidth(uv_pixels);
            	float2 mip = log2(ddxy) - 0.5;
            	float2 clampedUV = uvs + (clamp(delta_pixel / ddxy, 0.0, 1.0) - delta_pixel) * pixel;
            	return tex2Dlod(tex, float4(clampedUV,0, min(mip.x, mip.y)));
            }
            
            float4 MyCustomExpression2_g13092( float4 InColor, int GammaSpace )
            {
            	if (GammaSpace)
            	                {
            	                    if(!IsGammaSpace())
            	                    {
            	                        InColor.rgb = UIGammaToLinear(InColor.rgb);
            	                    }
            	                }
            	return InColor;
            }
            
            float MyCustomExpression16_g13143( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13145( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13149( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float3 RGBToHSV(float3 c)
            {
            	float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
            	float4 p = lerp( float4( c.bg, K.wz ), float4( c.gb, K.xy ), step( c.b, c.g ) );
            	float4 q = lerp( float4( p.xyw, c.r ), float4( c.r, p.yzx ), step( p.x, c.r ) );
            	float d = q.x - min( q.w, q.y );
            	float e = 1.0e-10;
            	return float3( abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }
            float3 MyCustomExpression115_g13199( float3 In, float3 From, float3 To, float Fuzziness, float Range )
            {
            	float Distance = distance(From, In);
            	return lerp(To, In, saturate((Distance - Range) / max(Fuzziness, 0.001)));
            }
            
            float3 HSVToRGB( float3 c )
            {
            	float4 K = float4( 1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0 );
            	float3 p = abs( frac( c.xxx + K.xyz ) * 6.0 - K.www );
            	return c.z * lerp( K.xxx, saturate( p - K.xxx ), c.y );
            }
            
            float MyCustomExpression16_g13188( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13173( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13195( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13215( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13254( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13251( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13253( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13243( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13245( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13236( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13238( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13239( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13231( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13229( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13230( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13225( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13257( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13262( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13260( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float2 MyCustomExpression10_g13272( float2 UV, int Width, int Height, float Tile, float2 Invert )
            {
            	Tile = fmod(Tile + 0.001, Width * Height);
            	float2 tileCount = float2(1, 1) / float2(Width, Height);
            	float tileY = abs(Invert.y * Height - (floor(Tile * tileCount.x) + Invert.y * 1));
            	 float tileX = abs(Invert.x * Width - ((Tile - Width * floor(Tile * tileCount.x)) + Invert.x * 1));
            	return (UV + float2(tileX, tileY)) * tileCount;
            }
            
            float2 MyCustomExpression10_g13268( float2 UV, int Width, int Height, float Tile, float2 Invert )
            {
            	Tile = fmod(Tile + 0.001, Width * Height);
            	float2 tileCount = float2(1, 1) / float2(Width, Height);
            	float tileY = abs(Invert.y * Height - (floor(Tile * tileCount.x) + Invert.y * 1));
            	 float tileX = abs(Invert.x * Width - ((Tile - Width * floor(Tile * tileCount.x)) + Invert.x * 1));
            	return (UV + float2(tileX, tileY)) * tileCount;
            }
            
            float MyCustomExpression16_g13279( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13287( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13289( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13285( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13281( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            
            float MyCustomExpression16_g13283( float linValue )
            {
            	#ifdef UNITY_COLORSPACE_GAMMA
            	return linValue;
            	#else
            	linValue = max(linValue, 0.h);
            	return max(1.055h * pow(linValue, 0.416666667h) - 0.055h, 0.h);
            	#endif
            }
            


            v2f vert(appdata_t v )
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float2 _ZeroVector = float2(0,0);
                float2 texCoord363 = v.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
                float4 ase_positionCS = UnityObjectToClipPos( v.vertex );
                float4 screenPos = ComputeScreenPos( ase_positionCS );
                float4 ase_positionSSNorm = screenPos / screenPos.w;
                #ifdef _ENABLESCREENTILING_ON
                ase_positionSSNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_positionSSNorm.z : ase_positionSSNorm.z * 0.5 + 0.5;
                float2 appendResult16_g11656 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 staticSwitch2_g11656 = ( ( ( (( ( (ase_positionSSNorm).xy * (_ScreenParams).xy ) / ( _ScreenParams.x / 10.0 ) )).xy * _ScreenTilingScale ) + _ScreenTilingOffset ) * ( _ScreenTilingPixelsPerUnit * appendResult16_g11656 ) );
                #else
                float2 staticSwitch2_g11656 = texCoord363;
                #endif
                float3 ase_positionWS = mul( unity_ObjectToWorld, float4( ( v.vertex ).xyz, 1 ) ).xyz;
                #ifdef _ENABLEWORLDTILING_ON
                float2 appendResult16_g11657 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 staticSwitch2_g11657 = ( ( ( (ase_positionWS).xy * _WorldTilingScale ) + _WorldTilingOffset ) * ( _WorldTilingPixelsPerUnit * appendResult16_g11657 ) );
                #else
                float2 staticSwitch2_g11657 = staticSwitch2_g11656;
                #endif
                float2 originalUV460 = staticSwitch2_g11657;
                #ifdef _PIXELPERFECTUV_ON
                float2 appendResult7_g11658 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 staticSwitch449 = ( floor( ( originalUV460 * appendResult7_g11658 ) ) / appendResult7_g11658 );
                #else
                float2 staticSwitch449 = originalUV460;
                #endif
                float2 uvAfterPixelArt450 = staticSwitch449;
                #ifdef _SPRITESHEETFIX_ON
                float2 break14_g11660 = uvAfterPixelArt450;
                float2 appendResult374 = (float2(_SpriteSheetRect.x , _SpriteSheetRect.y));
                float2 spriteRectMin376 = appendResult374;
                float2 break11_g11660 = spriteRectMin376;
                float2 appendResult375 = (float2(_SpriteSheetRect.z , _SpriteSheetRect.w));
                float2 spriteRectMax377 = appendResult375;
                float2 break10_g11660 = spriteRectMax377;
                float2 break9_g11660 = float2( 0,0 );
                float2 break8_g11660 = float2( 1,1 );
                float2 appendResult15_g11660 = (float2( (break9_g11660.x + ( break14_g11660.x - break11_g11660.x ) * ( break8_g11660.x - break9_g11660.x ) / ( break10_g11660.x - break11_g11660.x ) ) ,  (break9_g11660.y + ( break14_g11660.y - break11_g11660.y ) * ( break8_g11660.y - break9_g11660.y ) / ( break10_g11660.y - break11_g11660.y ) )));
                float2 staticSwitch366 = appendResult15_g11660;
                #else
                float2 staticSwitch366 = uvAfterPixelArt450;
                #endif
                float2 fixedUV475 = staticSwitch366;
                #ifdef _ENABLESQUISH_ON
                float2 break77_g13304 = fixedUV475;
                float2 appendResult72_g13304 = (float2(( _SquishStretch * ( break77_g13304.x - 0.5 ) * _SquishFade ) , ( _SquishFade * ( break77_g13304.y + _SquishFlip ) * -_SquishSquish )));
                float2 staticSwitch198 = ( appendResult72_g13304 + _ZeroVector );
                #else
                float2 staticSwitch198 = _ZeroVector;
                #endif
                float2 temp_output_2_0_g13307 = staticSwitch198;
                #ifdef _TOGGLECUSTOMTIME_ON
                float staticSwitch44_g13133 = _TimeValue;
                #else
                float staticSwitch44_g13133 = _Time.y;
                #endif
                #ifdef _TOGGLEUNSCALEDTIME_ON
                float staticSwitch34_g13133 = UnscaledTime;
                #else
                float staticSwitch34_g13133 = staticSwitch44_g13133;
                #endif
                #ifdef _TOGGLETIMESPEED_ON
                float staticSwitch37_g13133 = ( staticSwitch34_g13133 * _TimeSpeed );
                #else
                float staticSwitch37_g13133 = staticSwitch34_g13133;
                #endif
                #ifdef _TOGGLETIMEFPS_ON
                float staticSwitch38_g13133 = ( floor( ( staticSwitch37_g13133 * _TimeFPS ) ) / _TimeFPS );
                #else
                float staticSwitch38_g13133 = staticSwitch37_g13133;
                #endif
                #ifdef _TOGGLETIMEFREQUENCY_ON
                float staticSwitch42_g13133 = ( ( sin( ( staticSwitch38_g13133 * _TimeFrequency ) ) * _TimeRange ) + 100.0 );
                #else
                float staticSwitch42_g13133 = staticSwitch38_g13133;
                #endif
                float shaderTime237 = staticSwitch42_g13133;
                float temp_output_8_0_g13307 = shaderTime237;
                #ifdef _ENABLESINEMOVE_ON
                float2 staticSwitch4_g13307 = ( ( sin( ( temp_output_8_0_g13307 * _SineMoveFrequency ) ) * _SineMoveOffset * _SineMoveFade ) + temp_output_2_0_g13307 );
                #else
                float2 staticSwitch4_g13307 = temp_output_2_0_g13307;
                #endif
                #ifdef _ENABLEVIBRATE_ON
                float temp_output_30_0_g13308 = temp_output_8_0_g13307;
                float3 rotatedValue21_g13308 = RotateAroundAxis( float3( 0,0,0 ), float3( 0,1,0 ), float3( 0,0,1 ), ( temp_output_30_0_g13308 * _VibrateRotation ) );
                float2 staticSwitch6_g13307 = ( ( sin( ( _VibrateFrequency * temp_output_30_0_g13308 ) ) * _VibrateOffset * _VibrateFade * (rotatedValue21_g13308).xy ) + staticSwitch4_g13307 );
                #else
                float2 staticSwitch6_g13307 = staticSwitch4_g13307;
                #endif
                #ifdef _ENABLESINESCALE_ON
                float2 staticSwitch10_g13307 = ( staticSwitch6_g13307 + ( (v.vertex.xyz).xy * ( ( ( sin( ( _SineScaleFrequency * temp_output_8_0_g13307 ) ) + 1.0 ) * 0.5 ) * _SineScaleFactor ) ) );
                #else
                float2 staticSwitch10_g13307 = staticSwitch6_g13307;
                #endif
                float2 temp_output_424_0 = staticSwitch10_g13307;
#ifdef _SHADERFADING_MASK
                float2 uv_FadingMask = v.texcoord.xy * _FadingMask_ST.xy + _FadingMask_ST.zw;
				#endif
#ifdef _SHADERFADING_MASK
                float4 tex2DNode3_g13132 = tex2Dlod( _FadingMask, float4( uv_FadingMask, 0, 0.0) );
				#endif
                float temp_output_4_0_g13130 = max( _FadingWidth, 0.001 );
                float2 texCoord435 = v.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
                #ifdef _PIXELPERFECTSPACE_ON
                float2 temp_output_432_0 = (_MainTex_TexelSize).zw;
                float2 staticSwitch437 = ( floor( ( texCoord435 * temp_output_432_0 ) ) / temp_output_432_0 );
                #else
                float2 staticSwitch437 = texCoord435;
                #endif
                float2 temp_output_61_0_g13134 = staticSwitch437;
                float3 ase_objectScale = float3( length( unity_ObjectToWorld[ 0 ].xyz ), length( unity_ObjectToWorld[ 1 ].xyz ), length( unity_ObjectToWorld[ 2 ].xyz ) );
                float2 texCoord23_g13134 = v.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
#ifdef _SHADERSPACE_UI_GRAPHIC
                float2 appendResult28_g13134 = (float2(_RectWidth , _RectHeight));
				#endif
                #if defined( _SHADERSPACE_UV )
                float2 staticSwitch1_g13134 = ( temp_output_61_0_g13134 / ( _PixelsPerUnit * (_MainTex_TexelSize).xy ) );
                #elif defined( _SHADERSPACE_UV_RAW )
                float2 staticSwitch1_g13134 = temp_output_61_0_g13134;
                #elif defined( _SHADERSPACE_OBJECT )
                float2 staticSwitch1_g13134 = (v.vertex.xyz).xy;
                #elif defined( _SHADERSPACE_OBJECT_SCALED )
                float2 staticSwitch1_g13134 = ( (v.vertex.xyz).xy * (ase_objectScale).xy );
                #elif defined( _SHADERSPACE_WORLD )
                float2 staticSwitch1_g13134 = (ase_positionWS).xy;
                #elif defined( _SHADERSPACE_UI_GRAPHIC )
                float2 staticSwitch1_g13134 = ( texCoord23_g13134 * ( appendResult28_g13134 / _PixelsPerUnit ) );
                #elif defined( _SHADERSPACE_SCREEN )
                float2 staticSwitch1_g13134 = ( ( (ase_positionSSNorm).xy * (_ScreenParams).xy ) / ( _ScreenParams.x / _ScreenWidthUnits ) );
                #else
                float2 staticSwitch1_g13134 = ( temp_output_61_0_g13134 / ( _PixelsPerUnit * (_MainTex_TexelSize).xy ) );
                #endif
                float2 temp_output_70_0_g13134 = ( _ShaderSpaceOffset + staticSwitch1_g13134 );
                #ifdef _SHADERSPACEPIXELATE_ON
                float2 staticSwitch63_g13134 = ( floor( ( temp_output_70_0_g13134 * _ShaderSpacePixelation ) ) / _ShaderSpacePixelation );
                #else
                float2 staticSwitch63_g13134 = temp_output_70_0_g13134;
                #endif
                float2 shaderPosition235 = staticSwitch63_g13134;
                float linValue16_g13131 = tex2Dlod( _UberNoiseTexture, float4( ( shaderPosition235 * _FadingNoiseScale ), 0, 0.0) ).r;
                float localMyCustomExpression16_g13131 = MyCustomExpression16_g13131( linValue16_g13131 );
                float clampResult14_g13130 = clamp( ( ( ( _FadingFade * ( 1.0 + temp_output_4_0_g13130 ) ) - localMyCustomExpression16_g13131 ) / temp_output_4_0_g13130 ) , 0.0 , 1.0 );
                float2 temp_output_27_0_g13128 = shaderPosition235;
                float linValue16_g13129 = tex2Dlod( _UberNoiseTexture, float4( ( temp_output_27_0_g13128 * _FadingNoiseScale ), 0, 0.0) ).r;
                float localMyCustomExpression16_g13129 = MyCustomExpression16_g13129( linValue16_g13129 );
#ifdef _SHADERFADING_SPREAD
                float clampResult3_g13128 = clamp( ( ( _FadingFade - ( distance( _FadingPosition , temp_output_27_0_g13128 ) + ( localMyCustomExpression16_g13129 * _FadingNoiseFactor ) ) ) / max( _FadingWidth, 0.001 ) ) , 0.0 , 1.0 );
				#endif
                #if defined( _SHADERFADING_NONE )
                float staticSwitch139 = _FadingFade;
                #elif defined( _SHADERFADING_FULL )
                float staticSwitch139 = _FadingFade;
                #elif defined( _SHADERFADING_MASK )
                float staticSwitch139 = ( _FadingFade * ( tex2DNode3_g13132.r * tex2DNode3_g13132.a ) );
                #elif defined( _SHADERFADING_DISSOLVE )
                float staticSwitch139 = clampResult14_g13130;
                #elif defined( _SHADERFADING_SPREAD )
                float staticSwitch139 = clampResult3_g13128;
                #else
                float staticSwitch139 = _FadingFade;
                #endif
                float fullFade123 = staticSwitch139;
                float2 lerpResult121 = lerp( float2( 0,0 ) , temp_output_424_0 , fullFade123);
                #if defined( _SHADERFADING_NONE )
                float2 staticSwitch142 = temp_output_424_0;
                #elif defined( _SHADERFADING_FULL )
                float2 staticSwitch142 = lerpResult121;
                #elif defined( _SHADERFADING_MASK )
                float2 staticSwitch142 = lerpResult121;
                #elif defined( _SHADERFADING_DISSOLVE )
                float2 staticSwitch142 = lerpResult121;
                #elif defined( _SHADERFADING_SPREAD )
                float2 staticSwitch142 = lerpResult121;
                #else
                float2 staticSwitch142 = temp_output_424_0;
                #endif
                
                OUT.ase_texcoord3 = screenPos;
                OUT.ase_texcoord4.xyz = ase_positionWS;
                
                OUT.ase_texcoord5 = v.vertex;
                
                //setting value to unused interpolator channels and avoid initialization warnings
                OUT.ase_texcoord4.w = 0;

                v.vertex.xyz += float3( staticSwitch142 ,  0.0 );

                float4 vPosition = UnityObjectToClipPos(v.vertex);
                OUT.worldPosition = v.vertex;
                OUT.vertex = vPosition;

                float2 pixelSize = vPosition.w;
                pixelSize /= float2(1, 1) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                float2 maskUV = (v.vertex.xy - clampedRect.xy) / (clampedRect.zw - clampedRect.xy);
                OUT.texcoord = v.texcoord;
                OUT.mask = float4(v.vertex.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy)));

                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN ) : SV_Target
            {
                //Round up the alpha color coming from the interpolator (to 1.0/256.0 steps)
                //The incoming alpha could have numerical instability, which makes it very sensible to
                //HDR color transparency blend, when it blends with the world's texture.
                const half alphaPrecision = half(0xff);
                const half invAlphaPrecision = half(1.0/alphaPrecision);
                IN.color.a = round(IN.color.a * alphaPrecision)*invAlphaPrecision;

                float2 texCoord363 = IN.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
                float4 screenPos = IN.ase_texcoord3;
                float4 ase_positionSSNorm = screenPos / screenPos.w;
                #ifdef _ENABLESCREENTILING_ON
                ase_positionSSNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_positionSSNorm.z : ase_positionSSNorm.z * 0.5 + 0.5;
                float2 appendResult16_g11656 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 staticSwitch2_g11656 = ( ( ( (( ( (ase_positionSSNorm).xy * (_ScreenParams).xy ) / ( _ScreenParams.x / 10.0 ) )).xy * _ScreenTilingScale ) + _ScreenTilingOffset ) * ( _ScreenTilingPixelsPerUnit * appendResult16_g11656 ) );
                #else
                float2 staticSwitch2_g11656 = texCoord363;
                #endif
                float3 ase_positionWS = IN.ase_texcoord4.xyz;
                #ifdef _ENABLEWORLDTILING_ON
                float2 appendResult16_g11657 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 staticSwitch2_g11657 = ( ( ( (ase_positionWS).xy * _WorldTilingScale ) + _WorldTilingOffset ) * ( _WorldTilingPixelsPerUnit * appendResult16_g11657 ) );
                #else
                float2 staticSwitch2_g11657 = staticSwitch2_g11656;
                #endif
                float2 originalUV460 = staticSwitch2_g11657;
                #ifdef _PIXELPERFECTUV_ON
                float2 appendResult7_g11658 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 staticSwitch449 = ( floor( ( originalUV460 * appendResult7_g11658 ) ) / appendResult7_g11658 );
                #else
                float2 staticSwitch449 = originalUV460;
                #endif
                float2 uvAfterPixelArt450 = staticSwitch449;
                #ifdef _SPRITESHEETFIX_ON
                float2 break14_g11660 = uvAfterPixelArt450;
                float2 appendResult374 = (float2(_SpriteSheetRect.x , _SpriteSheetRect.y));
                float2 spriteRectMin376 = appendResult374;
                float2 break11_g11660 = spriteRectMin376;
                float2 appendResult375 = (float2(_SpriteSheetRect.z , _SpriteSheetRect.w));
                float2 spriteRectMax377 = appendResult375;
                float2 break10_g11660 = spriteRectMax377;
                float2 break9_g11660 = float2( 0,0 );
                float2 break8_g11660 = float2( 1,1 );
                float2 appendResult15_g11660 = (float2( (break9_g11660.x + ( break14_g11660.x - break11_g11660.x ) * ( break8_g11660.x - break9_g11660.x ) / ( break10_g11660.x - break11_g11660.x ) ) ,  (break9_g11660.y + ( break14_g11660.y - break11_g11660.y ) * ( break8_g11660.y - break9_g11660.y ) / ( break10_g11660.y - break11_g11660.y ) )));
                float2 staticSwitch366 = appendResult15_g11660;
                #else
                float2 staticSwitch366 = uvAfterPixelArt450;
                #endif
                float2 fixedUV475 = staticSwitch366;
                float2 temp_output_3_0_g11663 = fixedUV475;
                #ifdef _ENABLEWIND_ON
                #ifdef _WINDLOCALWIND_ON
                float staticSwitch117_g11664 = _WindMinIntensity;
                #else
                float staticSwitch117_g11664 = WindMinIntensity;
                #endif
                #endif
                #ifdef _ENABLEWIND_ON
                #ifdef _WINDLOCALWIND_ON
                float staticSwitch118_g11664 = _WindMaxIntensity;
                #else
                float staticSwitch118_g11664 = WindMaxIntensity;
                #endif
                #endif
                float4 transform62_g11664 = mul(unity_WorldToObject,float4( 0,0,0,1 ));
                #ifdef _ENABLEWIND_ON
                #ifdef _WINDISPARALLAX_ON
                float staticSwitch111_g11664 = _WindXPosition;
                #else
                float staticSwitch111_g11664 = transform62_g11664.x;
                #endif
                #endif
                #ifdef _ENABLEWIND_ON
                #ifdef _WINDLOCALWIND_ON
                float staticSwitch113_g11664 = _WindNoiseScale;
                #else
                float staticSwitch113_g11664 = WindNoiseScale;
                #endif
                #endif
                #ifdef _TOGGLECUSTOMTIME_ON
                float staticSwitch44_g13133 = _TimeValue;
                #else
                float staticSwitch44_g13133 = _Time.y;
                #endif
                #ifdef _TOGGLEUNSCALEDTIME_ON
                float staticSwitch34_g13133 = UnscaledTime;
                #else
                float staticSwitch34_g13133 = staticSwitch44_g13133;
                #endif
                #ifdef _TOGGLETIMESPEED_ON
                float staticSwitch37_g13133 = ( staticSwitch34_g13133 * _TimeSpeed );
                #else
                float staticSwitch37_g13133 = staticSwitch34_g13133;
                #endif
                #ifdef _TOGGLETIMEFPS_ON
                float staticSwitch38_g13133 = ( floor( ( staticSwitch37_g13133 * _TimeFPS ) ) / _TimeFPS );
                #else
                float staticSwitch38_g13133 = staticSwitch37_g13133;
                #endif
                #ifdef _TOGGLETIMEFREQUENCY_ON
                float staticSwitch42_g13133 = ( ( sin( ( staticSwitch38_g13133 * _TimeFrequency ) ) * _TimeRange ) + 100.0 );
                #else
                float staticSwitch42_g13133 = staticSwitch38_g13133;
                #endif
                float shaderTime237 = staticSwitch42_g13133;
                #ifdef _ENABLEWIND_ON
                #ifdef _WINDLOCALWIND_ON
                float staticSwitch125_g11664 = ( shaderTime237 * _WindNoiseSpeed );
                #else
                float staticSwitch125_g11664 = WindTime;
                #endif
                float temp_output_50_0_g11664 = ( ( staticSwitch111_g11664 * staticSwitch113_g11664 ) + staticSwitch125_g11664 );
                float x101_g11664 = temp_output_50_0_g11664;
                float localFastNoise101_g11664 = FastNoise101_g11664( x101_g11664 );
                float2 temp_cast_0 = (temp_output_50_0_g11664).xx;
                float simplePerlin2D121_g11664 = snoise( temp_cast_0*0.5 );
                simplePerlin2D121_g11664 = simplePerlin2D121_g11664*0.5 + 0.5;
                #ifdef _WINDHIGHQUALITYNOISE_ON
                float staticSwitch123_g11664 = simplePerlin2D121_g11664;
                #else
                float staticSwitch123_g11664 = ( localFastNoise101_g11664 + 0.5 );
                #endif
                float lerpResult86_g11664 = lerp( staticSwitch117_g11664 , staticSwitch118_g11664 , staticSwitch123_g11664);
                float clampResult29_g11664 = clamp( ( ( _WindRotationWindFactor * lerpResult86_g11664 ) + _WindRotation ) , -_WindMaxRotation , _WindMaxRotation );
                float2 temp_output_1_0_g11664 = temp_output_3_0_g11663;
                float temp_output_39_0_g11664 = ( temp_output_1_0_g11664.y + _WindFlip );
                float3 appendResult43_g11664 = (float3(0.5 , -_WindFlip , 0.0));
                float2 appendResult27_g11664 = (float2(0.0 , ( _WindSquishFactor * min( ( ( _WindSquishWindFactor * abs( lerpResult86_g11664 ) ) + abs( _WindRotation ) ), _WindMaxRotation ) * temp_output_39_0_g11664 )));
                float3 rotatedValue19_g11664 = RotateAroundAxis( appendResult43_g11664, float3( ( appendResult27_g11664 + temp_output_1_0_g11664 ) ,  0.0 ), float3( 0,0,1 ), ( clampResult29_g11664 * temp_output_39_0_g11664 ) );
                float2 staticSwitch4_g11663 = (rotatedValue19_g11664).xy;
                #else
                float2 staticSwitch4_g11663 = temp_output_3_0_g11663;
                #endif
                float2 texCoord435 = IN.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
                #ifdef _PIXELPERFECTSPACE_ON
                float2 temp_output_432_0 = (_MainTex_TexelSize).zw;
                float2 staticSwitch437 = ( floor( ( texCoord435 * temp_output_432_0 ) ) / temp_output_432_0 );
                #else
                float2 staticSwitch437 = texCoord435;
                #endif
                float2 temp_output_61_0_g13134 = staticSwitch437;
                float3 ase_objectScale = float3( length( unity_ObjectToWorld[ 0 ].xyz ), length( unity_ObjectToWorld[ 1 ].xyz ), length( unity_ObjectToWorld[ 2 ].xyz ) );
                float2 texCoord23_g13134 = IN.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
#ifdef _SHADERSPACE_UI_GRAPHIC
                float2 appendResult28_g13134 = (float2(_RectWidth , _RectHeight));
				#endif
                #if defined( _SHADERSPACE_UV )
                float2 staticSwitch1_g13134 = ( temp_output_61_0_g13134 / ( _PixelsPerUnit * (_MainTex_TexelSize).xy ) );
                #elif defined( _SHADERSPACE_UV_RAW )
                float2 staticSwitch1_g13134 = temp_output_61_0_g13134;
                #elif defined( _SHADERSPACE_OBJECT )
                float2 staticSwitch1_g13134 = (IN.ase_texcoord5.xyz).xy;
                #elif defined( _SHADERSPACE_OBJECT_SCALED )
                float2 staticSwitch1_g13134 = ( (IN.ase_texcoord5.xyz).xy * (ase_objectScale).xy );
                #elif defined( _SHADERSPACE_WORLD )
                float2 staticSwitch1_g13134 = (ase_positionWS).xy;
                #elif defined( _SHADERSPACE_UI_GRAPHIC )
                float2 staticSwitch1_g13134 = ( texCoord23_g13134 * ( appendResult28_g13134 / _PixelsPerUnit ) );
                #elif defined( _SHADERSPACE_SCREEN )
                float2 staticSwitch1_g13134 = ( ( (ase_positionSSNorm).xy * (_ScreenParams).xy ) / ( _ScreenParams.x / _ScreenWidthUnits ) );
                #else
                float2 staticSwitch1_g13134 = ( temp_output_61_0_g13134 / ( _PixelsPerUnit * (_MainTex_TexelSize).xy ) );
                #endif
                float2 temp_output_70_0_g13134 = ( _ShaderSpaceOffset + staticSwitch1_g13134 );
                #ifdef _SHADERSPACEPIXELATE_ON
                float2 staticSwitch63_g13134 = ( floor( ( temp_output_70_0_g13134 * _ShaderSpacePixelation ) ) / _ShaderSpacePixelation );
                #else
                float2 staticSwitch63_g13134 = temp_output_70_0_g13134;
                #endif
                float2 shaderPosition235 = staticSwitch63_g13134;
                #ifdef _ENABLEFULLDISTORTION_ON
                float2 temp_output_195_0_g13093 = shaderPosition235;
                float linValue16_g13094 = tex2D( _UberNoiseTexture, ( temp_output_195_0_g13093 * _FullDistortionNoiseScale ) ).r;
                float localMyCustomExpression16_g13094 = MyCustomExpression16_g13094( linValue16_g13094 );
                float linValue16_g13095 = tex2D( _UberNoiseTexture, ( ( temp_output_195_0_g13093 + float2( 0.321,0.321 ) ) * _FullDistortionNoiseScale ) ).r;
                float localMyCustomExpression16_g13095 = MyCustomExpression16_g13095( linValue16_g13095 );
                float2 appendResult189_g13093 = (float2(( localMyCustomExpression16_g13094 - 0.5 ) , ( localMyCustomExpression16_g13095 - 0.5 )));
                float2 staticSwitch83 = ( staticSwitch4_g11663 + ( ( 1.0 - _FullDistortionFade ) * appendResult189_g13093 * _FullDistortionDistortion ) );
                #else
                float2 staticSwitch83 = staticSwitch4_g11663;
                #endif
                #ifdef _ENABLEDIRECTIONALDISTORTION_ON
                float2 temp_output_182_0_g13121 = shaderPosition235;
                float linValue16_g13123 = tex2D( _UberNoiseTexture, ( temp_output_182_0_g13121 * _DirectionalDistortionDistortionScale ) ).r;
                float localMyCustomExpression16_g13123 = MyCustomExpression16_g13123( linValue16_g13123 );
                float3 rotatedValue168_g13121 = RotateAroundAxis( float3( 0,0,0 ), float3( _DirectionalDistortionDistortion ,  0.0 ), float3( 0,0,1 ), ( ( ( localMyCustomExpression16_g13123 - 0.5 ) * 2.0 * _DirectionalDistortionRandomDirection ) * UNITY_PI ) );
                float3 rotatedValue136_g13121 = RotateAroundAxis( float3( 0,0,0 ), float3( temp_output_182_0_g13121 ,  0.0 ), float3( 0,0,1 ), ( ( ( _DirectionalDistortionRotation / 180.0 ) + -0.25 ) * UNITY_PI ) );
                float3 break130_g13121 = rotatedValue136_g13121;
                float linValue16_g13122 = tex2D( _UberNoiseTexture, ( temp_output_182_0_g13121 * _DirectionalDistortionNoiseScale ) ).r;
                float localMyCustomExpression16_g13122 = MyCustomExpression16_g13122( linValue16_g13122 );
                float clampResult154_g13121 = clamp( ( ( break130_g13121.x + break130_g13121.y + _DirectionalDistortionFade + ( localMyCustomExpression16_g13122 * _DirectionalDistortionNoiseFactor ) ) / max( _DirectionalDistortionWidth, 0.001 ) ) , 0.0 , 1.0 );
                float2 staticSwitch82 = ( staticSwitch83 + ( (rotatedValue168_g13121).xy * ( 1.0 - (( _DirectionalDistortionInvert )?( ( 1.0 - clampResult154_g13121 ) ):( clampResult154_g13121 )) ) ) );
                #else
                float2 staticSwitch82 = staticSwitch83;
                #endif
                #ifdef _ENABLEHOLOGRAM_ON
                float temp_output_81_0_g13135 = 0.5;
                float temp_output_8_0_g13135 = ( ( ( shaderTime237 * ( _HologramDistortionSpeed * temp_output_81_0_g13135 * 0.2 ) ) + ase_positionSSNorm.y ) / temp_output_81_0_g13135 );
                float2 temp_cast_4 = (temp_output_8_0_g13135).xx;
                float2 temp_cast_5 = (_HologramDistortionDensity).xx;
                float linValue16_g13137 = tex2D( _UberNoiseTexture, ( temp_cast_4 * temp_cast_5 ) ).r;
                float localMyCustomExpression16_g13137 = MyCustomExpression16_g13137( linValue16_g13137 );
                float clampResult75_g13135 = clamp( localMyCustomExpression16_g13137 , 0.075 , 0.6 );
                float2 temp_cast_6 = (temp_output_8_0_g13135).xx;
                float2 temp_cast_7 = (_HologramDistortionScale).xx;
                float linValue16_g13138 = tex2D( _UberNoiseTexture, ( temp_cast_6 * temp_cast_7 ) ).r;
                float localMyCustomExpression16_g13138 = MyCustomExpression16_g13138( linValue16_g13138 );
                float2 appendResult10_g13136 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 appendResult2_g13136 = (float2(1.0 , ( _MainTex_TexelSize.z / _MainTex_TexelSize.w )));
                #ifdef _RESIZABLETEXTURE_ON
                float2 staticSwitch9_g13136 = appendResult2_g13136;
                #else
                float2 staticSwitch9_g13136 = ( float2( 100,100 ) / appendResult10_g13136 );
                #endif
                float hologramFade182 = _HologramFade;
                float2 appendResult44_g13135 = (float2(( ( ( clampResult75_g13135 * ( localMyCustomExpression16_g13138 - 0.5 ) ) * _HologramDistortionOffset * staticSwitch9_g13136.x ) * hologramFade182 ) , 0.0));
                float2 staticSwitch59 = ( staticSwitch82 + appendResult44_g13135 );
                #else
                float2 staticSwitch59 = staticSwitch82;
                #endif
                #ifdef _ENABLEGLITCH_ON
                float2 temp_output_18_0_g13124 = shaderPosition235;
                float2 glitchPosition154 = temp_output_18_0_g13124;
                float linValue16_g13140 = tex2D( _UberNoiseTexture, ( ( glitchPosition154 + ( _GlitchDistortionSpeed * shaderTime237 ) ) * _GlitchDistortionScale ) ).r;
                float localMyCustomExpression16_g13140 = MyCustomExpression16_g13140( linValue16_g13140 );
                float linValue16_g13125 = tex2D( _UberNoiseTexture, ( ( temp_output_18_0_g13124 + ( _GlitchMaskSpeed * shaderTime237 ) ) * _GlitchMaskScale ) ).r;
                float localMyCustomExpression16_g13125 = MyCustomExpression16_g13125( linValue16_g13125 );
                float glitchFade152 = ( max( localMyCustomExpression16_g13125, _GlitchMaskMin ) * _GlitchFade );
                float2 staticSwitch62 = ( staticSwitch59 + ( ( localMyCustomExpression16_g13140 - 0.5 ) * _GlitchDistortion * glitchFade152 ) );
                #else
                float2 staticSwitch62 = staticSwitch59;
                #endif
                float2 temp_output_1_0_g13151 = staticSwitch62;
                float2 temp_output_26_0_g13151 = shaderPosition235;
                float temp_output_25_0_g13151 = shaderTime237;
                #ifdef _ENABLEUVDISTORT_ON
                float linValue16_g13160 = tex2D( _UberNoiseTexture, ( ( temp_output_26_0_g13151 + ( _UVDistortSpeed * temp_output_25_0_g13151 ) ) * _UVDistortNoiseScale ) ).r;
                float localMyCustomExpression16_g13160 = MyCustomExpression16_g13160( linValue16_g13160 );
                float2 lerpResult21_g13157 = lerp( _UVDistortFrom , _UVDistortTo , localMyCustomExpression16_g13160);
                float2 appendResult10_g13159 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 appendResult2_g13159 = (float2(1.0 , ( _MainTex_TexelSize.z / _MainTex_TexelSize.w )));
                #ifdef _RESIZABLETEXTURE_ON
                float2 staticSwitch9_g13159 = appendResult2_g13159;
                #else
                float2 staticSwitch9_g13159 = ( float2( 100,100 ) / appendResult10_g13159 );
                #endif
                float2 uv_UVDistortMask3_g13158 = IN.texcoord.xy;
                float4 tex2DNode3_g13158 = tex2D( _UVDistortMask, uv_UVDistortMask3_g13158 );
                #ifdef _UVDISTORTMASKTOGGLE_ON
                float staticSwitch29_g13157 = ( _UVDistortFade * ( tex2DNode3_g13158.r * tex2DNode3_g13158.a ) );
                #else
                float staticSwitch29_g13157 = _UVDistortFade;
                #endif
                float2 staticSwitch5_g13151 = ( temp_output_1_0_g13151 + ( lerpResult21_g13157 * staticSwitch9_g13159 * staticSwitch29_g13157 ) );
                #else
                float2 staticSwitch5_g13151 = temp_output_1_0_g13151;
                #endif
                #ifdef _ENABLESQUEEZE_ON
                float2 temp_output_1_0_g13156 = staticSwitch5_g13151;
                float2 staticSwitch7_g13151 = ( temp_output_1_0_g13156 + ( ( temp_output_1_0_g13156 - _SqueezeCenter ) * pow( distance( temp_output_1_0_g13156 , _SqueezeCenter ) , _SqueezePower ) * _SqueezeScale * _SqueezeFade ) );
                #else
                float2 staticSwitch7_g13151 = staticSwitch5_g13151;
                #endif
                #ifdef _ENABLESINEROTATE_ON
                float3 rotatedValue36_g13155 = RotateAroundAxis( float3( _SineRotatePivot ,  0.0 ), float3( staticSwitch7_g13151 ,  0.0 ), float3( 0,0,1 ), ( sin( ( temp_output_25_0_g13151 * _SineRotateFrequency ) ) * ( ( _SineRotateAngle / 360.0 ) * UNITY_PI ) * _SineRotateFade ) );
                float2 staticSwitch9_g13151 = (rotatedValue36_g13155).xy;
                #else
                float2 staticSwitch9_g13151 = staticSwitch7_g13151;
                #endif
                #ifdef _ENABLEUVROTATE_ON
                float3 rotatedValue8_g13154 = RotateAroundAxis( float3( _UVRotatePivot ,  0.0 ), float3( staticSwitch9_g13151 ,  0.0 ), float3( 0,0,1 ), ( temp_output_25_0_g13151 * _UVRotateSpeed * UNITY_PI ) );
                float2 staticSwitch16_g13151 = (rotatedValue8_g13154).xy;
                #else
                float2 staticSwitch16_g13151 = staticSwitch9_g13151;
                #endif
                #ifdef _ENABLEUVSCROLL_ON
                float2 staticSwitch14_g13151 = ( ( _UVScrollSpeed * temp_output_25_0_g13151 ) + staticSwitch16_g13151 );
                #else
                float2 staticSwitch14_g13151 = staticSwitch16_g13151;
                #endif
                #ifdef _ENABLEPIXELATE_ON
                float2 appendResult35_g13162 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 MultFactor30_g13162 = ( ( _PixelatePixelDensity * ( appendResult35_g13162 / _PixelatePixelsPerUnit ) ) * ( 1.0 / max( _PixelateFade, 1E-05 ) ) );
                float2 clampResult46_g13162 = clamp( ( floor( ( MultFactor30_g13162 * ( staticSwitch14_g13151 + ( float2( 0.5,0.5 ) / MultFactor30_g13162 ) ) ) ) / MultFactor30_g13162 ) , float2( 0,0 ) , float2( 1,1 ) );
                float2 staticSwitch4_g13151 = clampResult46_g13162;
                #else
                float2 staticSwitch4_g13151 = staticSwitch14_g13151;
                #endif
                #ifdef _ENABLEUVSCALE_ON
                float2 staticSwitch24_g13151 = ( ( ( staticSwitch4_g13151 - _UVScalePivot ) / _UVScaleScale ) + _UVScalePivot );
                #else
                float2 staticSwitch24_g13151 = staticSwitch4_g13151;
                #endif
                float2 temp_output_1_0_g13161 = staticSwitch24_g13151;
                #ifdef _ENABLEWIGGLE_ON
                float temp_output_7_0_g13161 = ( sin( ( _WiggleFrequency * ( temp_output_26_0_g13151.y + ( _WiggleSpeed * temp_output_25_0_g13151 ) ) ) ) * _WiggleOffset * _WiggleFade );
                #ifdef _WIGGLEFIXEDGROUNDTOGGLE_ON
                float staticSwitch18_g13161 = ( temp_output_7_0_g13161 * temp_output_1_0_g13161.y );
                #else
                float staticSwitch18_g13161 = temp_output_7_0_g13161;
                #endif
                float2 appendResult12_g13161 = (float2(staticSwitch18_g13161 , 0.0));
                float2 staticSwitch13_g13161 = ( temp_output_1_0_g13161 + appendResult12_g13161 );
                #else
                float2 staticSwitch13_g13161 = temp_output_1_0_g13161;
                #endif
                float2 temp_output_1_0_g13163 = staticSwitch13_g13161;
                #ifdef _ENABLESWIRL_ON
                float2 ShaderPosition37_g13163 = temp_output_1_0_g13163;
                float2 CurrentPosition37_g13163 = temp_output_1_0_g13163;
                float2 TwiPosition37_g13163 = _SwirlPivot;
                float TwiAngle37_g13163 = _SwirlAngle;
                float TwiSpeed37_g13163 = _SwirlSpeed;
                float ShaderTime37_g13163 = temp_output_25_0_g13151;
                float2 localMyCustomExpression37_g13163 = MyCustomExpression37_g13163( ShaderPosition37_g13163 , CurrentPosition37_g13163 , TwiPosition37_g13163 , TwiAngle37_g13163 , TwiSpeed37_g13163 , ShaderTime37_g13163 );
                float2 staticSwitch29_g13163 = localMyCustomExpression37_g13163;
                #else
                float2 staticSwitch29_g13163 = temp_output_1_0_g13163;
                #endif
                float2 temp_output_484_0 = staticSwitch29_g13163;
                float2 texCoord131 = IN.texcoord.xy * float2( 1,1 ) + float2( 0,0 );
#ifdef _SHADERFADING_MASK
                float2 uv_FadingMask = IN.texcoord.xy * _FadingMask_ST.xy + _FadingMask_ST.zw;
				#endif
#ifdef _SHADERFADING_MASK
                float4 tex2DNode3_g13132 = tex2D( _FadingMask, uv_FadingMask );
				#endif
                float temp_output_4_0_g13130 = max( _FadingWidth, 0.001 );
                float linValue16_g13131 = tex2D( _UberNoiseTexture, ( shaderPosition235 * _FadingNoiseScale ) ).r;
                float localMyCustomExpression16_g13131 = MyCustomExpression16_g13131( linValue16_g13131 );
                float clampResult14_g13130 = clamp( ( ( ( _FadingFade * ( 1.0 + temp_output_4_0_g13130 ) ) - localMyCustomExpression16_g13131 ) / temp_output_4_0_g13130 ) , 0.0 , 1.0 );
                float2 temp_output_27_0_g13128 = shaderPosition235;
                float linValue16_g13129 = tex2D( _UberNoiseTexture, ( temp_output_27_0_g13128 * _FadingNoiseScale ) ).r;
                float localMyCustomExpression16_g13129 = MyCustomExpression16_g13129( linValue16_g13129 );
#ifdef _SHADERFADING_SPREAD
                float clampResult3_g13128 = clamp( ( ( _FadingFade - ( distance( _FadingPosition , temp_output_27_0_g13128 ) + ( localMyCustomExpression16_g13129 * _FadingNoiseFactor ) ) ) / max( _FadingWidth, 0.001 ) ) , 0.0 , 1.0 );
				#endif
                #if defined( _SHADERFADING_NONE )
                float staticSwitch139 = _FadingFade;
                #elif defined( _SHADERFADING_FULL )
                float staticSwitch139 = _FadingFade;
                #elif defined( _SHADERFADING_MASK )
                float staticSwitch139 = ( _FadingFade * ( tex2DNode3_g13132.r * tex2DNode3_g13132.a ) );
                #elif defined( _SHADERFADING_DISSOLVE )
                float staticSwitch139 = clampResult14_g13130;
                #elif defined( _SHADERFADING_SPREAD )
                float staticSwitch139 = clampResult3_g13128;
                #else
                float staticSwitch139 = _FadingFade;
                #endif
                float fullFade123 = staticSwitch139;
                float2 lerpResult130 = lerp( texCoord131 , temp_output_484_0 , fullFade123);
                #if defined( _SHADERFADING_NONE )
                float2 staticSwitch145 = temp_output_484_0;
                #elif defined( _SHADERFADING_FULL )
                float2 staticSwitch145 = lerpResult130;
                #elif defined( _SHADERFADING_MASK )
                float2 staticSwitch145 = lerpResult130;
                #elif defined( _SHADERFADING_DISSOLVE )
                float2 staticSwitch145 = lerpResult130;
                #elif defined( _SHADERFADING_SPREAD )
                float2 staticSwitch145 = lerpResult130;
                #else
                float2 staticSwitch145 = temp_output_484_0;
                #endif
                #ifdef _TILINGFIX_ON
                float2 staticSwitch485 = ( ( ( staticSwitch145 % float2( 1,1 ) ) + float2( 1,1 ) ) % float2( 1,1 ) );
                #else
                float2 staticSwitch485 = staticSwitch145;
                #endif
                #ifdef _SPRITESHEETFIX_ON
                float2 break14_g13164 = staticSwitch485;
                float2 break11_g13164 = float2( 0,0 );
                float2 break10_g13164 = float2( 1,1 );
                float2 break9_g13164 = spriteRectMin376;
                float2 break8_g13164 = spriteRectMax377;
                float2 appendResult15_g13164 = (float2( (break9_g13164.x + ( break14_g13164.x - break11_g13164.x ) * ( break8_g13164.x - break9_g13164.x ) / ( break10_g13164.x - break11_g13164.x ) ) ,  (break9_g13164.y + ( break14_g13164.y - break11_g13164.y ) * ( break8_g13164.y - break9_g13164.y ) / ( break10_g13164.y - break11_g13164.y ) )));
                float2 staticSwitch371 = min( max( appendResult15_g13164, spriteRectMin376 ), spriteRectMax377 );
                #else
                float2 staticSwitch371 = staticSwitch485;
                #endif
                #ifdef _PIXELPERFECTUV_ON
                float2 appendResult7_g13218 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 staticSwitch427 = ( originalUV460 + ( floor( ( ( staticSwitch371 - uvAfterPixelArt450 ) * appendResult7_g13218 ) ) / appendResult7_g13218 ) );
                #else
                float2 staticSwitch427 = staticSwitch371;
                #endif
                float2 finalUV146 = staticSwitch427;
                float2 temp_output_1_0_g13096 = finalUV146;
                #ifdef _ENABLESMOOTHPIXELART_ON
                sampler2D tex3_g13097 = _MainTex;
                float4 textureTexelSize3_g13097 = _MainTex_TexelSize;
                float2 uvs3_g13097 = temp_output_1_0_g13096;
                float4 localtexturePointSmooth3_g13097 = texturePointSmooth( tex3_g13097 , textureTexelSize3_g13097 , uvs3_g13097 );
                float4 staticSwitch8_g13096 = localtexturePointSmooth3_g13097;
                #else
                float4 staticSwitch8_g13096 = tex2D( _MainTex, temp_output_1_0_g13096 );
                #endif
                #ifdef _ENABLEGAUSSIANBLUR_ON
                float temp_output_10_0_g13098 = ( _GaussianBlurOffset * _GaussianBlurFade * 0.005 );
                float temp_output_2_0_g13108 = temp_output_10_0_g13098;
                float2 appendResult16_g13108 = (float2(temp_output_2_0_g13108 , 0.0));
                float2 appendResult25_g13110 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13110 = ( appendResult16_g13108 * appendResult25_g13110 );
                float2 temp_output_7_0_g13098 = temp_output_1_0_g13096;
                float2 temp_output_1_0_g13108 = ( temp_output_7_0_g13098 + ( temp_output_10_0_g13098 * float2( 1,1 ) ) );
                float2 temp_output_1_0_g13110 = temp_output_1_0_g13108;
                float2 appendResult17_g13108 = (float2(0.0 , temp_output_2_0_g13108));
                float2 appendResult25_g13109 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13109 = ( appendResult17_g13108 * appendResult25_g13109 );
                float2 temp_output_1_0_g13109 = temp_output_1_0_g13108;
                float temp_output_2_0_g13099 = temp_output_10_0_g13098;
                float2 appendResult16_g13099 = (float2(temp_output_2_0_g13099 , 0.0));
                float2 appendResult25_g13101 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13101 = ( appendResult16_g13099 * appendResult25_g13101 );
                float2 temp_output_1_0_g13099 = ( temp_output_7_0_g13098 + ( temp_output_10_0_g13098 * float2( -1,1 ) ) );
                float2 temp_output_1_0_g13101 = temp_output_1_0_g13099;
                float2 appendResult17_g13099 = (float2(0.0 , temp_output_2_0_g13099));
                float2 appendResult25_g13100 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13100 = ( appendResult17_g13099 * appendResult25_g13100 );
                float2 temp_output_1_0_g13100 = temp_output_1_0_g13099;
                float temp_output_2_0_g13105 = temp_output_10_0_g13098;
                float2 appendResult16_g13105 = (float2(temp_output_2_0_g13105 , 0.0));
                float2 appendResult25_g13107 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13107 = ( appendResult16_g13105 * appendResult25_g13107 );
                float2 temp_output_1_0_g13105 = ( temp_output_7_0_g13098 + ( temp_output_10_0_g13098 * float2( -1,-1 ) ) );
                float2 temp_output_1_0_g13107 = temp_output_1_0_g13105;
                float2 appendResult17_g13105 = (float2(0.0 , temp_output_2_0_g13105));
                float2 appendResult25_g13106 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13106 = ( appendResult17_g13105 * appendResult25_g13106 );
                float2 temp_output_1_0_g13106 = temp_output_1_0_g13105;
                float temp_output_2_0_g13102 = temp_output_10_0_g13098;
                float2 appendResult16_g13102 = (float2(temp_output_2_0_g13102 , 0.0));
                float2 appendResult25_g13104 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13104 = ( appendResult16_g13102 * appendResult25_g13104 );
                float2 temp_output_1_0_g13102 = ( temp_output_7_0_g13098 + ( temp_output_10_0_g13098 * float2( 1,-1 ) ) );
                float2 temp_output_1_0_g13104 = temp_output_1_0_g13102;
                float2 appendResult17_g13102 = (float2(0.0 , temp_output_2_0_g13102));
                float2 appendResult25_g13103 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13103 = ( appendResult17_g13102 * appendResult25_g13103 );
                float2 temp_output_1_0_g13103 = temp_output_1_0_g13102;
                float4 staticSwitch3_g13096 = ( ( ( ( tex2D( _MainTex, ( temp_output_26_0_g13110 + temp_output_1_0_g13110 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13110 + temp_output_1_0_g13110 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13109 + temp_output_1_0_g13109 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13109 + temp_output_1_0_g13109 ) ) ) ) + ( ( tex2D( _MainTex, ( temp_output_26_0_g13101 + temp_output_1_0_g13101 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13101 + temp_output_1_0_g13101 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13100 + temp_output_1_0_g13100 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13100 + temp_output_1_0_g13100 ) ) ) ) + ( ( tex2D( _MainTex, ( temp_output_26_0_g13107 + temp_output_1_0_g13107 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13107 + temp_output_1_0_g13107 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13106 + temp_output_1_0_g13106 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13106 + temp_output_1_0_g13106 ) ) ) ) + ( ( tex2D( _MainTex, ( temp_output_26_0_g13104 + temp_output_1_0_g13104 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13104 + temp_output_1_0_g13104 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13103 + temp_output_1_0_g13103 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13103 + temp_output_1_0_g13103 ) ) ) ) ) * 0.0625 );
                #else
                float4 staticSwitch3_g13096 = staticSwitch8_g13096;
                #endif
                #ifdef _ENABLESHARPEN_ON
                float2 temp_output_1_0_g13111 = temp_output_1_0_g13096;
                float4 tex2DNode4_g13111 = tex2D( _MainTex, temp_output_1_0_g13111 );
                float temp_output_2_0_g13112 = _SharpenOffset;
                float2 appendResult16_g13112 = (float2(temp_output_2_0_g13112 , 0.0));
                float2 appendResult25_g13114 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13114 = ( appendResult16_g13112 * appendResult25_g13114 );
                float2 temp_output_1_0_g13112 = temp_output_1_0_g13111;
                float2 temp_output_1_0_g13114 = temp_output_1_0_g13112;
                float2 appendResult17_g13112 = (float2(0.0 , temp_output_2_0_g13112));
                float2 appendResult25_g13113 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13113 = ( appendResult17_g13112 * appendResult25_g13113 );
                float2 temp_output_1_0_g13113 = temp_output_1_0_g13112;
                float4 break22_g13111 = ( tex2DNode4_g13111 - ( ( ( ( ( tex2D( _MainTex, ( temp_output_26_0_g13114 + temp_output_1_0_g13114 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13114 + temp_output_1_0_g13114 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13113 + temp_output_1_0_g13113 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13113 + temp_output_1_0_g13113 ) ) ) ) / 4.0 ) - tex2DNode4_g13111 ) * ( _SharpenFactor * _SharpenFade ) ) );
                float clampResult23_g13111 = clamp( break22_g13111.a , 0.0 , 1.0 );
                float4 appendResult24_g13111 = (float4(break22_g13111.r , break22_g13111.g , break22_g13111.b , clampResult23_g13111));
                float4 staticSwitch12_g13096 = appendResult24_g13111;
                #else
                float4 staticSwitch12_g13096 = staticSwitch3_g13096;
                #endif
                float4 temp_output_65_0_g13116 = staticSwitch12_g13096;
                #ifdef _ENABLEMOTIONBLUR_ON
                float2 temp_output_54_0_g13116 = ( _MotionBlurOffset * _MotionBlurFade );
                float2 appendResult25_g13118 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13118 = ( temp_output_54_0_g13116 * appendResult25_g13118 );
                float2 temp_output_7_0_g13116 = temp_output_1_0_g13096;
                float2 temp_output_1_0_g13118 = temp_output_7_0_g13116;
                float2 appendResult25_g13117 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13117 = ( ( temp_output_54_0_g13116 * float2( 2,2 ) ) * appendResult25_g13117 );
                float2 temp_output_1_0_g13117 = temp_output_7_0_g13116;
                float2 appendResult25_g13119 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13119 = ( ( temp_output_54_0_g13116 * float2( 3,3 ) ) * appendResult25_g13119 );
                float2 temp_output_1_0_g13119 = temp_output_7_0_g13116;
                float2 appendResult25_g13120 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float2 temp_output_26_0_g13120 = ( ( temp_output_54_0_g13116 * float2( 4,4 ) ) * appendResult25_g13120 );
                float2 temp_output_1_0_g13120 = temp_output_7_0_g13116;
                float4 lerpResult67_g13116 = lerp( temp_output_65_0_g13116 , ( ( ( tex2D( _MainTex, ( temp_output_26_0_g13118 + temp_output_1_0_g13118 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13118 + temp_output_1_0_g13118 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13117 + temp_output_1_0_g13117 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13117 + temp_output_1_0_g13117 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13119 + temp_output_1_0_g13119 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13119 + temp_output_1_0_g13119 ) ) ) + ( tex2D( _MainTex, ( temp_output_26_0_g13120 + temp_output_1_0_g13120 ) ) + tex2D( _MainTex, ( -temp_output_26_0_g13120 + temp_output_1_0_g13120 ) ) ) ) / 8.0 ) , _MotionBlurFade);
                float4 staticSwitch66_g13116 = lerpResult67_g13116;
                #else
                float4 staticSwitch66_g13116 = temp_output_65_0_g13116;
                #endif
                float4 temp_output_32_0_g13115 = staticSwitch66_g13116;
                #ifdef _ENABLECHROMATICABERRATION_ON
                float2 temp_output_1_0_g13115 = temp_output_1_0_g13096;
                float4 tex2DNode31_g13115 = tex2D( _MainTex, ( temp_output_1_0_g13115 + min( ( float2( 0,0.01414214 ) * _ChromaticAberrationOffset ), float2( 1,1 ) ) ) );
                float4 tex2DNode36_g13115 = tex2D( _MainTex, ( min( ( float2( 0.01,-0.01 ) * _ChromaticAberrationOffset ), float2( 1,1 ) ) + temp_output_1_0_g13115 ) );
                float2 appendResult46_g13115 = (float2(_MainTex_TexelSize.x , _MainTex_TexelSize.y));
                float4 tex2DNode37_g13115 = tex2D( _MainTex, ( min( appendResult46_g13115, ( float2( -0.01,-0.01 ) * _ChromaticAberrationOffset ) ) + temp_output_1_0_g13115 ) );
                float4 appendResult39_g13115 = (float4(tex2DNode31_g13115.r , tex2DNode36_g13115.g , tex2DNode37_g13115.b , ( ( tex2DNode31_g13115.a + tex2DNode36_g13115.a + tex2DNode37_g13115.a ) / 3.0 )));
                float4 lerpResult42_g13115 = lerp( temp_output_32_0_g13115 , appendResult39_g13115 , _ChromaticAberrationFade);
                float4 staticSwitch44_g13115 = lerpResult42_g13115;
                #else
                float4 staticSwitch44_g13115 = temp_output_32_0_g13115;
                #endif
                float4 temp_output_1_0_g13126 = staticSwitch44_g13115;
                #ifdef _ISTEXT_ON
                float4 appendResult6_g13126 = (float4(1.0 , 1.0 , 1.0 , temp_output_1_0_g13126.a));
                float4 staticSwitch2_g13126 = appendResult6_g13126;
                #else
                float4 staticSwitch2_g13126 = temp_output_1_0_g13126;
                #endif
                #ifdef _ISTEXTMESHPRO_ON
                float4 break8_g13126 = staticSwitch2_g13126;
                float clampResult14_g13126 = clamp( ( ( break8_g13126.a + _TMPThickness ) * ( _TMPSmoothness / ( 1.0 + _TMPThickness ) ) ) , 0.0 , 1.0 );
                float4 appendResult13_g13126 = (float4(break8_g13126.r , break8_g13126.g , break8_g13126.b , clampResult14_g13126));
                float4 staticSwitch3_g13126 = appendResult13_g13126;
                #else
                float4 staticSwitch3_g13126 = staticSwitch2_g13126;
                #endif
                float4 temp_output_494_0 = staticSwitch3_g13126;
                float4 temp_output_1_0_g13127 = temp_output_494_0;
                float4 InColor2_g13092 = IN.color;
                int GammaSpace2_g13092 = _UIVertexColorAlwaysGammaSpace;
                float4 localMyCustomExpression2_g13092 = MyCustomExpression2_g13092( InColor2_g13092 , GammaSpace2_g13092 );
                float4 UIVertexColor501 = localMyCustomExpression2_g13092;
                #ifdef _VERTEXTINTFIRST_ON
                float4 appendResult8_g13127 = (float4(( (temp_output_1_0_g13127).rgb * (UIVertexColor501).rgb ) , temp_output_1_0_g13127.a));
                float4 staticSwitch354 = appendResult8_g13127;
                #else
                float4 staticSwitch354 = temp_output_494_0;
                #endif
                float4 originalColor191 = staticSwitch354;
                float4 temp_output_1_0_g13141 = originalColor191;
                float4 temp_output_1_0_g13142 = temp_output_1_0_g13141;
                float2 temp_output_7_0_g13141 = finalUV146;
                #ifdef _ENABLESMOKE_ON
                float2 temp_output_43_0_g13142 = temp_output_7_0_g13141;
                float2 temp_cast_21 = (_SmokeNoiseScale).xx;
                float linValue16_g13143 = tex2D( _UberNoiseTexture, ( ( ( IN.color.r * (( _SmokeVertexSeed )?( 5.0 ):( 0.0 )) ) + temp_output_43_0_g13142 ) * temp_cast_21 ) ).r;
                float localMyCustomExpression16_g13143 = MyCustomExpression16_g13143( linValue16_g13143 );
                float clampResult28_g13142 = clamp( ( ( ( localMyCustomExpression16_g13143 - 1.0 ) * _SmokeNoiseFactor ) + ( ( ( IN.color.a / 2.5 ) - distance( temp_output_43_0_g13142 , float2( 0.5,0.5 ) ) ) * 2.5 * _SmokeSmoothness ) ) , 0.0 , 1.0 );
                float3 lerpResult34_g13142 = lerp( (temp_output_1_0_g13142).rgb , float3( 0,0,0 ) , ( ( 1.0 - clampResult28_g13142 ) * _SmokeDarkEdge ));
                float4 appendResult31_g13142 = (float4(lerpResult34_g13142 , ( clampResult28_g13142 * _SmokeAlpha * temp_output_1_0_g13142.a )));
                float4 staticSwitch2_g13141 = appendResult31_g13142;
                #else
                float4 staticSwitch2_g13141 = temp_output_1_0_g13141;
                #endif
                #ifdef _ENABLECUSTOMFADE_ON
                float4 temp_output_1_0_g13144 = staticSwitch2_g13141;
                float2 temp_output_57_0_g13144 = temp_output_7_0_g13141;
                float4 tex2DNode3_g13144 = tex2D( _CustomFadeFadeMask, temp_output_57_0_g13144 );
                float linValue16_g13145 = tex2D( _UberNoiseTexture, ( temp_output_57_0_g13144 * _CustomFadeNoiseScale ) ).r;
                float localMyCustomExpression16_g13145 = MyCustomExpression16_g13145( linValue16_g13145 );
                float clampResult37_g13144 = clamp( ( ( ( IN.color.a * 2.0 ) - 1.0 ) + ( tex2DNode3_g13144.r + ( localMyCustomExpression16_g13145 * _CustomFadeNoiseFactor ) ) ) , 0.0 , 1.0 );
                float4 appendResult13_g13144 = (float4((temp_output_1_0_g13144).rgb , ( temp_output_1_0_g13144.a * pow( clampResult37_g13144 , ( _CustomFadeSmoothness / max( tex2DNode3_g13144.r, 0.05 ) ) ) * _CustomFadeAlpha )));
                float4 staticSwitch3_g13141 = appendResult13_g13144;
                #else
                float4 staticSwitch3_g13141 = staticSwitch2_g13141;
                #endif
                float4 temp_output_1_0_g13146 = staticSwitch3_g13141;
                #ifdef _ENABLECHECKERBOARD_ON
                float4 temp_output_1_0_g13147 = temp_output_1_0_g13146;
                float2 appendResult4_g13147 = (float2(ase_positionWS.x , ase_positionWS.y));
                float2 temp_output_44_0_g13147 = ( ( appendResult4_g13147 + _CheckerboardOffset ) * _CheckerboardTiling * 0.5 );
                float2 break12_g13147 = step( ( ceil( temp_output_44_0_g13147 ) - temp_output_44_0_g13147 ) , float2( 0.5,0.5 ) );
                float4 appendResult42_g13147 = (float4(( (temp_output_1_0_g13147).rgb * min( ( _CheckerboardDarken + abs( ( -break12_g13147.x + break12_g13147.y ) ) ), 1.0 ) ) , temp_output_1_0_g13147.a));
                float4 staticSwitch2_g13146 = appendResult42_g13147;
                #else
                float4 staticSwitch2_g13146 = temp_output_1_0_g13146;
                #endif
                #ifdef _ENABLEFLAME_ON
                float2 temp_output_75_0_g13148 = finalUV146;
                float linValue16_g13149 = tex2D( _UberNoiseTexture, ( ( ( shaderTime237 * _FlameSpeed ) + temp_output_75_0_g13148 ) * _FlameNoiseScale ) ).r;
                float localMyCustomExpression16_g13149 = MyCustomExpression16_g13149( linValue16_g13149 );
                float saferPower57_g13148 = abs( max( ( temp_output_75_0_g13148.y - 0.2 ), 0.0 ) );
                float temp_output_47_0_g13148 = max( _FlameRadius, 0.01 );
                float clampResult70_g13148 = clamp( ( ( ( localMyCustomExpression16_g13149 * pow( saferPower57_g13148 , _FlameNoiseHeightFactor ) * _FlameNoiseFactor ) + ( ( temp_output_47_0_g13148 - distance( temp_output_75_0_g13148 , float2( 0.5,0.4 ) ) ) / temp_output_47_0_g13148 ) ) * _FlameSmooth ) , 0.0 , 1.0 );
                float temp_output_63_0_g13148 = ( clampResult70_g13148 * _FlameBrightness );
                float4 appendResult31_g13148 = (float4(temp_output_63_0_g13148 , temp_output_63_0_g13148 , temp_output_63_0_g13148 , clampResult70_g13148));
                float4 staticSwitch6_g13146 = ( appendResult31_g13148 * staticSwitch2_g13146 );
                #else
                float4 staticSwitch6_g13146 = staticSwitch2_g13146;
                #endif
                float4 temp_output_1_0_g13150 = staticSwitch6_g13146;
                #ifdef _ENABLEGRID_ON
                float2 temp_cast_27 = (_GridWidth).xx;
                float2 appendResult4_g13150 = (float2(ase_positionWS.x , ase_positionWS.y));
                float2 break60_g13150 = ( temp_cast_27 - abs( ( frac( ( ( appendResult4_g13150 + _GridOffset ) * _GridTiling ) ) - float2( 0.5,0.5 ) ) ) );
                float3 lerpResult70_g13150 = lerp( (temp_output_1_0_g13150).rgb , _GridColor.rgb , ( _GridFade * saturate( ( max( break60_g13150.x, break60_g13150.y ) * ( _GridSmoothness / max( _GridWidth, 0.0001 ) ) ) ) ));
                float4 appendResult42_g13150 = (float4(lerpResult70_g13150 , temp_output_1_0_g13150.a));
                float4 staticSwitch61_g13150 = appendResult42_g13150;
                #else
                float4 staticSwitch61_g13150 = temp_output_1_0_g13150;
                #endif
                float4 temp_output_3_0_g13165 = staticSwitch61_g13150;
                float4 temp_output_1_0_g13197 = temp_output_3_0_g13165;
                float4 appendResult91_g13197 = (float4((temp_output_1_0_g13197).rgb , 1.0));
                float2 temp_output_1_0_g13165 = finalUV146;
                #ifdef _ENABLERECOLORRGB_ON
                #ifdef _RECOLORRGBTEXTURETOGGLE_ON
                float4 staticSwitch81_g13197 = tex2D( _RecolorRGBTexture, temp_output_1_0_g13165 );
                #else
                float4 staticSwitch81_g13197 = appendResult91_g13197;
                #endif
                float3 break82_g13197 = (staticSwitch81_g13197).xyz;
                float temp_output_84_0_g13197 = max( ( break82_g13197.x + break82_g13197.y + break82_g13197.z ), 0.001 );
                float4 break71_g13197 = ( ( _RecolorRGBRedTint * ( break82_g13197.x / temp_output_84_0_g13197 ) ) + ( _RecolorRGBGreenTint * ( break82_g13197.y / temp_output_84_0_g13197 ) ) + ( ( break82_g13197.z / temp_output_84_0_g13197 ) * _RecolorRGBBlueTint ) );
                float3 appendResult56_g13197 = (float3(break71_g13197.r , break71_g13197.g , break71_g13197.b));
                float4 break2_g13198 = temp_output_1_0_g13197;
                float saferPower57_g13197 = abs( ( ( break2_g13198.x + break2_g13198.x + break2_g13198.y + break2_g13198.y + break2_g13198.y + break2_g13198.z ) / 6.0 ) );
                float3 lerpResult26_g13197 = lerp( (temp_output_1_0_g13197).rgb , ( appendResult56_g13197 * pow( saferPower57_g13197 , ( max( break71_g13197.a, 0.01 ) * 2.0 ) ) ) , ( staticSwitch81_g13197.w * _RecolorRGBFade ));
                float4 appendResult30_g13197 = (float4(lerpResult26_g13197 , temp_output_1_0_g13197.a));
                float4 staticSwitch43_g13165 = appendResult30_g13197;
                #else
                float4 staticSwitch43_g13165 = temp_output_3_0_g13165;
                #endif
                float4 temp_output_1_0_g13202 = staticSwitch43_g13165;
                #ifdef _RECOLORRGBYCPTEXTURETOGGLE_ON
                float4 staticSwitch62_g13202 = tex2D( _RecolorRGBYCPTexture, temp_output_1_0_g13165 );
                #else
                float4 staticSwitch62_g13202 = temp_output_1_0_g13202;
                #endif
                float3 hsvTorgb33_g13202 = RGBToHSV( staticSwitch62_g13202.rgb );
                float temp_output_43_0_g13202 = ( ( hsvTorgb33_g13202.x + 0.08333334 ) % 1.0 );
                float4 ifLocalVar46_g13202 = 0;
                if( temp_output_43_0_g13202 >= 0.8333333 )
                ifLocalVar46_g13202 = _RecolorRGBYCPPurpleTint;
                else
                ifLocalVar46_g13202 = _RecolorRGBYCPBlueTint;
                float4 ifLocalVar44_g13202 = 0;
                if( temp_output_43_0_g13202 <= 0.6666667 )
                ifLocalVar44_g13202 = _RecolorRGBYCPCyanTint;
                else
                ifLocalVar44_g13202 = ifLocalVar46_g13202;
                float4 ifLocalVar47_g13202 = 0;
                if( temp_output_43_0_g13202 <= 0.3333333 )
                ifLocalVar47_g13202 = _RecolorRGBYCPYellowTint;
                else
                ifLocalVar47_g13202 = _RecolorRGBYCPGreenTint;
                float4 ifLocalVar45_g13202 = 0;
                if( temp_output_43_0_g13202 <= 0.1666667 )
                ifLocalVar45_g13202 = _RecolorRGBYCPRedTint;
                else
                ifLocalVar45_g13202 = ifLocalVar47_g13202;
                float4 ifLocalVar35_g13202 = 0;
                if( temp_output_43_0_g13202 >= 0.5 )
                ifLocalVar35_g13202 = ifLocalVar44_g13202;
                else
                ifLocalVar35_g13202 = ifLocalVar45_g13202;
                #ifdef _ENABLERECOLORRGBYCP_ON
                float4 break55_g13202 = ifLocalVar35_g13202;
                float3 appendResult56_g13202 = (float3(break55_g13202.r , break55_g13202.g , break55_g13202.b));
                float4 break2_g13203 = temp_output_1_0_g13202;
                float saferPower57_g13202 = abs( ( ( break2_g13203.x + break2_g13203.x + break2_g13203.y + break2_g13203.y + break2_g13203.y + break2_g13203.z ) / 6.0 ) );
                float3 lerpResult26_g13202 = lerp( (temp_output_1_0_g13202).rgb , ( appendResult56_g13202 * pow( saferPower57_g13202 , max( ( break55_g13202.a * 2.0 ), 0.01 ) ) ) , ( hsvTorgb33_g13202.z * _RecolorRGBYCPFade ));
                float4 appendResult30_g13202 = (float4(lerpResult26_g13202 , temp_output_1_0_g13202.a));
                float4 staticSwitch9_g13165 = appendResult30_g13202;
                #else
                float4 staticSwitch9_g13165 = staticSwitch43_g13165;
                #endif
                #ifdef _ENABLECOLORREPLACE_ON
                float4 temp_output_1_0_g13199 = staticSwitch9_g13165;
                float3 temp_output_2_0_g13199 = (temp_output_1_0_g13199).rgb;
                float3 In115_g13199 = temp_output_2_0_g13199;
                float3 From115_g13199 = (_ColorReplaceFromColor).rgb;
                float4 break2_g13200 = temp_output_1_0_g13199;
                float3 To115_g13199 = ( pow( max( ( ( break2_g13200.x + break2_g13200.x + break2_g13200.y + break2_g13200.y + break2_g13200.y + break2_g13200.z ) / 6.0 ), 0.0001 ) , max( _ColorReplaceContrast, 0.0001 ) ) * (_ColorReplaceToColor).rgb );
                float Fuzziness115_g13199 = _ColorReplaceSmoothness;
                float Range115_g13199 = _ColorReplaceRange;
                float3 localMyCustomExpression115_g13199 = MyCustomExpression115_g13199( In115_g13199 , From115_g13199 , To115_g13199 , Fuzziness115_g13199 , Range115_g13199 );
                float3 lerpResult112_g13199 = lerp( temp_output_2_0_g13199 , localMyCustomExpression115_g13199 , _ColorReplaceFade);
                float4 appendResult4_g13199 = (float4(lerpResult112_g13199 , temp_output_1_0_g13199.a));
                float4 staticSwitch29_g13165 = appendResult4_g13199;
                #else
                float4 staticSwitch29_g13165 = staticSwitch9_g13165;
                #endif
                float4 temp_output_1_0_g13204 = staticSwitch29_g13165;
                #ifdef _ENABLENEGATIVE_ON
                float3 temp_output_9_0_g13204 = (temp_output_1_0_g13204).rgb;
                float3 lerpResult3_g13204 = lerp( temp_output_9_0_g13204 , ( 1.0 - temp_output_9_0_g13204 ) , _NegativeFade);
                float4 appendResult8_g13204 = (float4(lerpResult3_g13204 , temp_output_1_0_g13204.a));
                float4 staticSwitch4_g13204 = appendResult8_g13204;
                #else
                float4 staticSwitch4_g13204 = temp_output_1_0_g13204;
                #endif
                float4 temp_output_1_0_g13207 = staticSwitch4_g13204;
                float2 temp_output_40_0_g13165 = shaderPosition235;
                #ifdef _ENABLEGRADIENT_ON
                #ifdef _GRADIENTUSESHADERSPACE_ON
                float2 staticSwitch35_g13207 = temp_output_40_0_g13165;
                #else
                float2 staticSwitch35_g13207 = temp_output_1_0_g13165;
                #endif
                float3 rotatedValue71_g13207 = RotateAroundAxis( float3( 0.5,0.5,0 ), float3( staticSwitch35_g13207 ,  0.0 ), float3( 0,0,1 ), ( ( ( _GradientRotation / 180.0 ) + -0.25 ) * UNITY_PI ) );
                float3 break76_g13207 = rotatedValue71_g13207;
                float temp_output_80_0_g13207 = ( ( break76_g13207.x + break76_g13207.y + _GradientOffset + ( _GradientWidth / 2.0 ) + -1.0 ) / max( _GradientWidth, 0.001 ) );
                #ifdef _GRADIENTMIRROR_ON
                float staticSwitch41_g13207 = ( 1.0 - abs( ( ( frac( ( temp_output_80_0_g13207 / 2.0 ) ) * 2.0 ) - 1.0 ) ) );
                #else
                float staticSwitch41_g13207 = saturate( temp_output_80_0_g13207 );
                #endif
                float3 lerpResult82_g13207 = lerp( _GradientFromColor.rgb , _GradientToColor.rgb , staticSwitch41_g13207);
                float3 hsvTorgb61_g13207 = RGBToHSV( lerpResult82_g13207 );
                float3 hsvTorgb58_g13207 = HSVToRGB( float3(hsvTorgb61_g13207.x,pow( max( hsvTorgb61_g13207.y, 0.0001 ) , max( ( 1.0 - _GradientSaturationBoost ), 0.0001 ) ),hsvTorgb61_g13207.z) );
                #ifdef _GRADIENTBOOSTSATURATION_ON
                float3 staticSwitch60_g13207 = hsvTorgb58_g13207;
                #else
                float3 staticSwitch60_g13207 = lerpResult82_g13207;
                #endif
                float4 break2_g13209 = temp_output_1_0_g13207;
                float3 lerpResult3_g13207 = lerp( (temp_output_1_0_g13207).rgb , ( staticSwitch60_g13207 * pow( max( ( ( break2_g13209.x + break2_g13209.x + break2_g13209.y + break2_g13209.y + break2_g13209.y + break2_g13209.z ) / 6.0 ), 0.0001 ) , max( _GradientContrast, 0.0001 ) ) ) , _GradientFade);
                float4 appendResult8_g13207 = (float4(lerpResult3_g13207 , temp_output_1_0_g13207.a));
                float4 staticSwitch4_g13207 = appendResult8_g13207;
                #else
                float4 staticSwitch4_g13207 = temp_output_1_0_g13207;
                #endif
                float4 temp_output_61_0_g13165 = staticSwitch4_g13207;
                #ifdef _ENABLECONTRAST_ON
                float4 temp_output_1_0_g13205 = temp_output_61_0_g13165;
                float3 temp_cast_41 = (max( _Contrast, 0.0001 )).xxx;
                float4 appendResult4_g13205 = (float4(pow( max( (temp_output_1_0_g13205).rgb, float3( 0.0001,0.0001,0.0001 ) ) , temp_cast_41 ) , temp_output_1_0_g13205.a));
                float4 staticSwitch32_g13165 = appendResult4_g13205;
                #else
                float4 staticSwitch32_g13165 = temp_output_61_0_g13165;
                #endif
                #ifdef _ENABLEBRIGHTNESS_ON
                float4 temp_output_2_0_g13177 = staticSwitch32_g13165;
                float4 appendResult6_g13177 = (float4(( (temp_output_2_0_g13177).rgb * _Brightness ) , temp_output_2_0_g13177.a));
                float4 staticSwitch33_g13165 = appendResult6_g13177;
                #else
                float4 staticSwitch33_g13165 = staticSwitch32_g13165;
                #endif
                #ifdef _ENABLEHUE_ON
                float4 temp_output_2_0_g13178 = staticSwitch33_g13165;
                float3 hsvTorgb1_g13178 = RGBToHSV( temp_output_2_0_g13178.rgb );
                float3 hsvTorgb3_g13178 = HSVToRGB( float3(( hsvTorgb1_g13178.x + _Hue ),hsvTorgb1_g13178.y,hsvTorgb1_g13178.z) );
                float4 appendResult8_g13178 = (float4(hsvTorgb3_g13178 , temp_output_2_0_g13178.a));
                float4 staticSwitch36_g13165 = appendResult8_g13178;
                #else
                float4 staticSwitch36_g13165 = staticSwitch33_g13165;
                #endif
                #ifdef _ENABLESPLITTONING_ON
                float4 temp_output_1_0_g13191 = staticSwitch36_g13165;
                float4 break2_g13192 = temp_output_1_0_g13191;
                float temp_output_3_0_g13191 = ( ( break2_g13192.x + break2_g13192.x + break2_g13192.y + break2_g13192.y + break2_g13192.y + break2_g13192.z ) / 6.0 );
                float clampResult25_g13191 = clamp( ( ( ( ( temp_output_3_0_g13191 + _SplitToningShift ) - 0.5 ) * _SplitToningBalance ) + 0.5 ) , 0.0 , 1.0 );
                float3 lerpResult6_g13191 = lerp( (_SplitToningShadowsColor).rgb , (_SplitToningHighlightsColor).rgb , clampResult25_g13191);
                float3 lerpResult11_g13191 = lerp( (temp_output_1_0_g13191).rgb , ( lerpResult6_g13191 * pow( max( temp_output_3_0_g13191, 0.0001 ) , max( _SplitToningContrast, 0.0001 ) ) ) , _SplitToningFade);
                float4 appendResult18_g13191 = (float4(lerpResult11_g13191 , temp_output_1_0_g13191.a));
                float4 staticSwitch30_g13165 = appendResult18_g13191;
                #else
                float4 staticSwitch30_g13165 = staticSwitch36_g13165;
                #endif
                #ifdef _ENABLEBLACKTINT_ON
                float4 temp_output_1_0_g13174 = staticSwitch30_g13165;
                float3 temp_output_4_0_g13174 = (temp_output_1_0_g13174).rgb;
                float4 break12_g13174 = temp_output_1_0_g13174;
                float3 lerpResult7_g13174 = lerp( temp_output_4_0_g13174 , ( temp_output_4_0_g13174 + (_BlackTintColor).rgb ) , pow( max( ( 1.0 - min( max( max( break12_g13174.r, break12_g13174.g ), break12_g13174.b ), 1.0 ) ), 0.0001 ) , max( _BlackTintPower, 0.0001 ) ));
                float3 lerpResult13_g13174 = lerp( temp_output_4_0_g13174 , lerpResult7_g13174 , _BlackTintFade);
                float4 appendResult11_g13174 = (float4(lerpResult13_g13174 , break12_g13174.a));
                float4 staticSwitch20_g13165 = appendResult11_g13174;
                #else
                float4 staticSwitch20_g13165 = staticSwitch30_g13165;
                #endif
                #ifdef _ENABLEINKSPREAD_ON
                float4 temp_output_1_0_g13187 = staticSwitch20_g13165;
                float4 break2_g13189 = temp_output_1_0_g13187;
                float2 temp_output_65_0_g13187 = temp_output_40_0_g13165;
                float linValue16_g13188 = tex2D( _UberNoiseTexture, ( temp_output_65_0_g13187 * _InkSpreadNoiseScale ) ).r;
                float localMyCustomExpression16_g13188 = MyCustomExpression16_g13188( linValue16_g13188 );
                float clampResult53_g13187 = clamp( ( ( ( _InkSpreadDistance - distance( _InkSpreadPosition , temp_output_65_0_g13187 ) ) + ( localMyCustomExpression16_g13188 * _InkSpreadNoiseFactor ) ) / max( _InkSpreadWidth, 0.001 ) ) , 0.0 , 1.0 );
                float3 lerpResult7_g13187 = lerp( (temp_output_1_0_g13187).rgb , ( (_InkSpreadColor).rgb * pow( max( ( ( break2_g13189.x + break2_g13189.x + break2_g13189.y + break2_g13189.y + break2_g13189.y + break2_g13189.z ) / 6.0 ), 0.0001 ) , max( _InkSpreadContrast, 0.0001 ) ) ) , ( _InkSpreadFade * clampResult53_g13187 ));
                float4 appendResult9_g13187 = (float4(lerpResult7_g13187 , (temp_output_1_0_g13187).a));
                float4 staticSwitch17_g13165 = appendResult9_g13187;
                #else
                float4 staticSwitch17_g13165 = staticSwitch20_g13165;
                #endif
                float temp_output_39_0_g13165 = shaderTime237;
                #ifdef _ENABLESHIFTHUE_ON
                float4 temp_output_1_0_g13179 = staticSwitch17_g13165;
                float3 hsvTorgb15_g13179 = RGBToHSV( (temp_output_1_0_g13179).rgb );
                float3 hsvTorgb19_g13179 = HSVToRGB( float3(( ( temp_output_39_0_g13165 * _ShiftHueSpeed ) + hsvTorgb15_g13179.x ),hsvTorgb15_g13179.y,hsvTorgb15_g13179.z) );
                float4 appendResult6_g13179 = (float4(hsvTorgb19_g13179 , temp_output_1_0_g13179.a));
                float4 staticSwitch19_g13165 = appendResult6_g13179;
                #else
                float4 staticSwitch19_g13165 = staticSwitch17_g13165;
                #endif
                #ifdef _ENABLEADDHUE_ON
                float3 hsvTorgb19_g13183 = HSVToRGB( float3(( ( temp_output_39_0_g13165 * _AddHueSpeed ) % 1.0 ),_AddHueSaturation,_AddHueBrightness) );
                float4 temp_output_1_0_g13183 = staticSwitch19_g13165;
                float4 break2_g13185 = temp_output_1_0_g13183;
                float2 uv_AddHueMask = IN.texcoord.xy * _AddHueMask_ST.xy + _AddHueMask_ST.zw;
                float4 tex2DNode3_g13184 = tex2D( _AddHueMask, uv_AddHueMask );
                #ifdef _ADDHUEMASKTOGGLE_ON
                float staticSwitch33_g13183 = ( _AddHueFade * ( tex2DNode3_g13184.r * tex2DNode3_g13184.a ) );
                #else
                float staticSwitch33_g13183 = _AddHueFade;
                #endif
                float4 appendResult6_g13183 = (float4(( ( hsvTorgb19_g13183 * pow( max( ( ( break2_g13185.x + break2_g13185.x + break2_g13185.y + break2_g13185.y + break2_g13185.y + break2_g13185.z ) / 6.0 ), 0.0001 ) , max( _AddHueContrast, 0.0001 ) ) * staticSwitch33_g13183 ) + (temp_output_1_0_g13183).rgb ) , temp_output_1_0_g13183.a));
                float4 staticSwitch23_g13165 = appendResult6_g13183;
                #else
                float4 staticSwitch23_g13165 = staticSwitch19_g13165;
                #endif
                #ifdef _ENABLESINEGLOW_ON
                float4 temp_output_1_0_g13180 = staticSwitch23_g13165;
                float4 break2_g13181 = temp_output_1_0_g13180;
                float3 temp_output_13_0_g13180 = (_SineGlowColor).rgb;
                float2 uv_SineGlowMask = IN.texcoord.xy * _SineGlowMask_ST.xy + _SineGlowMask_ST.zw;
                float4 tex2DNode30_g13180 = tex2D( _SineGlowMask, uv_SineGlowMask );
                #ifdef _SINEGLOWMASKTOGGLE_ON
                float3 staticSwitch27_g13180 = ( (tex2DNode30_g13180).rgb * temp_output_13_0_g13180 * tex2DNode30_g13180.a );
                #else
                float3 staticSwitch27_g13180 = temp_output_13_0_g13180;
                #endif
                float4 appendResult21_g13180 = (float4(( (temp_output_1_0_g13180).rgb + ( pow( max( ( ( break2_g13181.x + break2_g13181.x + break2_g13181.y + break2_g13181.y + break2_g13181.y + break2_g13181.z ) / 6.0 ), 0.0001 ) , max( _SineGlowContrast, 0.0001 ) ) * staticSwitch27_g13180 * _SineGlowFade * ( ( ( sin( ( temp_output_39_0_g13165 * _SineGlowFrequency ) ) + 1.0 ) * ( _SineGlowMax - _SineGlowMin ) ) + _SineGlowMin ) ) ) , temp_output_1_0_g13180.a));
                float4 staticSwitch28_g13165 = appendResult21_g13180;
                #else
                float4 staticSwitch28_g13165 = staticSwitch23_g13165;
                #endif
                #ifdef _ENABLESATURATION_ON
                float4 temp_output_1_0_g13169 = staticSwitch28_g13165;
                float4 break2_g13170 = temp_output_1_0_g13169;
                float3 temp_cast_57 = (( ( break2_g13170.x + break2_g13170.x + break2_g13170.y + break2_g13170.y + break2_g13170.y + break2_g13170.z ) / 6.0 )).xxx;
                float3 lerpResult5_g13169 = lerp( temp_cast_57 , (temp_output_1_0_g13169).rgb , _Saturation);
                float4 appendResult8_g13169 = (float4(lerpResult5_g13169 , temp_output_1_0_g13169.a));
                float4 staticSwitch38_g13165 = appendResult8_g13169;
                #else
                float4 staticSwitch38_g13165 = staticSwitch28_g13165;
                #endif
                #ifdef _ENABLEINNEROUTLINE_ON
                float4 temp_output_15_0_g13171 = staticSwitch38_g13165;
                float3 temp_output_82_0_g13171 = (_InnerOutlineColor).rgb;
                float2 temp_output_7_0_g13171 = temp_output_1_0_g13165;
                float temp_output_179_0_g13171 = temp_output_39_0_g13165;
                #ifdef _INNEROUTLINETEXTURETOGGLE_ON
                float3 staticSwitch187_g13171 = ( (tex2D( _InnerOutlineTintTexture, ( temp_output_7_0_g13171 + ( _InnerOutlineTextureSpeed * temp_output_179_0_g13171 ) ) )).rgb * temp_output_82_0_g13171 );
                #else
                float3 staticSwitch187_g13171 = temp_output_82_0_g13171;
                #endif
                float linValue16_g13173 = tex2D( _UberNoiseTexture, ( ( ( temp_output_179_0_g13171 * _InnerOutlineNoiseSpeed ) + temp_output_7_0_g13171 ) * _InnerOutlineNoiseScale ) ).r;
                float localMyCustomExpression16_g13173 = MyCustomExpression16_g13173( linValue16_g13173 );
                #ifdef _INNEROUTLINEDISTORTIONTOGGLE_ON
                float2 staticSwitch169_g13171 = ( ( localMyCustomExpression16_g13173 - 0.5 ) * _InnerOutlineDistortionIntensity );
                #else
                float2 staticSwitch169_g13171 = float2( 0,0 );
                #endif
                float2 temp_output_131_0_g13171 = ( staticSwitch169_g13171 + temp_output_7_0_g13171 );
                float2 appendResult10_g13172 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 appendResult2_g13172 = (float2(1.0 , ( _MainTex_TexelSize.z / _MainTex_TexelSize.w )));
                #ifdef _RESIZABLETEXTURE_ON
                float2 staticSwitch9_g13172 = appendResult2_g13172;
                #else
                float2 staticSwitch9_g13172 = ( float2( 100,100 ) / appendResult10_g13172 );
                #endif
                float2 temp_output_25_0_g13171 = staticSwitch9_g13172;
                float temp_output_178_0_g13171 = ( _InnerOutlineFade * ( 1.0 - min( min( min( min( min( min( min( tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( 0,-1 ) ) * temp_output_25_0_g13171 ) ) ).a, tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( 0,1 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( -1,0 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( 1,0 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( 0.705,0.705 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( -0.705,0.705 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( 0.705,-0.705 ) ) * temp_output_25_0_g13171 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13171 + ( ( _InnerOutlineWidth * float2( -0.705,-0.705 ) ) * temp_output_25_0_g13171 ) ) ).a ) ) );
                float3 lerpResult176_g13171 = lerp( (temp_output_15_0_g13171).rgb , staticSwitch187_g13171 , temp_output_178_0_g13171);
                #ifdef _INNEROUTLINEOUTLINEONLYTOGGLE_ON
                float staticSwitch188_g13171 = ( temp_output_178_0_g13171 * temp_output_15_0_g13171.a );
                #else
                float staticSwitch188_g13171 = temp_output_15_0_g13171.a;
                #endif
                float4 appendResult177_g13171 = (float4(lerpResult176_g13171 , staticSwitch188_g13171));
                float4 staticSwitch12_g13165 = appendResult177_g13171;
                #else
                float4 staticSwitch12_g13165 = staticSwitch38_g13165;
                #endif
                #ifdef _ENABLEOUTEROUTLINE_ON
                float4 temp_output_15_0_g13194 = staticSwitch12_g13165;
                float3 temp_output_82_0_g13194 = (_OuterOutlineColor).rgb;
                float2 temp_output_7_0_g13194 = temp_output_1_0_g13165;
                float temp_output_186_0_g13194 = temp_output_39_0_g13165;
                #ifdef _OUTEROUTLINETEXTURETOGGLE_ON
                float3 staticSwitch199_g13194 = ( (tex2D( _OuterOutlineTintTexture, ( temp_output_7_0_g13194 + ( _OuterOutlineTextureSpeed * temp_output_186_0_g13194 ) ) )).rgb * temp_output_82_0_g13194 );
                #else
                float3 staticSwitch199_g13194 = temp_output_82_0_g13194;
                #endif
                float temp_output_182_0_g13194 = ( ( 1.0 - temp_output_15_0_g13194.a ) * min( ( _OuterOutlineFade * 3.0 ), 1.0 ) );
                #ifdef _OUTEROUTLINEOUTLINEONLYTOGGLE_ON
                float staticSwitch203_g13194 = 1.0;
                #else
                float staticSwitch203_g13194 = temp_output_182_0_g13194;
                #endif
                float3 lerpResult178_g13194 = lerp( (temp_output_15_0_g13194).rgb , staticSwitch199_g13194 , staticSwitch203_g13194);
                float3 lerpResult170_g13194 = lerp( lerpResult178_g13194 , staticSwitch199_g13194 , staticSwitch203_g13194);
                float linValue16_g13195 = tex2D( _UberNoiseTexture, ( ( ( temp_output_186_0_g13194 * _OuterOutlineNoiseSpeed ) + temp_output_7_0_g13194 ) * _OuterOutlineNoiseScale ) ).r;
                float localMyCustomExpression16_g13195 = MyCustomExpression16_g13195( linValue16_g13195 );
                #ifdef _OUTEROUTLINEDISTORTIONTOGGLE_ON
                float2 staticSwitch157_g13194 = ( ( localMyCustomExpression16_g13195 - 0.5 ) * _OuterOutlineDistortionIntensity );
                #else
                float2 staticSwitch157_g13194 = float2( 0,0 );
                #endif
                float2 temp_output_131_0_g13194 = ( staticSwitch157_g13194 + temp_output_7_0_g13194 );
                float2 appendResult10_g13196 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 appendResult2_g13196 = (float2(1.0 , ( _MainTex_TexelSize.z / _MainTex_TexelSize.w )));
                #ifdef _RESIZABLETEXTURE_ON
                float2 staticSwitch9_g13196 = appendResult2_g13196;
                #else
                float2 staticSwitch9_g13196 = ( float2( 100,100 ) / appendResult10_g13196 );
                #endif
                float2 temp_output_25_0_g13194 = staticSwitch9_g13196;
                float lerpResult168_g13194 = lerp( temp_output_15_0_g13194.a , min( ( max( max( max( max( max( max( max( tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( 0,-1 ) ) * temp_output_25_0_g13194 ) ) ).a, tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( 0,1 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( -1,0 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( 1,0 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( 0.705,0.705 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( -0.705,0.705 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( 0.705,-0.705 ) ) * temp_output_25_0_g13194 ) ) ).a ), tex2D( _MainTex, ( temp_output_131_0_g13194 + ( ( _OuterOutlineWidth * float2( -0.705,-0.705 ) ) * temp_output_25_0_g13194 ) ) ).a ) * 3.0 ), 1.0 ) , _OuterOutlineFade);
                #ifdef _OUTEROUTLINEOUTLINEONLYTOGGLE_ON
                float staticSwitch200_g13194 = ( temp_output_182_0_g13194 * lerpResult168_g13194 );
                #else
                float staticSwitch200_g13194 = lerpResult168_g13194;
                #endif
                float4 appendResult174_g13194 = (float4(lerpResult170_g13194 , staticSwitch200_g13194));
                float4 staticSwitch13_g13165 = appendResult174_g13194;
                #else
                float4 staticSwitch13_g13165 = staticSwitch12_g13165;
                #endif
                #ifdef _ENABLEPIXELOUTLINE_ON
                float4 temp_output_15_0_g13176 = staticSwitch13_g13165;
                float3 temp_output_82_0_g13176 = (_PixelOutlineColor).rgb;
                float2 temp_output_7_0_g13176 = temp_output_1_0_g13165;
                #ifdef _PIXELOUTLINETEXTURETOGGLE_ON
                float3 staticSwitch199_g13176 = ( (tex2D( _PixelOutlineTintTexture, ( temp_output_7_0_g13176 + ( _PixelOutlineTextureSpeed * temp_output_39_0_g13165 ) ) )).rgb * temp_output_82_0_g13176 );
                #else
                float3 staticSwitch199_g13176 = temp_output_82_0_g13176;
                #endif
                float temp_output_213_0_g13176 = ( _PixelOutlineFade * step( temp_output_15_0_g13176.a , _PixelOutlineAlphaLimit ) );
                float temp_output_182_0_g13176 = ( ( 1.0 - temp_output_15_0_g13176.a ) * min( ( temp_output_213_0_g13176 * 3.0 ), 1.0 ) );
                #ifdef _PIXELOUTLINEOUTLINEONLYTOGGLE_ON
                float staticSwitch203_g13176 = 1.0;
                #else
                float staticSwitch203_g13176 = temp_output_182_0_g13176;
                #endif
                float3 lerpResult178_g13176 = lerp( (temp_output_15_0_g13176).rgb , staticSwitch199_g13176 , staticSwitch203_g13176);
                float3 lerpResult170_g13176 = lerp( lerpResult178_g13176 , staticSwitch199_g13176 , staticSwitch203_g13176);
                float2 appendResult206_g13176 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 temp_output_209_0_g13176 = ( float2( 1,1 ) / appendResult206_g13176 );
                float lerpResult168_g13176 = lerp( temp_output_15_0_g13176.a , min( ( max( max( max( tex2D( _MainTex, ( temp_output_7_0_g13176 + ( ( _PixelOutlineWidth * float2( 0,-1 ) ) * temp_output_209_0_g13176 ) ) ).a, tex2D( _MainTex, ( temp_output_7_0_g13176 + ( ( _PixelOutlineWidth * float2( 0,1 ) ) * temp_output_209_0_g13176 ) ) ).a ), tex2D( _MainTex, ( temp_output_7_0_g13176 + ( ( _PixelOutlineWidth * float2( -1,0 ) ) * temp_output_209_0_g13176 ) ) ).a ), tex2D( _MainTex, ( temp_output_7_0_g13176 + ( ( _PixelOutlineWidth * float2( 1,0 ) ) * temp_output_209_0_g13176 ) ) ).a ) * 3.0 ), 1.0 ) , temp_output_213_0_g13176);
                #ifdef _PIXELOUTLINEOUTLINEONLYTOGGLE_ON
                float staticSwitch200_g13176 = ( temp_output_182_0_g13176 * lerpResult168_g13176 );
                #else
                float staticSwitch200_g13176 = lerpResult168_g13176;
                #endif
                float4 appendResult174_g13176 = (float4(lerpResult170_g13176 , staticSwitch200_g13176));
                float4 staticSwitch48_g13165 = appendResult174_g13176;
                #else
                float4 staticSwitch48_g13165 = staticSwitch13_g13165;
                #endif
                #ifdef _ENABLEPINGPONGGLOW_ON
                float3 lerpResult15_g13166 = lerp( (_PingPongGlowFrom).rgb , (_PingPongGlowTo).rgb , ( ( sin( ( temp_output_39_0_g13165 * _PingPongGlowFrequency ) ) + 1.0 ) / 2.0 ));
                float4 temp_output_5_0_g13166 = staticSwitch48_g13165;
                float4 break2_g13167 = temp_output_5_0_g13166;
                float4 appendResult12_g13166 = (float4(( ( lerpResult15_g13166 * _PingPongGlowFade * pow( max( ( ( break2_g13167.x + break2_g13167.x + break2_g13167.y + break2_g13167.y + break2_g13167.y + break2_g13167.z ) / 6.0 ), 0.0001 ) , max( _PingPongGlowContrast, 0.0001 ) ) ) + (temp_output_5_0_g13166).rgb ) , temp_output_5_0_g13166.a));
                float4 staticSwitch46_g13165 = appendResult12_g13166;
                #else
                float4 staticSwitch46_g13165 = staticSwitch48_g13165;
                #endif
                float4 temp_output_361_0 = staticSwitch46_g13165;
                #ifdef _ENABLEHOLOGRAM_ON
                float4 temp_output_1_0_g13211 = temp_output_361_0;
                float4 break2_g13212 = temp_output_1_0_g13211;
                float temp_output_44_0_g13211 = 0.5;
                float4 appendResult22_g13211 = (float4(( (_HologramTint).rgb * pow( max( ( ( break2_g13212.x + break2_g13212.x + break2_g13212.y + break2_g13212.y + break2_g13212.y + break2_g13212.z ) / 6.0 ), 0.0001 ) , max( _HologramContrast, 0.0001 ) ) ) , ( max( pow( abs( sin( ( ( ( ( shaderTime237 * ( _HologramLineSpeed * temp_output_44_0_g13211 * 0.2 ) ) + ase_positionSSNorm.y ) / temp_output_44_0_g13211 ) * _HologramLineFrequency ) ) ) , _HologramLineGap ), _HologramMinAlpha ) * temp_output_1_0_g13211.a )));
                float4 lerpResult37_g13211 = lerp( temp_output_1_0_g13211 , appendResult22_g13211 , hologramFade182);
                float4 staticSwitch56 = lerpResult37_g13211;
                #else
                float4 staticSwitch56 = temp_output_361_0;
                #endif
                #ifdef _ENABLEGLITCH_ON
                float4 temp_output_1_0_g13214 = staticSwitch56;
                float4 break2_g13216 = temp_output_1_0_g13214;
                float temp_output_34_0_g13214 = shaderTime237;
                float linValue16_g13215 = tex2D( _UberNoiseTexture, ( ( glitchPosition154 + ( _GlitchNoiseSpeed * temp_output_34_0_g13214 ) ) * _GlitchNoiseScale ) ).r;
                float localMyCustomExpression16_g13215 = MyCustomExpression16_g13215( linValue16_g13215 );
                float3 hsvTorgb3_g13217 = HSVToRGB( float3(( localMyCustomExpression16_g13215 + ( temp_output_34_0_g13214 * _GlitchHueSpeed ) ),1.0,1.0) );
                float3 lerpResult23_g13214 = lerp( (temp_output_1_0_g13214).rgb , ( ( ( break2_g13216.x + break2_g13216.x + break2_g13216.y + break2_g13216.y + break2_g13216.y + break2_g13216.z ) / 6.0 ) * _GlitchBrightness * hsvTorgb3_g13217 ) , glitchFade152);
                float4 appendResult27_g13214 = (float4(lerpResult23_g13214 , temp_output_1_0_g13214.a));
                float4 staticSwitch57 = appendResult27_g13214;
                #else
                float4 staticSwitch57 = staticSwitch56;
                #endif
                float4 temp_output_3_0_g13219 = staticSwitch57;
                float4 temp_output_1_0_g13249 = temp_output_3_0_g13219;
                float2 temp_output_41_0_g13219 = shaderPosition235;
                float2 temp_output_99_0_g13249 = temp_output_41_0_g13219;
                float temp_output_40_0_g13219 = shaderTime237;
                #ifdef _ENABLECAMOUFLAGE_ON
                float linValue16_g13254 = tex2D( _UberNoiseTexture, ( ( ( temp_output_40_0_g13219 * _CamouflageDistortionSpeed ) + temp_output_99_0_g13249 ) * _CamouflageDistortionScale ) ).r;
                float localMyCustomExpression16_g13254 = MyCustomExpression16_g13254( linValue16_g13254 );
                #ifdef _CAMOUFLAGEANIMATIONTOGGLE_ON
                float2 staticSwitch101_g13249 = ( ( ( localMyCustomExpression16_g13254 - 0.25 ) * _CamouflageDistortionIntensity ) + temp_output_99_0_g13249 );
                #else
                float2 staticSwitch101_g13249 = temp_output_99_0_g13249;
                #endif
                float linValue16_g13251 = tex2D( _UberNoiseTexture, ( staticSwitch101_g13249 * _CamouflageNoiseScaleA ) ).r;
                float localMyCustomExpression16_g13251 = MyCustomExpression16_g13251( linValue16_g13251 );
                float clampResult52_g13249 = clamp( ( ( _CamouflageDensityA - localMyCustomExpression16_g13251 ) / max( _CamouflageSmoothnessA, 0.005 ) ) , 0.0 , 1.0 );
                float4 lerpResult55_g13249 = lerp( _CamouflageBaseColor , ( _CamouflageColorA * clampResult52_g13249 ) , clampResult52_g13249);
                float linValue16_g13253 = tex2D( _UberNoiseTexture, ( ( staticSwitch101_g13249 + float2( 12.3,12.3 ) ) * _CamouflageNoiseScaleB ) ).r;
                float localMyCustomExpression16_g13253 = MyCustomExpression16_g13253( linValue16_g13253 );
                float clampResult65_g13249 = clamp( ( ( _CamouflageDensityB - localMyCustomExpression16_g13253 ) / max( _CamouflageSmoothnessB, 0.005 ) ) , 0.0 , 1.0 );
                float4 lerpResult68_g13249 = lerp( lerpResult55_g13249 , ( _CamouflageColorB * clampResult65_g13249 ) , clampResult65_g13249);
                float4 break2_g13252 = temp_output_1_0_g13249;
                float3 lerpResult4_g13249 = lerp( (temp_output_1_0_g13249).rgb , ( (lerpResult68_g13249).rgb * pow( max( ( ( break2_g13252.x + break2_g13252.x + break2_g13252.y + break2_g13252.y + break2_g13252.y + break2_g13252.z ) / 6.0 ), 0.0001 ) , max( _CamouflageContrast, 0.0001 ) ) ) , _CamouflageFade);
                float4 appendResult7_g13249 = (float4(lerpResult4_g13249 , temp_output_1_0_g13249.a));
                float4 staticSwitch26_g13219 = appendResult7_g13249;
                #else
                float4 staticSwitch26_g13219 = temp_output_3_0_g13219;
                #endif
                #ifdef _ENABLEMETAL_ON
                float4 temp_output_1_0_g13242 = staticSwitch26_g13219;
                float temp_output_59_0_g13242 = temp_output_40_0_g13219;
                float2 temp_output_58_0_g13242 = temp_output_41_0_g13219;
                float linValue16_g13243 = tex2D( _UberNoiseTexture, ( ( ( temp_output_59_0_g13242 * _MetalNoiseDistortionSpeed ) + temp_output_58_0_g13242 ) * _MetalNoiseDistortionScale ) ).r;
                float localMyCustomExpression16_g13243 = MyCustomExpression16_g13243( linValue16_g13243 );
                float linValue16_g13245 = tex2D( _UberNoiseTexture, ( ( ( ( localMyCustomExpression16_g13243 - 0.25 ) * _MetalNoiseDistortion ) + ( ( temp_output_59_0_g13242 * _MetalNoiseSpeed ) + temp_output_58_0_g13242 ) ) * _MetalNoiseScale ) ).r;
                float localMyCustomExpression16_g13245 = MyCustomExpression16_g13245( linValue16_g13245 );
                float4 break2_g13244 = temp_output_1_0_g13242;
                float temp_output_5_0_g13242 = ( ( break2_g13244.x + break2_g13244.x + break2_g13244.y + break2_g13244.y + break2_g13244.y + break2_g13244.z ) / 6.0 );
                float2 uv_MetalMask3_g13247 = IN.texcoord.xy;
                float4 tex2DNode3_g13247 = tex2D( _MetalMask, uv_MetalMask3_g13247 );
                #ifdef _METALMASKTOGGLE_ON
                float staticSwitch60_g13242 = ( _MetalFade * ( tex2DNode3_g13247.r * tex2DNode3_g13247.a ) );
                #else
                float staticSwitch60_g13242 = _MetalFade;
                #endif
                float4 lerpResult45_g13242 = lerp( temp_output_1_0_g13242 , ( ( max( ( ( _MetalHighlightDensity - localMyCustomExpression16_g13245 ) / max( _MetalHighlightDensity, 0.01 ) ), 0.0 ) * _MetalHighlightColor * pow( max( temp_output_5_0_g13242, 0.0001 ) , max( _MetalHighlightContrast, 0.0001 ) ) ) + ( pow( max( temp_output_5_0_g13242, 0.0001 ) , max( _MetalContrast, 0.0001 ) ) * _MetalColor ) ) , staticSwitch60_g13242);
                float4 appendResult8_g13242 = (float4((lerpResult45_g13242).rgb , (temp_output_1_0_g13242).a));
                float4 staticSwitch28_g13219 = appendResult8_g13242;
                #else
                float4 staticSwitch28_g13219 = staticSwitch26_g13219;
                #endif
                #ifdef _ENABLEFROZEN_ON
                float4 temp_output_1_0_g13234 = staticSwitch28_g13219;
                float4 break2_g13235 = temp_output_1_0_g13234;
                float temp_output_7_0_g13234 = ( ( break2_g13235.x + break2_g13235.x + break2_g13235.y + break2_g13235.y + break2_g13235.y + break2_g13235.z ) / 6.0 );
                float2 temp_output_72_0_g13234 = temp_output_41_0_g13219;
                float linValue16_g13236 = tex2D( _UberNoiseTexture, ( temp_output_72_0_g13234 * _FrozenSnowScale ) ).r;
                float localMyCustomExpression16_g13236 = MyCustomExpression16_g13236( linValue16_g13236 );
                float temp_output_73_0_g13234 = temp_output_40_0_g13219;
                float linValue16_g13238 = tex2D( _UberNoiseTexture, ( ( ( temp_output_73_0_g13234 * _FrozenHighlightDistortionSpeed ) + temp_output_72_0_g13234 ) * _FrozenHighlightDistortionScale ) ).r;
                float localMyCustomExpression16_g13238 = MyCustomExpression16_g13238( linValue16_g13238 );
                float linValue16_g13239 = tex2D( _UberNoiseTexture, ( ( ( ( localMyCustomExpression16_g13238 - 0.25 ) * _FrozenHighlightDistortion ) + ( ( temp_output_73_0_g13234 * _FrozenHighlightSpeed ) + temp_output_72_0_g13234 ) ) * _FrozenHighlightScale ) ).r;
                float localMyCustomExpression16_g13239 = MyCustomExpression16_g13239( linValue16_g13239 );
                float3 lerpResult57_g13234 = lerp( (temp_output_1_0_g13234).rgb , ( ( pow( max( temp_output_7_0_g13234, 0.0001 ) , max( _FrozenContrast, 0.0001 ) ) * (_FrozenTint).rgb ) + ( pow( max( temp_output_7_0_g13234, 0.0001 ) , max( _FrozenSnowContrast, 0.0001 ) ) * ( (_FrozenSnowColor).rgb * max( ( _FrozenSnowDensity - localMyCustomExpression16_g13236 ), 0.0 ) ) ) + (( max( ( ( _FrozenHighlightDensity - localMyCustomExpression16_g13239 ) / max( _FrozenHighlightDensity, 0.01 ) ), 0.0 ) * _FrozenHighlightColor * pow( max( temp_output_7_0_g13234, 0.0001 ) , max( _FrozenHighlightContrast, 0.0001 ) ) )).rgb ) , _FrozenFade);
                float4 appendResult26_g13234 = (float4(lerpResult57_g13234 , temp_output_1_0_g13234.a));
                float4 staticSwitch29_g13219 = appendResult26_g13234;
                #else
                float4 staticSwitch29_g13219 = staticSwitch28_g13219;
                #endif
                #ifdef _ENABLEBURN_ON
                float4 temp_output_1_0_g13228 = staticSwitch29_g13219;
                float3 temp_output_28_0_g13228 = (temp_output_1_0_g13228).rgb;
                float4 break2_g13232 = float4( temp_output_28_0_g13228 , 0.0 );
                float2 temp_output_72_0_g13228 = temp_output_41_0_g13219;
                float linValue16_g13231 = tex2D( _UberNoiseTexture, ( temp_output_72_0_g13228 * _BurnSwirlNoiseScale ) ).r;
                float localMyCustomExpression16_g13231 = MyCustomExpression16_g13231( linValue16_g13231 );
                float linValue16_g13229 = tex2D( _UberNoiseTexture, ( ( ( ( localMyCustomExpression16_g13231 - 0.5 ) * float2( 1,1 ) * _BurnSwirlFactor ) + temp_output_72_0_g13228 ) * _BurnInsideNoiseScale ) ).r;
                float localMyCustomExpression16_g13229 = MyCustomExpression16_g13229( linValue16_g13229 );
                float clampResult68_g13228 = clamp( ( _BurnInsideNoiseFactor - localMyCustomExpression16_g13229 ) , 0.0 , 1.0 );
                float linValue16_g13230 = tex2D( _UberNoiseTexture, ( temp_output_72_0_g13228 * _BurnEdgeNoiseScale ) ).r;
                float localMyCustomExpression16_g13230 = MyCustomExpression16_g13230( linValue16_g13230 );
                float temp_output_15_0_g13228 = ( ( ( _BurnRadius - distance( temp_output_72_0_g13228 , _BurnPosition ) ) + ( localMyCustomExpression16_g13230 * _BurnEdgeNoiseFactor ) ) / max( _BurnWidth, 0.01 ) );
                float clampResult18_g13228 = clamp( temp_output_15_0_g13228 , 0.0 , 1.0 );
                float3 lerpResult29_g13228 = lerp( temp_output_28_0_g13228 , ( pow( max( ( ( break2_g13232.x + break2_g13232.x + break2_g13232.y + break2_g13232.y + break2_g13232.y + break2_g13232.z ) / 6.0 ), 0.0001 ) , max( _BurnInsideContrast, 0.0001 ) ) * ( ( (_BurnInsideNoiseColor).rgb * clampResult68_g13228 ) + (_BurnInsideColor).rgb ) ) , clampResult18_g13228);
                float3 lerpResult40_g13228 = lerp( temp_output_28_0_g13228 , ( lerpResult29_g13228 + ( ( step( temp_output_15_0_g13228 , 1.0 ) * step( 0.0 , temp_output_15_0_g13228 ) ) * (_BurnEdgeColor).rgb ) ) , _BurnFade);
                float4 appendResult43_g13228 = (float4(lerpResult40_g13228 , temp_output_1_0_g13228.a));
                float4 staticSwitch32_g13219 = appendResult43_g13228;
                #else
                float4 staticSwitch32_g13219 = staticSwitch29_g13219;
                #endif
                #ifdef _ENABLERAINBOW_ON
                float2 temp_output_42_0_g13224 = temp_output_41_0_g13219;
                float linValue16_g13225 = tex2D( _UberNoiseTexture, ( temp_output_42_0_g13224 * _RainbowNoiseScale ) ).r;
                float localMyCustomExpression16_g13225 = MyCustomExpression16_g13225( linValue16_g13225 );
                float3 hsvTorgb3_g13227 = HSVToRGB( float3(( ( ( distance( temp_output_42_0_g13224 , _RainbowCenter ) + ( localMyCustomExpression16_g13225 * _RainbowNoiseFactor ) ) * _RainbowDensity ) + ( _RainbowSpeed * temp_output_40_0_g13219 ) ),1.0,1.0) );
                float3 hsvTorgb36_g13224 = RGBToHSV( hsvTorgb3_g13227 );
                float3 hsvTorgb37_g13224 = HSVToRGB( float3(hsvTorgb36_g13224.x,_RainbowSaturation,( hsvTorgb36_g13224.z * _RainbowBrightness )) );
                float4 temp_output_1_0_g13224 = staticSwitch32_g13219;
                float4 break2_g13226 = temp_output_1_0_g13224;
                float saferPower24_g13224 = abs( ( ( break2_g13226.x + break2_g13226.x + break2_g13226.y + break2_g13226.y + break2_g13226.y + break2_g13226.z ) / 6.0 ) );
                float4 appendResult29_g13224 = (float4(( ( hsvTorgb37_g13224 * pow( saferPower24_g13224 , max( _RainbowContrast, 0.001 ) ) * _RainbowFade ) + (temp_output_1_0_g13224).rgb ) , temp_output_1_0_g13224.a));
                float4 staticSwitch34_g13219 = appendResult29_g13224;
                #else
                float4 staticSwitch34_g13219 = staticSwitch32_g13219;
                #endif
                #ifdef _ENABLESHINE_ON
                float4 temp_output_1_0_g13220 = staticSwitch34_g13219;
                float3 temp_output_57_0_g13220 = (temp_output_1_0_g13220).rgb;
                float4 break2_g13222 = temp_output_1_0_g13220;
                float3 temp_cast_80 = (( ( break2_g13222.x + break2_g13222.x + break2_g13222.y + break2_g13222.y + break2_g13222.y + break2_g13222.z ) / 6.0 )).xxx;
                float3 lerpResult92_g13220 = lerp( temp_cast_80 , temp_output_57_0_g13220 , _ShineSaturation);
                float3 temp_cast_81 = (max( max( _ShineContrast, 0.001 ), 0.0001 )).xxx;
                float3 rotatedValue69_g13220 = RotateAroundAxis( float3( 0,0,0 ), float3( ( _ShineFrequency * temp_output_41_0_g13219 ) ,  0.0 ), float3( 0,0,1 ), ( ( _ShineRotation / 180.0 ) * UNITY_PI ) );
                float temp_output_103_0_g13220 = ( _ShineFrequency * _ShineWidth );
                float clampResult80_g13220 = clamp( ( ( ( sin( ( rotatedValue69_g13220.x - ( temp_output_40_0_g13219 * _ShineSpeed * _ShineFrequency ) ) ) - ( 1.0 - temp_output_103_0_g13220 ) ) / temp_output_103_0_g13220 ) * _ShineSmooth ) , 0.0 , 1.0 );
                float2 uv_ShineMask3_g13221 = IN.texcoord.xy;
                float4 tex2DNode3_g13221 = tex2D( _ShineMask, uv_ShineMask3_g13221 );
                #ifdef _SHINEMASKTOGGLE_ON
                float staticSwitch98_g13220 = ( _ShineFade * ( tex2DNode3_g13221.r * tex2DNode3_g13221.a ) );
                #else
                float staticSwitch98_g13220 = _ShineFade;
                #endif
                float4 appendResult8_g13220 = (float4(( temp_output_57_0_g13220 + ( ( pow( max( lerpResult92_g13220, float3( 0.0001,0.0001,0.0001 ) ) , temp_cast_81 ) * (_ShineColor).rgb ) * clampResult80_g13220 * staticSwitch98_g13220 ) ) , (temp_output_1_0_g13220).a));
                float4 staticSwitch36_g13219 = appendResult8_g13220;
                #else
                float4 staticSwitch36_g13219 = staticSwitch34_g13219;
                #endif
                #ifdef _ENABLEPOISON_ON
                float temp_output_41_0_g13255 = temp_output_40_0_g13219;
                float linValue16_g13257 = tex2D( _UberNoiseTexture, ( ( ( temp_output_41_0_g13255 * _PoisonNoiseSpeed ) + temp_output_41_0_g13219 ) * _PoisonNoiseScale ) ).r;
                float localMyCustomExpression16_g13257 = MyCustomExpression16_g13257( linValue16_g13257 );
                float3 temp_output_24_0_g13255 = (_PoisonColor).rgb;
                float4 temp_output_1_0_g13255 = staticSwitch36_g13219;
                float3 temp_output_28_0_g13255 = (temp_output_1_0_g13255).rgb;
                float4 break2_g13256 = float4( temp_output_28_0_g13255 , 0.0 );
                float3 lerpResult32_g13255 = lerp( temp_output_28_0_g13255 , ( temp_output_24_0_g13255 * ( ( break2_g13256.x + break2_g13256.x + break2_g13256.y + break2_g13256.y + break2_g13256.y + break2_g13256.z ) / 6.0 ) ) , ( _PoisonFade * _PoisonRecolorFactor ));
                float4 appendResult27_g13255 = (float4(( ( max( pow( max( abs( ( ( ( localMyCustomExpression16_g13257 + ( temp_output_41_0_g13255 * _PoisonShiftSpeed ) ) % 1.0 ) + -0.5 ) ), 0.0001 ) , max( _PoisonDensity, 0.0001 ) ), 0.0 ) * temp_output_24_0_g13255 * _PoisonFade * _PoisonNoiseBrightness ) + lerpResult32_g13255 ) , temp_output_1_0_g13255.a));
                float4 staticSwitch39_g13219 = appendResult27_g13255;
                #else
                float4 staticSwitch39_g13219 = staticSwitch36_g13219;
                #endif
                float4 temp_output_10_0_g13259 = staticSwitch39_g13219;
                #ifdef _ENABLEENCHANTED_ON
                float3 temp_output_12_0_g13259 = (temp_output_10_0_g13259).rgb;
                float2 temp_output_2_0_g13259 = temp_output_41_0_g13219;
                float temp_output_1_0_g13259 = temp_output_40_0_g13219;
                float2 temp_output_6_0_g13259 = ( temp_output_1_0_g13259 * _EnchantedSpeed );
                float linValue16_g13262 = tex2D( _UberNoiseTexture, ( ( ( temp_output_2_0_g13259 - ( ( temp_output_6_0_g13259 + float2( 1.234,5.6789 ) ) * float2( 0.95,1.05 ) ) ) * _EnchantedScale ) * float2( 1,1 ) ) ).r;
                float localMyCustomExpression16_g13262 = MyCustomExpression16_g13262( linValue16_g13262 );
                float linValue16_g13260 = tex2D( _UberNoiseTexture, ( ( ( temp_output_6_0_g13259 + temp_output_2_0_g13259 ) * _EnchantedScale ) * float2( 1,1 ) ) ).r;
                float localMyCustomExpression16_g13260 = MyCustomExpression16_g13260( linValue16_g13260 );
                float temp_output_36_0_g13259 = ( localMyCustomExpression16_g13262 + localMyCustomExpression16_g13260 );
                float temp_output_43_0_g13259 = ( temp_output_36_0_g13259 * 0.5 );
                float3 lerpResult42_g13259 = lerp( (_EnchantedLowColor).rgb , (_EnchantedHighColor).rgb , temp_output_43_0_g13259);
                float3 hsvTorgb53_g13259 = HSVToRGB( float3(( ( temp_output_43_0_g13259 * _EnchantedRainbowDensity ) + ( _EnchantedRainbowSpeed * temp_output_1_0_g13259 ) ),_EnchantedRainbowSaturation,1.0) );
                #ifdef _ENCHANTEDRAINBOWTOGGLE_ON
                float3 staticSwitch50_g13259 = hsvTorgb53_g13259;
                #else
                float3 staticSwitch50_g13259 = lerpResult42_g13259;
                #endif
                float4 break2_g13261 = temp_output_10_0_g13259;
                float3 temp_output_40_0_g13259 = ( staticSwitch50_g13259 * pow( max( ( ( break2_g13261.x + break2_g13261.x + break2_g13261.y + break2_g13261.y + break2_g13261.y + break2_g13261.z ) / 6.0 ), 0.0001 ) , max( _EnchantedContrast, 0.0001 ) ) * _EnchantedBrightness );
                float temp_output_45_0_g13259 = ( max( ( temp_output_36_0_g13259 - _EnchantedReduce ), 0.0 ) * _EnchantedFade );
                float3 lerpResult44_g13259 = lerp( temp_output_12_0_g13259 , temp_output_40_0_g13259 , temp_output_45_0_g13259);
                #ifdef _ENCHANTEDLERPTOGGLE_ON
                float3 staticSwitch47_g13259 = lerpResult44_g13259;
                #else
                float3 staticSwitch47_g13259 = ( temp_output_12_0_g13259 + ( temp_output_40_0_g13259 * temp_output_45_0_g13259 ) );
                #endif
                float4 appendResult19_g13259 = (float4(staticSwitch47_g13259 , temp_output_10_0_g13259.a));
                float4 staticSwitch11_g13259 = appendResult19_g13259;
                #else
                float4 staticSwitch11_g13259 = temp_output_10_0_g13259;
                #endif
                float4 temp_output_1_0_g13264 = staticSwitch11_g13259;
                #ifdef _ENABLESHIFTING_ON
                float4 break5_g13264 = temp_output_1_0_g13264;
                float3 appendResult32_g13264 = (float3(break5_g13264.r , break5_g13264.g , break5_g13264.b));
                float4 break2_g13265 = temp_output_1_0_g13264;
                float temp_output_4_0_g13264 = ( ( break2_g13265.x + break2_g13265.x + break2_g13265.y + break2_g13265.y + break2_g13265.y + break2_g13265.z ) / 6.0 );
                float temp_output_11_0_g13264 = ( ( ( temp_output_4_0_g13264 + ( temp_output_40_0_g13219 * _ShiftingSpeed ) ) * _ShiftingDensity ) % 1.0 );
                float3 lerpResult20_g13264 = lerp( (_ShiftingColorA).rgb , (_ShiftingColorB).rgb , ( abs( ( temp_output_11_0_g13264 - 0.5 ) ) * 2.0 ));
                float3 hsvTorgb12_g13264 = HSVToRGB( float3(temp_output_11_0_g13264,_ShiftingSaturation,_ShiftingBrightness) );
                #ifdef _SHIFTINGRAINBOWTOGGLE_ON
                float3 staticSwitch26_g13264 = hsvTorgb12_g13264;
                #else
                float3 staticSwitch26_g13264 = ( lerpResult20_g13264 * _ShiftingBrightness );
                #endif
                float3 lerpResult31_g13264 = lerp( appendResult32_g13264 , ( staticSwitch26_g13264 * pow( max( temp_output_4_0_g13264, 0.0001 ) , max( _ShiftingContrast, 0.0001 ) ) ) , _ShiftingFade);
                float4 appendResult6_g13264 = (float4(lerpResult31_g13264 , break5_g13264.a));
                float4 staticSwitch33_g13264 = appendResult6_g13264;
                #else
                float4 staticSwitch33_g13264 = temp_output_1_0_g13264;
                #endif
                float4 temp_output_5_0_g13271 = staticSwitch33_g13264;
                #ifdef _ENABLETEXTURELAYER1_ON
                float4 break6_g13271 = temp_output_5_0_g13271;
                float3 appendResult11_g13271 = (float3(break6_g13271.r , break6_g13271.g , break6_g13271.b));
                float temp_output_27_0_g13271 = temp_output_40_0_g13219;
                #ifdef _TEXTURELAYER1SCROLLTOGGLE_ON
                float2 staticSwitch73_g13271 = ( _TextureLayer1Offset + ( _TextureLayer1ScrollSpeed * temp_output_27_0_g13271 ) );
                #else
                float2 staticSwitch73_g13271 = _TextureLayer1Offset;
                #endif
                float2 temp_output_72_0_g13271 = ( ( _TextureLayer1Scale * temp_output_41_0_g13219 ) - staticSwitch73_g13271 );
                float2 temp_cast_90 = (_TextureLayer1EdgeClip).xx;
                float2 UV10_g13272 = ( ( ( ( ( ( ( ( ( temp_output_72_0_g13271 % float2( 1,1 ) ) + float2( 1,1 ) ) % float2( 1,1 ) ) - float2( 0.5,0.5 ) ) * ( float2( 1,1 ) - temp_cast_90 ) ) + float2( 0.5,0.5 ) ) % float2( 1,1 ) ) + float2( 1,1 ) ) % float2( 1,1 ) );
                int Width10_g13272 = _TextureLayer1Columns;
                int Height10_g13272 = _TextureLayer1Rows;
                float Tile10_g13272 = round( ( ( _TextureLayer1Speed * temp_output_27_0_g13271 ) + _TextureLayer1StartFrame ) );
                float2 Invert10_g13272 = float2( 0,1 );
                float2 localMyCustomExpression10_g13272 = MyCustomExpression10_g13272( UV10_g13272 , Width10_g13272 , Height10_g13272 , Tile10_g13272 , Invert10_g13272 );
                #ifdef _TEXTURELAYER1SHEETTOGGLE_ON
                float2 staticSwitch20_g13271 = localMyCustomExpression10_g13272;
                #else
                float2 staticSwitch20_g13271 = temp_output_72_0_g13271;
                #endif
                float4 tex2DNode3_g13271 = tex2D( _TextureLayer1Texture, staticSwitch20_g13271 );
                float3 appendResult13_g13271 = (float3(tex2DNode3_g13271.r , tex2DNode3_g13271.g , tex2DNode3_g13271.b));
                float3 appendResult18_g13271 = (float3(_TextureLayer1Color.r , _TextureLayer1Color.g , _TextureLayer1Color.b));
                float3 temp_output_16_0_g13271 = ( appendResult13_g13271 * appendResult18_g13271 );
                float4 break2_g13273 = temp_output_5_0_g13271;
                #ifdef _TEXTURELAYER1CONTRASTTOGGLE_ON
                float3 staticSwitch80_g13271 = ( pow( max( ( ( break2_g13273.x + break2_g13273.x + break2_g13273.y + break2_g13273.y + break2_g13273.y + break2_g13273.z ) / 6.0 ), 0.0001 ) , max( _TextureLayer1Contrast, 0.0001 ) ) * temp_output_16_0_g13271 );
                #else
                float3 staticSwitch80_g13271 = temp_output_16_0_g13271;
                #endif
                float3 lerpResult12_g13271 = lerp( appendResult11_g13271 , staticSwitch80_g13271 , ( tex2DNode3_g13271.a * _TextureLayer1Fade ));
                float4 appendResult14_g13271 = (float4(lerpResult12_g13271 , break6_g13271.a));
                float4 staticSwitch15_g13271 = appendResult14_g13271;
                #else
                float4 staticSwitch15_g13271 = temp_output_5_0_g13271;
                #endif
                float4 temp_output_5_0_g13267 = staticSwitch15_g13271;
                #ifdef _ENABLETEXTURELAYER2_ON
                float4 break6_g13267 = temp_output_5_0_g13267;
                float3 appendResult11_g13267 = (float3(break6_g13267.r , break6_g13267.g , break6_g13267.b));
                float temp_output_27_0_g13267 = temp_output_40_0_g13219;
                #ifdef _TEXTURELAYER2SCROLLTOGGLE_ON
                float2 staticSwitch73_g13267 = ( _TextureLayer2Offset + ( _TextureLayer2ScrollSpeed * temp_output_27_0_g13267 ) );
                #else
                float2 staticSwitch73_g13267 = _TextureLayer2Offset;
                #endif
                float2 temp_output_72_0_g13267 = ( ( _TextureLayer2Scale * temp_output_41_0_g13219 ) - staticSwitch73_g13267 );
                float2 temp_cast_93 = (_TextureLayer2EdgeClip).xx;
                float2 UV10_g13268 = ( ( ( ( ( ( ( ( ( temp_output_72_0_g13267 % float2( 1,1 ) ) + float2( 1,1 ) ) % float2( 1,1 ) ) - float2( 0.5,0.5 ) ) * ( float2( 1,1 ) - temp_cast_93 ) ) + float2( 0.5,0.5 ) ) % float2( 1,1 ) ) + float2( 1,1 ) ) % float2( 1,1 ) );
                int Width10_g13268 = _TextureLayer2Columns;
                int Height10_g13268 = _TextureLayer2Rows;
                float Tile10_g13268 = round( ( ( _TextureLayer2Speed * temp_output_27_0_g13267 ) + _TextureLayer2StartFrame ) );
                float2 Invert10_g13268 = float2( 0,1 );
                float2 localMyCustomExpression10_g13268 = MyCustomExpression10_g13268( UV10_g13268 , Width10_g13268 , Height10_g13268 , Tile10_g13268 , Invert10_g13268 );
                #ifdef _TEXTURELAYER2SHEETTOGGLE_ON
                float2 staticSwitch20_g13267 = localMyCustomExpression10_g13268;
                #else
                float2 staticSwitch20_g13267 = temp_output_72_0_g13267;
                #endif
                float4 tex2DNode3_g13267 = tex2D( _TextureLayer2Texture, staticSwitch20_g13267 );
                float3 appendResult13_g13267 = (float3(tex2DNode3_g13267.r , tex2DNode3_g13267.g , tex2DNode3_g13267.b));
                float3 appendResult18_g13267 = (float3(_TextureLayer2Color.r , _TextureLayer2Color.g , _TextureLayer2Color.b));
                float3 temp_output_16_0_g13267 = ( appendResult13_g13267 * appendResult18_g13267 );
                float4 break2_g13269 = temp_output_5_0_g13267;
                #ifdef _TEXTURELAYER2CONTRASTTOGGLE_ON
                float3 staticSwitch84_g13267 = ( pow( max( ( ( break2_g13269.x + break2_g13269.x + break2_g13269.y + break2_g13269.y + break2_g13269.y + break2_g13269.z ) / 6.0 ), 0.0001 ) , max( _TextureLayer2Contrast, 0.0001 ) ) * temp_output_16_0_g13267 );
                #else
                float3 staticSwitch84_g13267 = temp_output_16_0_g13267;
                #endif
                float3 lerpResult12_g13267 = lerp( appendResult11_g13267 , staticSwitch84_g13267 , ( tex2DNode3_g13267.a * _TextureLayer2Fade ));
                float4 appendResult14_g13267 = (float4(lerpResult12_g13267 , break6_g13267.a));
                float4 staticSwitch15_g13267 = appendResult14_g13267;
                #else
                float4 staticSwitch15_g13267 = temp_output_5_0_g13267;
                #endif
                float4 temp_output_473_0 = staticSwitch15_g13267;
                #ifdef _ENABLEFULLDISTORTION_ON
                float4 break4_g13275 = temp_output_473_0;
                float fullDistortionAlpha164 = _FullDistortionFade;
                float4 appendResult5_g13275 = (float4(break4_g13275.r , break4_g13275.g , break4_g13275.b , ( break4_g13275.a * fullDistortionAlpha164 )));
                float4 staticSwitch77 = appendResult5_g13275;
                #else
                float4 staticSwitch77 = temp_output_473_0;
                #endif
                #ifdef _ENABLEDIRECTIONALDISTORTION_ON
                float4 break4_g13276 = staticSwitch77;
                float directionalDistortionAlpha167 = (( _DirectionalDistortionInvert )?( ( 1.0 - clampResult154_g13121 ) ):( clampResult154_g13121 ));
                float4 appendResult5_g13276 = (float4(break4_g13276.r , break4_g13276.g , break4_g13276.b , ( break4_g13276.a * directionalDistortionAlpha167 )));
                float4 staticSwitch75 = appendResult5_g13276;
                #else
                float4 staticSwitch75 = staticSwitch77;
                #endif
                float4 temp_output_1_0_g13277 = staticSwitch75;
                float4 temp_output_1_0_g13278 = temp_output_1_0_g13277;
#ifdef _ENABLEFULLALPHADISSOLVE_ON
                float temp_output_53_0_g13278 = max( _FullAlphaDissolveWidth, 0.001 );
				#endif
                float2 temp_output_18_0_g13277 = shaderPosition235;
                #ifdef _ENABLEFULLALPHADISSOLVE_ON
                float linValue16_g13279 = tex2D( _UberNoiseTexture, ( temp_output_18_0_g13277 * _FullAlphaDissolveNoiseScale ) ).r;
                float localMyCustomExpression16_g13279 = MyCustomExpression16_g13279( linValue16_g13279 );
                float clampResult17_g13278 = clamp( ( ( ( _FullAlphaDissolveFade * ( 1.0 + temp_output_53_0_g13278 ) ) - localMyCustomExpression16_g13279 ) / temp_output_53_0_g13278 ) , 0.0 , 1.0 );
                float4 appendResult3_g13278 = (float4((temp_output_1_0_g13278).rgb , ( temp_output_1_0_g13278.a * clampResult17_g13278 )));
                float4 staticSwitch3_g13277 = appendResult3_g13278;
                #else
                float4 staticSwitch3_g13277 = temp_output_1_0_g13277;
                #endif
                #ifdef _ENABLEFULLGLOWDISSOLVE_ON
                float linValue16_g13287 = tex2D( _UberNoiseTexture, ( temp_output_18_0_g13277 * _FullGlowDissolveNoiseScale ) ).r;
                float localMyCustomExpression16_g13287 = MyCustomExpression16_g13287( linValue16_g13287 );
                float temp_output_5_0_g13286 = localMyCustomExpression16_g13287;
                float temp_output_61_0_g13286 = step( temp_output_5_0_g13286 , _FullGlowDissolveFade );
                float temp_output_53_0_g13286 = max( ( _FullGlowDissolveFade * _FullGlowDissolveWidth ), 0.001 );
                float4 temp_output_1_0_g13286 = staticSwitch3_g13277;
                float4 appendResult3_g13286 = (float4(( ( (_FullGlowDissolveEdgeColor).rgb * ( temp_output_61_0_g13286 - step( temp_output_5_0_g13286 , ( ( _FullGlowDissolveFade * ( 1.01 + temp_output_53_0_g13286 ) ) - temp_output_53_0_g13286 ) ) ) ) + (temp_output_1_0_g13286).rgb ) , ( temp_output_1_0_g13286.a * temp_output_61_0_g13286 )));
                float4 staticSwitch5_g13277 = appendResult3_g13286;
                #else
                float4 staticSwitch5_g13277 = staticSwitch3_g13277;
                #endif
                #ifdef _ENABLESOURCEALPHADISSOLVE_ON
                float4 temp_output_1_0_g13288 = staticSwitch5_g13277;
                float2 temp_output_76_0_g13288 = temp_output_18_0_g13277;
                float linValue16_g13289 = tex2D( _UberNoiseTexture, ( temp_output_76_0_g13288 * _SourceAlphaDissolveNoiseScale ) ).r;
                float localMyCustomExpression16_g13289 = MyCustomExpression16_g13289( linValue16_g13289 );
                float clampResult17_g13288 = clamp( ( ( _SourceAlphaDissolveFade - ( distance( _SourceAlphaDissolvePosition , temp_output_76_0_g13288 ) + ( localMyCustomExpression16_g13289 * _SourceAlphaDissolveNoiseFactor ) ) ) / max( _SourceAlphaDissolveWidth, 0.001 ) ) , 0.0 , 1.0 );
                float4 appendResult3_g13288 = (float4((temp_output_1_0_g13288).rgb , ( temp_output_1_0_g13288.a * (( _SourceAlphaDissolveInvert )?( ( 1.0 - clampResult17_g13288 ) ):( clampResult17_g13288 )) )));
                float4 staticSwitch8_g13277 = appendResult3_g13288;
                #else
                float4 staticSwitch8_g13277 = staticSwitch5_g13277;
                #endif
                #ifdef _ENABLESOURCEGLOWDISSOLVE_ON
                float2 temp_output_90_0_g13284 = temp_output_18_0_g13277;
                float linValue16_g13285 = tex2D( _UberNoiseTexture, ( temp_output_90_0_g13284 * _SourceGlowDissolveNoiseScale ) ).r;
                float localMyCustomExpression16_g13285 = MyCustomExpression16_g13285( linValue16_g13285 );
                float temp_output_65_0_g13284 = ( distance( _SourceGlowDissolvePosition , temp_output_90_0_g13284 ) + ( localMyCustomExpression16_g13285 * _SourceGlowDissolveNoiseFactor ) );
                float temp_output_75_0_g13284 = step( temp_output_65_0_g13284 , _SourceGlowDissolveFade );
                float temp_output_76_0_g13284 = step( temp_output_65_0_g13284 , ( _SourceGlowDissolveFade - max( _SourceGlowDissolveWidth, 0.001 ) ) );
                float4 temp_output_1_0_g13284 = staticSwitch8_g13277;
                float4 appendResult3_g13284 = (float4(( ( max( ( temp_output_75_0_g13284 - temp_output_76_0_g13284 ), 0.0 ) * (_SourceGlowDissolveEdgeColor).rgb ) + (temp_output_1_0_g13284).rgb ) , ( temp_output_1_0_g13284.a * (( _SourceGlowDissolveInvert )?( ( 1.0 - temp_output_76_0_g13284 ) ):( temp_output_75_0_g13284 )) )));
                float4 staticSwitch9_g13277 = appendResult3_g13284;
                #else
                float4 staticSwitch9_g13277 = staticSwitch8_g13277;
                #endif
                #ifdef _ENABLEDIRECTIONALALPHAFADE_ON
                float4 temp_output_1_0_g13280 = staticSwitch9_g13277;
                float2 temp_output_161_0_g13280 = temp_output_18_0_g13277;
                float3 rotatedValue136_g13280 = RotateAroundAxis( float3( 0,0,0 ), float3( temp_output_161_0_g13280 ,  0.0 ), float3( 0,0,1 ), ( ( ( _DirectionalAlphaFadeRotation / 180.0 ) + -0.25 ) * UNITY_PI ) );
                float3 break130_g13280 = rotatedValue136_g13280;
                float linValue16_g13281 = tex2D( _UberNoiseTexture, ( temp_output_161_0_g13280 * _DirectionalAlphaFadeNoiseScale ) ).r;
                float localMyCustomExpression16_g13281 = MyCustomExpression16_g13281( linValue16_g13281 );
                float clampResult154_g13280 = clamp( ( ( break130_g13280.x + break130_g13280.y + _DirectionalAlphaFadeFade + ( localMyCustomExpression16_g13281 * _DirectionalAlphaFadeNoiseFactor ) ) / max( _DirectionalAlphaFadeWidth, 0.001 ) ) , 0.0 , 1.0 );
                float4 appendResult3_g13280 = (float4((temp_output_1_0_g13280).rgb , ( temp_output_1_0_g13280.a * (( _DirectionalAlphaFadeInvert )?( ( 1.0 - clampResult154_g13280 ) ):( clampResult154_g13280 )) )));
                float4 staticSwitch11_g13277 = appendResult3_g13280;
                #else
                float4 staticSwitch11_g13277 = staticSwitch9_g13277;
                #endif
                #ifdef _ENABLEDIRECTIONALGLOWFADE_ON
                float2 temp_output_171_0_g13282 = temp_output_18_0_g13277;
                float3 rotatedValue136_g13282 = RotateAroundAxis( float3( 0,0,0 ), float3( temp_output_171_0_g13282 ,  0.0 ), float3( 0,0,1 ), ( ( ( _DirectionalGlowFadeRotation / 180.0 ) + -0.25 ) * UNITY_PI ) );
                float3 break130_g13282 = rotatedValue136_g13282;
                float linValue16_g13283 = tex2D( _UberNoiseTexture, ( temp_output_171_0_g13282 * _DirectionalGlowFadeNoiseScale ) ).r;
                float localMyCustomExpression16_g13283 = MyCustomExpression16_g13283( linValue16_g13283 );
                float temp_output_168_0_g13282 = max( ( ( break130_g13282.x + break130_g13282.y + _DirectionalGlowFadeFade + ( localMyCustomExpression16_g13283 * _DirectionalGlowFadeNoiseFactor ) ) / max( _DirectionalGlowFadeWidth, 0.001 ) ), 0.0 );
                float temp_output_161_0_g13282 = step( 0.1 , (( _DirectionalGlowFadeInvert )?( ( 1.0 - temp_output_168_0_g13282 ) ):( temp_output_168_0_g13282 )) );
                float4 temp_output_1_0_g13282 = staticSwitch11_g13277;
                float clampResult154_g13282 = clamp( temp_output_161_0_g13282 , 0.0 , 1.0 );
                float4 appendResult3_g13282 = (float4(( ( (_DirectionalGlowFadeEdgeColor).rgb * ( temp_output_161_0_g13282 - step( 1.0 , (( _DirectionalGlowFadeInvert )?( ( 1.0 - temp_output_168_0_g13282 ) ):( temp_output_168_0_g13282 )) ) ) ) + (temp_output_1_0_g13282).rgb ) , ( temp_output_1_0_g13282.a * clampResult154_g13282 )));
                float4 staticSwitch15_g13277 = appendResult3_g13282;
                #else
                float4 staticSwitch15_g13277 = staticSwitch11_g13277;
                #endif
                #ifdef _ENABLEHALFTONE_ON
                float4 temp_output_1_0_g13290 = staticSwitch15_g13277;
                float2 temp_output_126_0_g13290 = temp_output_18_0_g13277;
                float temp_output_121_0_g13290 = max( ( ( _HalftoneFade - distance( _HalftonePosition , temp_output_126_0_g13290 ) ) / max( 0.01, _HalftoneFadeWidth ) ), 0.0 );
                float2 appendResult11_g13291 = (float2(temp_output_121_0_g13290 , temp_output_121_0_g13290));
                float temp_output_17_0_g13291 = length( ( (( ( abs( temp_output_126_0_g13290 ) * _HalftoneTiling ) % float2( 1,1 ) )*2.0 + -1.0) / appendResult11_g13291 ) );
                float clampResult17_g13290 = clamp( saturate( ( ( 1.0 - temp_output_17_0_g13291 ) / fwidth( temp_output_17_0_g13291 ) ) ) , 0.0 , 1.0 );
                float4 appendResult3_g13290 = (float4((temp_output_1_0_g13290).rgb , ( temp_output_1_0_g13290.a * (( _HalftoneInvert )?( ( 1.0 - clampResult17_g13290 ) ):( clampResult17_g13290 )) )));
                float4 staticSwitch13_g13277 = appendResult3_g13290;
                #else
                float4 staticSwitch13_g13277 = staticSwitch15_g13277;
                #endif
                #ifdef _ENABLEADDCOLOR_ON
                float3 temp_output_3_0_g13293 = (_AddColorColor).rgb;
                float2 uv_AddColorMask = IN.texcoord.xy * _AddColorMask_ST.xy + _AddColorMask_ST.zw;
                float4 tex2DNode19_g13293 = tex2D( _AddColorMask, uv_AddColorMask );
                #ifdef _ADDCOLORMASKTOGGLE_ON
                float3 staticSwitch16_g13293 = ( temp_output_3_0_g13293 * ( (tex2DNode19_g13293).rgb * tex2DNode19_g13293.a ) );
                #else
                float3 staticSwitch16_g13293 = temp_output_3_0_g13293;
                #endif
                float4 temp_output_1_0_g13293 = staticSwitch13_g13277;
                float4 break2_g13295 = temp_output_1_0_g13293;
                #ifdef _ADDCOLORCONTRASTTOGGLE_ON
                float3 staticSwitch17_g13293 = ( staticSwitch16_g13293 * pow( max( ( ( break2_g13295.x + break2_g13295.x + break2_g13295.y + break2_g13295.y + break2_g13295.y + break2_g13295.z ) / 6.0 ), 0.0001 ) , max( _AddColorContrast, 0.0001 ) ) );
                #else
                float3 staticSwitch17_g13293 = staticSwitch16_g13293;
                #endif
                float4 appendResult6_g13293 = (float4(( ( staticSwitch17_g13293 * _AddColorFade ) + (temp_output_1_0_g13293).rgb ) , temp_output_1_0_g13293.a));
                float4 staticSwitch5_g13292 = appendResult6_g13293;
                #else
                float4 staticSwitch5_g13292 = staticSwitch13_g13277;
                #endif
                #ifdef _ENABLEALPHATINT_ON
                float4 temp_output_1_0_g13296 = staticSwitch5_g13292;
                float3 lerpResult4_g13296 = lerp( (temp_output_1_0_g13296).rgb , (_AlphaTintColor).rgb , ( ( 1.0 - temp_output_1_0_g13296.a ) * step( _AlphaTintMinAlpha , temp_output_1_0_g13296.a ) * _AlphaTintFade ));
                float4 appendResult13_g13296 = (float4(lerpResult4_g13296 , temp_output_1_0_g13296.a));
                float4 staticSwitch11_g13292 = appendResult13_g13296;
                #else
                float4 staticSwitch11_g13292 = staticSwitch5_g13292;
                #endif
                #ifdef _ENABLESTRONGTINT_ON
                float4 temp_output_1_0_g13297 = staticSwitch11_g13292;
                float3 temp_output_6_0_g13297 = (_StrongTintTint).rgb;
                float2 uv_StrongTintMask = IN.texcoord.xy * _StrongTintMask_ST.xy + _StrongTintMask_ST.zw;
                float4 tex2DNode23_g13297 = tex2D( _StrongTintMask, uv_StrongTintMask );
                #ifdef _STRONGTINTMASKTOGGLE_ON
                float3 staticSwitch21_g13297 = ( temp_output_6_0_g13297 * ( (tex2DNode23_g13297).rgb * tex2DNode23_g13297.a ) );
                #else
                float3 staticSwitch21_g13297 = temp_output_6_0_g13297;
                #endif
                float4 break2_g13299 = temp_output_1_0_g13297;
                #ifdef _STRONGTINTCONTRASTTOGGLE_ON
                float3 staticSwitch22_g13297 = ( pow( max( ( ( break2_g13299.x + break2_g13299.x + break2_g13299.y + break2_g13299.y + break2_g13299.y + break2_g13299.z ) / 6.0 ), 0.0001 ) , max( _StrongTintContrast, 0.0001 ) ) * staticSwitch21_g13297 );
                #else
                float3 staticSwitch22_g13297 = staticSwitch21_g13297;
                #endif
                float3 lerpResult7_g13297 = lerp( (temp_output_1_0_g13297).rgb , staticSwitch22_g13297 , _StrongTintFade);
                float4 appendResult9_g13297 = (float4(lerpResult7_g13297 , (temp_output_1_0_g13297).a));
                float4 staticSwitch7_g13292 = appendResult9_g13297;
                #else
                float4 staticSwitch7_g13292 = staticSwitch11_g13292;
                #endif
                float4 temp_output_2_0_g13300 = staticSwitch7_g13292;
                #ifdef _ENABLESHADOW_ON
                float4 break4_g13302 = temp_output_2_0_g13300;
                float3 appendResult5_g13302 = (float3(break4_g13302.r , break4_g13302.g , break4_g13302.b));
                float2 appendResult10_g13301 = (float2(_MainTex_TexelSize.z , _MainTex_TexelSize.w));
                float2 appendResult2_g13301 = (float2(1.0 , ( _MainTex_TexelSize.z / _MainTex_TexelSize.w )));
                #ifdef _RESIZABLETEXTURE_ON
                float2 staticSwitch9_g13301 = appendResult2_g13301;
                #else
                float2 staticSwitch9_g13301 = ( float2( 100,100 ) / appendResult10_g13301 );
                #endif
                float4 appendResult85_g13300 = (float4(_ShadowColor.r , _ShadowColor.g , _ShadowColor.b , ( _ShadowFade * tex2D( _MainTex, ( finalUV146 - ( staticSwitch9_g13301 * _ShadowOffset ) ) ).a )));
                float4 break6_g13302 = appendResult85_g13300;
                float3 appendResult7_g13302 = (float3(break6_g13302.r , break6_g13302.g , break6_g13302.b));
                float temp_output_11_0_g13302 = ( ( 1.0 - break4_g13302.a ) * break6_g13302.a );
                float temp_output_32_0_g13302 = ( break4_g13302.a + temp_output_11_0_g13302 );
                float4 appendResult18_g13302 = (float4(( ( ( appendResult5_g13302 * break4_g13302.a ) + ( appendResult7_g13302 * temp_output_11_0_g13302 ) ) * ( 1.0 / max( temp_output_32_0_g13302, 0.01 ) ) ) , temp_output_32_0_g13302));
                float4 staticSwitch82_g13300 = appendResult18_g13302;
                #else
                float4 staticSwitch82_g13300 = temp_output_2_0_g13300;
                #endif
                float4 break4_g13303 = staticSwitch82_g13300;
                #ifdef _ENABLECUSTOMFADE_ON
                float staticSwitch8_g13141 = 1.0;
                #else
                float staticSwitch8_g13141 = IN.color.a;
                #endif
                #ifdef _ENABLESMOKE_ON
                float staticSwitch9_g13141 = 1.0;
                #else
                float staticSwitch9_g13141 = staticSwitch8_g13141;
                #endif
                float customVertexAlpha193 = staticSwitch9_g13141;
                float4 appendResult5_g13303 = (float4(break4_g13303.r , break4_g13303.g , break4_g13303.b , ( break4_g13303.a * customVertexAlpha193 )));
                float4 temp_output_344_0 = appendResult5_g13303;
                float4 temp_output_1_0_g13305 = temp_output_344_0;
                float4 appendResult8_g13305 = (float4(( (temp_output_1_0_g13305).rgb * (UIVertexColor501).rgb ) , temp_output_1_0_g13305.a));
                #ifdef _VERTEXTINTFIRST_ON
                float4 staticSwitch342 = temp_output_344_0;
                #else
                float4 staticSwitch342 = appendResult8_g13305;
                #endif
                float4 temp_output_1_0_g13306 = originalColor191;
                float4 appendResult8_g13306 = (float4(( (temp_output_1_0_g13306).rgb * (UIVertexColor501).rgb ) , temp_output_1_0_g13306.a));
                float4 lerpResult125 = lerp( appendResult8_g13306 , staticSwitch342 , fullFade123);
                #if defined( _SHADERFADING_NONE )
                float4 staticSwitch143 = staticSwitch342;
                #elif defined( _SHADERFADING_FULL )
                float4 staticSwitch143 = lerpResult125;
                #elif defined( _SHADERFADING_MASK )
                float4 staticSwitch143 = lerpResult125;
                #elif defined( _SHADERFADING_DISSOLVE )
                float4 staticSwitch143 = lerpResult125;
                #elif defined( _SHADERFADING_SPREAD )
                float4 staticSwitch143 = lerpResult125;
                #else
                float4 staticSwitch143 = staticSwitch342;
                #endif
                float4 temp_output_7_0_g13311 = staticSwitch143;
                #ifdef _BAKEDMATERIAL_ON
                float4 appendResult2_g13311 = (float4(( (temp_output_7_0_g13311).rgb / max( temp_output_7_0_g13311.a, 1E-05 ) ) , temp_output_7_0_g13311.a));
                float4 staticSwitch6_g13311 = appendResult2_g13311;
                #else
                float4 staticSwitch6_g13311 = temp_output_7_0_g13311;
                #endif
                

                half4 color = staticSwitch6_g13311;

                #ifdef UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                color.a *= m.x * m.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                color.rgb *= color.a;

                return color;
            }
        ENDCG
        }
    }
    CustomEditor "SpriteShadersUltimate.SSUShaderGUI"
	
	Fallback Off
}
/*ASEBEGIN
Version=19912
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":411,"pos":[-3081.191,-3627.324],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":363,"pos":[-3105.9,-3835.053],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":483,"pos":[-2758.191,-3709.324],"params":["Inherit","False","_ScreenTiling","645","","11656","f5939d1b891718b468aa402ddf2c75e0","0","2","1","FLOAT2","0,0","False","12","SAMPLER2D","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":482,"pos":[-2458.77,-3622.03],"params":["Inherit","False","_WorldTiling","640","","11657","5075a3cd4854af640aa8d277732c8893","0","2","1","FLOAT2","0,0","False","12","SAMPLER2D","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.Vector4Node, AmplifyShaderEditor","id":373,"pos":[-2003.491,-3335.527],"params":["Inherit","False","Property","_SpriteSheetRect","Sprite Sheet Rect","10","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0,1,1","0,0,1,1","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.TemplateShaderPropertyNode, AmplifyShaderEditor","id":30,"pos":[1182.59,1001.108],"params":["Inherit","False","0","0","_MainTex","Shader","False","0","5","SAMPLER2D","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":460,"pos":[-2186.147,-3620.607],"params":["Inherit","False","originalUV","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":469,"pos":[-1956.314,-3488.134],"params":["Inherit","False","_PixelArtUV_1","-1","","11658","0e4f4d9760e013e4ea49a4cc7c42c155","0","2","1","FLOAT2","0,0","False","2","SAMPLER2D","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor","id":374,"pos":[-1729.456,-3326.936],"params":["Inherit","False","FLOAT2","4","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor","id":375,"pos":[-1731.491,-3207.527],"params":["Inherit","False","FLOAT2","4","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RelayNode, AmplifyShaderEditor","id":105,"pos":[1425.709,1004.581],"params":["Inherit","False","1","0","SAMPLER2D","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":449,"pos":[-1697.482,-3566.466],"params":["Inherit","False","Property","_Keyword1","Keyword 1","8","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Reference","427","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":376,"pos":[-1493.884,-3326.405],"params":["Inherit","False","spriteRectMin","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":377,"pos":[-1494.584,-3224.105],"params":["Inherit","False","spriteRectMax","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":157,"pos":[1638.393,1000.485],"params":["Inherit","False","spriteTexture","-1","True","1","0","SAMPLER2D","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":450,"pos":[-1448.75,-3526.053],"params":["Inherit","False","uvAfterPixelArt","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":370,"pos":[-1198.361,-3311.903],"params":["Inherit","False","Remap2D","-1","","11660","f79f855c0a5c94649b58f3d8127375ae","0","5","13","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","1,1","False","5","FLOAT2","0,0","False","6","FLOAT2","1,1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.TexturePropertyNode, AmplifyShaderEditor","id":101,"pos":[2238.417,1562.63],"params":["Inherit","True","Property","_UberNoiseTexture","Uber Noise Texture","42","0","Create","True","0","0","0","False","0","False","","b8d18cd117976254d94a812a0bfc336e","b8d18cd117976254d94a812a0bfc336e","False","white","Auto","Texture2D","False","-1","0","2","SAMPLER2D","0","SAMPLERSTATE","1"]}
{"type":"AmplifyShaderEditor.TexelSizeNode, AmplifyShaderEditor","id":438,"pos":[1931.978,1144.547],"params":["Inherit","False","-1","Create","1","0","SAMPLER2D","","False","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":366,"pos":[-905.3608,-3353.903],"params":["Inherit","False","Property","_SpriteSheetFix","Sprite Sheet Fix","9","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","False","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RelayNode, AmplifyShaderEditor","id":99,"pos":[2506.903,1635.005],"params":["Inherit","False","1","0","SAMPLER2D","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":435,"pos":[2252.064,903.7132],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":432,"pos":[2227.661,1200.654],"params":["Inherit","False","False","False","True","True","1","0","FLOAT4","0,0,0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":475,"pos":[-584.1226,-3343.809],"params":["Inherit","False","fixedUV","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":477,"pos":[-582.6621,-3244.321],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":159,"pos":[2660.32,1715.519],"params":["Inherit","False","uberNoiseTexture","-1","True","1","0","SAMPLER2D","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.IntNode, AmplifyShaderEditor","id":499,"pos":[-2720,-48],"params":["Inherit","False","Property","_UIVertexColorAlwaysGammaSpace","UIVertexColorAlwaysGammaSpace","5","1","[HideInInspector]","Create","True","0","0","0","True","0","False","Object","-1","","0","0","False","0","0","0","1","INT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":434,"pos":[2534.932,1066.922],"params":["Inherit","False","2","2","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":365,"pos":[-372.9774,-3275.82],"params":["Inherit","False","_UberInteractive","556","","11663","f8a4d7008519ad249b29e4a9381f963f","0","2","9","FLOAT","0","False","3","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":253,"pos":[-334.9839,-3014.146],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":184,"pos":[-340.3444,-2931.6],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":189,"pos":[-2505.721,-234.4758],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":147,"pos":[-2484.428,-386.3136],"params":["Inherit","False","146","finalUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":500,"pos":[-2384,-48],"params":["Inherit","False","UIVertex","-1","","13092","df2da7897c6c4a5489965ec6027965da","0","1","3","INT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.FloorOpNode, AmplifyShaderEditor","id":433,"pos":[2745.127,1095.848],"params":["Inherit","False","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RelayNode, AmplifyShaderEditor","id":84,"pos":[-178.5299,-3184.649],"params":["Inherit","False","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":79,"pos":[-47.4363,-2946.944],"params":["Inherit","False","_FullDistortion","485","","13093","62960fe27c1c398408207bb462ffd10e","0","3","195","FLOAT2","0,0","False","160","FLOAT2","0,0","False","194","SAMPLER2D","","False","2","FLOAT2","174","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":254,"pos":[496.0161,-2937.146],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":188,"pos":[476.926,-2831.78],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":160,"pos":[658.3505,-580.0461],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":244,"pos":[685.5539,-740.5018],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":243,"pos":[665.8691,-664.6964],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":471,"pos":[-2266.589,-335.832],"params":["Inherit","False","_UberSample","603","","13096","1028d755b36e2b04da25c3b882a2e2ec","0","2","1","FLOAT2","0,0","False","2","SAMPLER2D","","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":501,"pos":[-1968,-48],"params":["Inherit","False","UIVertexColor","-1","True","1","0","FLOAT4","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.SimpleDivideOpNode, AmplifyShaderEditor","id":436,"pos":[2945.127,1149.848],"params":["Inherit","False","2","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":83,"pos":[355.5295,-3077.305],"params":["Inherit","False","Property","_EnableShine","Enable Shine","484","0","Create","True","0","0","0","False","0","False","","1","0","0","True","","Toggle","2","Key0","Key1","Reference","77","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":81,"pos":[747.3577,-2918.135],"params":["Inherit","False","_DirectionalDistortion","473","","13121","30e6ac39427ee11419083602d572972f","0","3","182","FLOAT2","0,0","False","160","FLOAT2","0,0","False","181","SAMPLER2D","","False","2","FLOAT2","174","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":53,"pos":[1165.579,-2580.498],"params":["Inherit","False","Property","_HologramFade","Hologram: Fade","218","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","1","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":102,"pos":[919.0109,-667.4209],"params":["Inherit","False","_GlitchPre","233","","13124","b8ad29d751d87bd4d9cbf14898be6163","0","3","19","FLOAT","0","False","18","FLOAT2","0,0","False","16","SAMPLER2D","","False","2","FLOAT","15","FLOAT2","0"]}
#ifdef _SHADERFADING_MASK
{"type":"AmplifyShaderEditor.TexturePropertyNode, AmplifyShaderEditor","id":204,"pos":[4801.255,1506.884],"params":["Inherit","True","Property","_FadingMask","Fading: Mask","30","0","Create","True","0","0","0","False","0","False","","None","None","False","white","Auto","Texture2D","False","-1","0","2","SAMPLER2D","0","SAMPLERSTATE","1"]}
				#endif
#ifdef _SHADERFADING_SPREAD
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":230,"pos":[4630.415,2681.855],"params":["Inherit","False","Property","_FadingNoiseFactor","Fading: Noise Factor","28","0","Create","True","0","0","0","False","0","False","Object","-1","","0.2","0","0","0","0","1","FLOAT","0"]}
				#endif
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":208,"pos":[4401.642,1937.264],"params":["Inherit","False","Property","_FadingNoiseScale","Fading: Noise Scale","29","0","Create","True","0","0","0","False","0","False","Object","-1","","0.2,0.2","0.2,0.2","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":210,"pos":[4416.092,2114.768],"params":["Inherit","False","Property","_FadingWidth","Fading: Width","27","0","Create","True","0","0","0","False","0","False","Object","-1","","0.3","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":219,"pos":[4515.66,1836.189],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
#ifdef _SHADERFADING_SPREAD
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":229,"pos":[4660.594,2553.942],"params":["Inherit","False","Property","_FadingPosition","Fading: Position","26","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0.2,0.2","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
				#endif
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":228,"pos":[4626.359,2471.966],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":261,"pos":[4535.53,1746.504],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":494,"pos":[-1944.149,-267.9059],"params":["Inherit","False","_GUIUber","0","","13126","c9d186c63c4d98140945bb82e35de84d","0","1","1","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":356,"pos":[-1686.027,-106.7738],"params":["Inherit","False","ColorMultiply","-1","","13127","1f51da7edd80c06488c56d28bc096dec","0","2","1","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":441,"pos":[3148.675,1260.326],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":437,"pos":[3093.581,1032.267],"params":["Inherit","False","Property","_PixelPerfectSpace","Pixel Perfect Space","7","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","False","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":82,"pos":[1064.56,-3052.917],"params":["Inherit","False","Property","_EnableShine","Enable Shine","472","0","Create","True","0","0","0","False","0","False","","1","0","0","True","","Toggle","2","Key0","Key1","Reference","75","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":255,"pos":[1530.016,-2640.146],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":182,"pos":[1537.252,-2554.561],"params":["Inherit","False","hologramFade","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":173,"pos":[1547.656,-2458.612],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":174,"pos":[1562.277,-2362.367],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":498,"pos":[1616,-2288],"params":["Inherit","False","Constant","_Float3","Float 1","102","0","Create","True","0","0","0","False","0","False","Object","-1","","0.5","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ScreenPosInputsNode, AmplifyShaderEditor","id":497,"pos":[1568,-2192],"params":["Float","False","0","False","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":154,"pos":[1243.538,-600.6849],"params":["Inherit","False","glitchPosition","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":152,"pos":[1246.533,-755.1426],"params":["Inherit","False","glitchFade","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":122,"pos":[3995.099,1279.389],"params":["Inherit","False","Property","_FadingFade","Fading: Fade","25","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","1","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":231,"pos":[4899.456,2440.854],"params":["Inherit","False","_UberSpreadFade","-1","","13128","777ca8ab10170fb48b24b7cd1c44f075","0","7","27","FLOAT2","0,0","False","22","FLOAT","0","False","18","SAMPLER2D","0","False","25","FLOAT2","0,0","False","23","FLOAT2","0,0","False","21","FLOAT","0","False","26","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":223,"pos":[4905.316,1828.167],"params":["Inherit","False","_UberDissolveFade","-1","","13130","cb957eb9b67f4f243aa8ba0547208263","0","5","21","FLOAT2","0,0","False","1","FLOAT","0","False","16","SAMPLER2D","0","False","18","FLOAT2","0,0","False","20","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":292,"pos":[5091.561,1459.408],"params":["Inherit","False","ShaderMasker","-1","","13132","3d25b55dbfdd24f48b9bd371bdde0e97","0","2","1","FLOAT","0","False","2","SAMPLER2D","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":354,"pos":[-1350.718,-125.6577],"params":["Inherit","False","Property","_Keyword0","Keyword 0","6","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Reference","342","True","True","All","9","1","COLOR","0,0,0,0","False","0","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","3","COLOR","0,0,0,0","False","4","COLOR","0,0,0,0","False","5","COLOR","0,0,0,0","False","6","COLOR","0,0,0,0","False","7","COLOR","0,0,0,0","False","8","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":341,"pos":[2716.61,1541.034],"params":["Inherit","False","ShaderTime","31","","13133","06a15e67904f217499045f361bad56e7","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":439,"pos":[3389.449,1182.896],"params":["Inherit","False","ShaderSpace","15","","13134","be729ef05db9c224caec82a3516038dc","0","2","61","FLOAT2","0,0","False","3","SAMPLER2D","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RelayNode, AmplifyShaderEditor","id":38,"pos":[1602.103,-2721.81],"params":["Inherit","False","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":52,"pos":[1839.482,-2552.931],"params":["Inherit","False","_HologramUV","226","","13135","7c71b1b031ffcbe48805e17b94671163","0","7","77","FLOAT","0","False","55","FLOAT","0","False","76","SAMPLER2D","","False","37","FLOAT2","0,0","False","39","SAMPLER2D","","False","81","FLOAT","0","False","79","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":256,"pos":[2394.016,-2741.146],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":155,"pos":[2400.558,-2511.178],"params":["Inherit","False","154","glitchPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":175,"pos":[2375.652,-2434.015],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":153,"pos":[2413.1,-2367.982],"params":["Inherit","False","152","glitchFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":139,"pos":[5964.391,1365.661],"params":["Inherit","False","Property","_ShaderFading","Shader Fading","24","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","KeywordEnum","5","None","Full","Mask","Dissolve","Spread","Create","True","True","All","9","1","FLOAT","0","False","0","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","4","FLOAT","0","False","5","FLOAT","0","False","6","FLOAT","0","False","7","FLOAT","0","False","8","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":149,"pos":[-977.8615,164.14],"params":["Inherit","False","146","finalUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":191,"pos":[-1018.041,-121.917],"params":["Inherit","False","originalColor","-1","True","1","0","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":179,"pos":[-1036.103,27.02582],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":237,"pos":[2948.598,1594.428],"params":["Inherit","False","shaderTime","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":235,"pos":[3662.626,1220.644],"params":["Inherit","False","shaderPosition","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":59,"pos":[2242.011,-2636.393],"params":["Inherit","False","Property","_EnableShine","Enable Shine","217","0","Create","True","0","0","0","False","0","False","","1","0","0","True","","Toggle","2","Key0","Key1","Reference","56","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":103,"pos":[2715.721,-2556.586],"params":["Inherit","False","_GlitchUV","245","","13139","2addb21417fb5d745a5abfe02cbcd453","0","5","23","FLOAT","0","False","13","FLOAT2","0,0","False","22","SAMPLER2D","","False","3","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":123,"pos":[6281.453,1414.289],"params":["Inherit","False","fullFade","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":180,"pos":[-687.1025,-126.9742],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":343,"pos":[-737.796,35.8288],"params":["Inherit","False","_UberCustomAlpha","622","","13141","d68af6e3188f53845b23cf6e39df15fe","0","3","1","COLOR","0,0,0,0","False","6","SAMPLER2D","0","False","7","FLOAT2","0,0","False","2","FLOAT","12","COLOR","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":62,"pos":[3040.934,-2600.272],"params":["Inherit","False","Property","_EnableShine","Enable Shine","232","0","Create","True","0","0","0","False","0","False","","1","0","0","True","","Toggle","2","Key0","Key1","Reference","57","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":259,"pos":[2999.016,-2403.146],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":177,"pos":[3015.115,-2149.526],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":258,"pos":[2972.016,-2323.146],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":176,"pos":[2993.115,-2238.526],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":129,"pos":[3305.944,-1988.403],"params":["Inherit","False","123","fullFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":131,"pos":[3266.866,-2134.612],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SimpleRemainderNode, AmplifyShaderEditor","id":486,"pos":[4222.693,-2046.305],"params":["Inherit","False","2","0","FLOAT2","0,0","False","1","FLOAT2","1,1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":381,"pos":[5159.958,-1852.951],"params":["Inherit","False","377","spriteRectMax","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":380,"pos":[5166.152,-1941.533],"params":["Inherit","False","376","spriteRectMin","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":148,"pos":[-614.0953,-401.0159],"params":["Inherit","False","146","finalUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":240,"pos":[-683.451,-246.0232],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":178,"pos":[-455.0759,-519.7366],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":239,"pos":[-404.7228,-125.1053],"params":["Inherit","False","_UberGenerated","579","","13146","52defa3f7cca25740a6a77f065edb382","0","4","10","FLOAT","0","False","8","SAMPLER2D","0","False","7","FLOAT2","0,0","False","1","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":242,"pos":[-432.6598,-617.0601],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":181,"pos":[-423.344,-436.9742],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":183,"pos":[-37.83691,-91.99512],"params":["Inherit","False","182","hologramFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":496,"pos":[-32,48],"params":["Inherit","False","Constant","_Float2","Float 1","102","0","Create","True","0","0","0","False","0","False","Object","-1","","0.5","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ScreenPosInputsNode, AmplifyShaderEditor","id":495,"pos":[-112,128],"params":["Float","False","0","False","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":484,"pos":[3382.41,-2373.518],"params":["Inherit","False","_UberTransformUV","490","","13151","894b1de51a5f4c74cbe7828262f1344b","0","5","25","FLOAT","0","False","26","FLOAT2","0,0","False","1","FLOAT2","0,0","False","18","SAMPLER2D","0","False","3","SAMPLER2D","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":130,"pos":[3651.881,-2106.533],"params":["Inherit","False","3","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":487,"pos":[4449.801,-1972.639],"params":["Inherit","False","2","2","0","FLOAT2","0,0","False","1","FLOAT2","1,1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":378,"pos":[5475.994,-2043.135],"params":["Inherit","False","Remap2D","-1","","13164","f79f855c0a5c94649b58f3d8127375ae","0","5","13","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","1,1","False","5","FLOAT2","0,0","False","6","FLOAT2","1,1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":361,"pos":[-136.8644,-329.1863],"params":["Inherit","False","_UberColor","70","","13165","db48f560e502b78409f7fbe481a93597","0","6","39","FLOAT","0","False","40","FLOAT2","0,0","False","1","FLOAT2","0,0","False","24","SAMPLER2D","0","False","3","COLOR","0,0,0,0","False","5","SAMPLER2D","0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":51,"pos":[183.7499,-168.0946],"params":["Inherit","False","_Hologram","219","","13211","76082a965d84d0e4da33b2cff51b3691","0","5","42","FLOAT","0","False","40","FLOAT","0","False","1","COLOR","1,1,1,1","False","43","FLOAT","0","False","44","FLOAT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":163,"pos":[668.7452,-235.3598],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":162,"pos":[704.0067,-153.0455],"params":["Inherit","False","152","glitchFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":161,"pos":[687.0067,-317.0453],"params":["Inherit","False","154","glitchPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":145,"pos":[3940.446,-2146.193],"params":["Inherit","False","Property","_UberFading","Uber Fading","24","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","KeywordEnum","4","NONE","Key1","Key2","Key3","Reference","139","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleRemainderNode, AmplifyShaderEditor","id":488,"pos":[4664.06,-2056.074],"params":["Inherit","False","2","0","FLOAT2","0,0","False","1","FLOAT2","1,1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleMaxOpNode, AmplifyShaderEditor","id":382,"pos":[5739.72,-1830.532],"params":["Inherit","False","2","2","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":56,"pos":[438.7324,-454.4984],"params":["Inherit","False","Property","_EnableHologram","Enable Hologram","217","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","COLOR","0,0,0,0","False","0","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","3","COLOR","0,0,0,0","False","4","COLOR","0,0,0,0","False","5","COLOR","0,0,0,0","False","6","COLOR","0,0,0,0","False","7","COLOR","0,0,0,0","False","8","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":104,"pos":[973.7388,-316.5438],"params":["Inherit","False","_Glitch","239","","13214","97a01281f94bcc04fbb9a7c1cd328f08","0","5","34","FLOAT","0","False","31","FLOAT2","0,0","False","33","SAMPLER2D","","False","29","FLOAT","0","False","1","COLOR","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":164,"pos":[250.219,-2894.672],"params":["Inherit","False","fullDistortionAlpha","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":485,"pos":[4859.071,-2156.215],"params":["Inherit","False","Property","_TilingFix","Tiling Fix","11","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleMinOpNode, AmplifyShaderEditor","id":383,"pos":[5870.72,-1934.532],"params":["Inherit","False","2","2","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":452,"pos":[6307.805,-1976.09],"params":["Inherit","False","450","uvAfterPixelArt","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":442,"pos":[6299.205,-1884.911],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":463,"pos":[6361.842,-2067.504],"params":["Inherit","False","460","originalUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":57,"pos":[1278.486,-397.6114],"params":["Inherit","False","Property","_EnableGlitch","Enable Glitch","232","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","COLOR","0,0,0,0","False","0","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","3","COLOR","0,0,0,0","False","4","COLOR","0,0,0,0","False","5","COLOR","0,0,0,0","False","6","COLOR","0,0,0,0","False","7","COLOR","0,0,0,0","False","8","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":247,"pos":[1456.499,-578.4069],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":171,"pos":[1364.183,-273.4383],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":246,"pos":[1400.383,-493.8317],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":166,"pos":[1853.428,-195.4143],"params":["Inherit","False","164","fullDistortionAlpha","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":167,"pos":[1037.158,-2834.03],"params":["Inherit","False","directionalDistortionAlpha","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":371,"pos":[6107.095,-2156.984],"params":["Inherit","False","Property","_SpriteSheetFix1","Sprite Sheet Fix","9","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Reference","366","False","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":470,"pos":[6618.802,-2035.91],"params":["Inherit","False","_PixelArtUV_2","-1","","13218","4b65626ba2313ca40a96813b19044794","0","4","21","FLOAT2","0,0","False","17","FLOAT2","0,0","False","1","FLOAT2","0,0","False","2","SAMPLER2D","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":473,"pos":[1656.25,-345.9998],"params":["Inherit","False","_UberEffect","250","","13219","93c7a07f758a0814998210619e8ad1cb","0","4","40","FLOAT","0","False","41","FLOAT2","0,0","False","3","COLOR","0,0,0,0","False","37","SAMPLER2D","0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":78,"pos":[2104.106,-267.8359],"params":["Inherit","False","AlphaMultiply","-1","","13275","d24974f7959982d48aab81e9e7692f35","0","2","1","COLOR","0,0,0,0","False","2","FLOAT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":168,"pos":[2616.17,-223.2014],"params":["Inherit","False","167","directionalDistortionAlpha","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":427,"pos":[7006.263,-2158.381],"params":["Inherit","False","Property","_PixelPerfectUV","Pixel Perfect UV","8","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":77,"pos":[2492.977,-348.4961],"params":["Inherit","False","Property","_EnableFullDistortion","Enable Full Distortion","484","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","COLOR","0,0,0,0","False","0","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","3","COLOR","0,0,0,0","False","4","COLOR","0,0,0,0","False","5","COLOR","0,0,0,0","False","6","COLOR","0,0,0,0","False","7","COLOR","0,0,0,0","False","8","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":76,"pos":[3014.405,-219.2272],"params":["Inherit","False","AlphaMultiply","-1","","13276","d24974f7959982d48aab81e9e7692f35","0","2","1","COLOR","0,0,0,0","False","2","FLOAT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":146,"pos":[7280.32,-2157.36],"params":["Inherit","False","finalUV","-1","True","1","0","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":249,"pos":[3627.646,-39.2937],"params":["Inherit","False","235","shaderPosition","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":169,"pos":[3611.012,-138.045],"params":["Inherit","False","159","uberNoiseTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":75,"pos":[3434.708,-336.5002],"params":["Inherit","False","Property","_EnableDirectionalDistortion","Enable Directional Distortion","472","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","True","True","All","9","1","COLOR","0,0,0,0","False","0","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","3","COLOR","0,0,0,0","False","4","COLOR","0,0,0,0","False","5","COLOR","0,0,0,0","False","6","COLOR","0,0,0,0","False","7","COLOR","0,0,0,0","False","8","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":248,"pos":[3912.165,-179.9706],"params":["Inherit","False","_UberFading","413","","13277","f8f5d1f402d6b694f9c47ef65b4ae91d","0","3","18","FLOAT2","0,0","False","1","COLOR","0,0,0,0","False","17","SAMPLER2D","0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":193,"pos":[-400.3044,37.52343],"params":["Inherit","False","customVertexAlpha","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":479,"pos":[3931.587,-267.0083],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":480,"pos":[3955.587,-349.0083],"params":["Inherit","False","146","finalUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":478,"pos":[4200.417,-206.2577],"params":["Inherit","False","_UberColorFinal","43","","13292","6ac57aba23ea6404ba71b6806ea93971","0","3","14","FLOAT2","0,0","False","15","SAMPLER2D","","False","3","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":196,"pos":[4178.044,-19.14569],"params":["Inherit","False","193","customVertexAlpha","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":344,"pos":[4548.086,-90.46628],"params":["Inherit","False","AlphaMultiply","-1","","13303","d24974f7959982d48aab81e9e7692f35","0","2","1","COLOR","0,0,0,0","False","2","FLOAT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":476,"pos":[3958.333,566.3407],"params":["Inherit","False","475","fixedUV","1","0","OBJECT","","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":502,"pos":[4560,-304],"params":["Inherit","False","501","UIVertexColor","1","0","OBJECT","","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":503,"pos":[4704,160],"params":["Inherit","False","501","UIVertexColor","1","0","OBJECT","","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":194,"pos":[4704,32],"params":["Inherit","False","191","originalColor","1","0","OBJECT","","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":200,"pos":[3977.696,393.365],"params":["Inherit","False","Constant","_ZeroVector","Zero Vector","67","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":199,"pos":[4171.966,521.7499],"params":["Inherit","False","_Squish","574","","13304","6d6a73cc3433bad4186f7028cad3d98c","0","2","82","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":353,"pos":[4889.3,-222.093],"params":["Inherit","False","ColorMultiply","-1","","13305","1f51da7edd80c06488c56d28bc096dec","0","2","1","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":124,"pos":[4962.062,258.7927],"params":["Inherit","False","123","fullFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":504,"pos":[4992,80],"params":["Inherit","False","ColorMultiply","-1","","13306","1f51da7edd80c06488c56d28bc096dec","0","2","1","COLOR","0,0,0,0","False","2","COLOR","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":198,"pos":[4453.426,400.9801],"params":["Inherit","False","Property","_EnableSquish","Enable Squish","573","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","False","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":342,"pos":[5134.784,-128.8904],"params":["Inherit","False","Property","_VertexTintFirst","Vertex Tint First","6","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","Toggle","2","Key0","Key1","Create","False","True","All","9","1","FLOAT4","0,0,0,0","False","0","FLOAT4","0,0,0,0","False","2","FLOAT4","0,0,0,0","False","3","FLOAT4","0,0,0,0","False","4","FLOAT4","0,0,0,0","False","5","FLOAT4","0,0,0,0","False","6","FLOAT4","0,0,0,0","False","7","FLOAT4","0,0,0,0","False","8","FLOAT4","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":251,"pos":[4509.569,562.3449],"params":["Inherit","False","237","shaderTime","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":125,"pos":[5403.405,74.92608],"params":["Inherit","False","3","0","FLOAT4","0,0,0,0","False","1","FLOAT4","0,0,0,0","False","2","FLOAT","0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":141,"pos":[4826.724,532.0556],"params":["Inherit","False","123","fullFade","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":424,"pos":[4759.72,401.6135],"params":["Inherit","False","_UberTransformOffset","540","","13307","ee5e9e731457b2342bdb306bdb8d2401","0","2","8","FLOAT","0","False","2","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":121,"pos":[5091.355,506.223],"params":["Inherit","False","3","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":143,"pos":[5663.995,-69.69315],"params":["Inherit","False","Property","_UberFading","Uber Fading","24","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","KeywordEnum","4","NONE","Key1","Key2","Key3","Reference","139","True","True","All","9","1","FLOAT4","0,0,0,0","False","0","FLOAT4","0,0,0,0","False","2","FLOAT4","0,0,0,0","False","3","FLOAT4","0,0,0,0","False","4","FLOAT4","0,0,0,0","False","5","FLOAT4","0,0,0,0","False","6","FLOAT4","0,0,0,0","False","7","FLOAT4","0,0,0,0","False","8","FLOAT4","0,0,0,0","False","1","FLOAT4","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":187,"pos":[489.4036,-2756.916],"params":["Inherit","False","157","spriteTexture","1","0","OBJECT","","False","1","SAMPLER2D","0"]}
{"type":"AmplifyShaderEditor.FunctionNode, AmplifyShaderEditor","id":340,"pos":[6010.595,-19.64009],"params":["Inherit","False","BakingHandler","12","","13311","f63dfe0dc7c747c43b593d357b168fa0","0","1","7","COLOR","0,0,0,0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor","id":142,"pos":[5362.269,308.0164],"params":["Inherit","False","Property","_UberFading","Uber Fading","24","0","Create","True","0","0","0","False","0","False","","0","0","0","True","","KeywordEnum","4","NONE","Key1","Key2","Key3","Reference","139","True","True","All","9","1","FLOAT2","0,0","False","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT2","0,0","False","6","FLOAT2","0,0","False","7","FLOAT2","0,0","False","8","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.TemplateMultiPassMasterNode, AmplifyShaderEditor","id":489,"pos":[6391.947,126.1744],"params":["Float","False","True","-1","2","SpriteShadersUltimate.SSUShaderGUI","0","12","Sprite Shaders Ultimate/Additive GUI SSU","5056123faa0c79b47ab6ad7e8bf059a4","True","Default","0","0","Default","2","True","True","8","5","False","","1","False","","3","1","False","","10","False","","False","False","False","False","False","False","False","False","False","False","False","False","True","2","False","","False","True","True","True","True","True","0","True","_ColorMask","False","False","False","False","False","False","False","True","True","0","True","_Stencil","255","True","_StencilReadMask","255","True","_StencilWriteMask","0","True","_StencilComp","0","True","_StencilOp","1","False","","1","False","","7","False","","1","False","","1","False","","1","False","","False","True","2","False","","True","0","True","unity_GUIZTestMode","False","False","True","5","Queue=Transparent=Queue=0","IgnoreProjector=True","RenderType=Transparent=RenderType","PreviewType=Plane","CanUseSpriteAtlas=True","False","False","0","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","True","3","False","0","","0","0","Standard","0","0","1","True","False","","False","0"]}
{"wire":[483,1,363,0]}
{"wire":[483,12,411,0]}
{"wire":[482,1,483,0]}
{"wire":[482,12,411,0]}
{"wire":[460,0,482,0]}
{"wire":[469,1,460,0]}
{"wire":[469,2,411,0]}
{"wire":[374,0,373,1]}
{"wire":[374,1,373,2]}
{"wire":[375,0,373,3]}
{"wire":[375,1,373,4]}
{"wire":[105,0,30,0]}
{"wire":[449,1,460,0]}
{"wire":[449,0,469,0]}
{"wire":[376,0,374,0]}
{"wire":[377,0,375,0]}
{"wire":[157,0,105,0]}
{"wire":[450,0,449,0]}
{"wire":[370,13,450,0]}
{"wire":[370,5,376,0]}
{"wire":[370,6,377,0]}
{"wire":[438,0,157,0]}
{"wire":[366,1,450,0]}
{"wire":[366,0,370,0]}
{"wire":[99,0,101,0]}
{"wire":[432,0,438,0]}
{"wire":[475,0,366,0]}
{"wire":[159,0,99,0]}
{"wire":[434,0,435,0]}
{"wire":[434,1,432,0]}
{"wire":[365,9,477,0]}
{"wire":[365,3,475,0]}
{"wire":[500,3,499,0]}
{"wire":[433,0,434,0]}
{"wire":[84,0,365,0]}
{"wire":[79,195,253,0]}
{"wire":[79,160,84,0]}
{"wire":[79,194,184,0]}
{"wire":[471,1,147,0]}
{"wire":[471,2,189,0]}
{"wire":[501,0,500,0]}
{"wire":[436,0,433,0]}
{"wire":[436,1,432,0]}
{"wire":[83,1,84,0]}
{"wire":[83,0,79,174]}
{"wire":[81,182,254,0]}
{"wire":[81,160,83,0]}
{"wire":[81,181,188,0]}
{"wire":[102,19,244,0]}
{"wire":[102,18,243,0]}
{"wire":[102,16,160,0]}
{"wire":[494,1,471,0]}
{"wire":[356,1,494,0]}
{"wire":[356,2,501,0]}
{"wire":[437,1,435,0]}
{"wire":[437,0,436,0]}
{"wire":[82,1,83,0]}
{"wire":[82,0,81,174]}
{"wire":[182,0,53,0]}
{"wire":[154,0,102,0]}
{"wire":[152,0,102,15]}
{"wire":[231,27,261,0]}
{"wire":[231,22,122,0]}
{"wire":[231,18,228,0]}
{"wire":[231,25,208,0]}
{"wire":[231,23,229,0]}
{"wire":[231,21,210,0]}
{"wire":[231,26,230,0]}
{"wire":[223,21,261,0]}
{"wire":[223,1,122,0]}
{"wire":[223,16,219,0]}
{"wire":[223,18,208,0]}
{"wire":[223,20,210,0]}
{"wire":[292,1,122,0]}
{"wire":[292,2,204,0]}
{"wire":[354,1,494,0]}
{"wire":[354,0,356,0]}
{"wire":[439,61,437,0]}
{"wire":[439,3,441,0]}
{"wire":[38,0,82,0]}
{"wire":[52,77,255,0]}
{"wire":[52,55,182,0]}
{"wire":[52,76,173,0]}
{"wire":[52,37,38,0]}
{"wire":[52,39,174,0]}
{"wire":[52,81,498,0]}
{"wire":[52,79,497,2]}
{"wire":[139,1,122,0]}
{"wire":[139,0,122,0]}
{"wire":[139,2,292,0]}
{"wire":[139,3,223,0]}
{"wire":[139,4,231,0]}
{"wire":[191,0,354,0]}
{"wire":[237,0,341,0]}
{"wire":[235,0,439,0]}
{"wire":[59,1,38,0]}
{"wire":[59,0,52,0]}
{"wire":[103,23,256,0]}
{"wire":[103,13,155,0]}
{"wire":[103,22,175,0]}
{"wire":[103,3,153,0]}
{"wire":[103,1,59,0]}
{"wire":[123,0,139,0]}
{"wire":[343,1,191,0]}
{"wire":[343,6,179,0]}
{"wire":[343,7,149,0]}
{"wire":[62,1,59,0]}
{"wire":[62,0,103,0]}
{"wire":[486,0,145,0]}
{"wire":[239,10,240,0]}
{"wire":[239,8,180,0]}
{"wire":[239,7,148,0]}
{"wire":[239,1,343,0]}
{"wire":[484,25,259,0]}
{"wire":[484,26,258,0]}
{"wire":[484,1,62,0]}
{"wire":[484,18,176,0]}
{"wire":[484,3,177,0]}
{"wire":[130,0,131,0]}
{"wire":[130,1,484,0]}
{"wire":[130,2,129,0]}
{"wire":[487,0,486,0]}
{"wire":[378,13,485,0]}
{"wire":[378,2,380,0]}
{"wire":[378,3,381,0]}
{"wire":[361,39,240,0]}
{"wire":[361,40,242,0]}
{"wire":[361,1,148,0]}
{"wire":[361,24,178,0]}
{"wire":[361,3,239,0]}
{"wire":[361,5,181,0]}
{"wire":[51,42,240,0]}
{"wire":[51,40,183,0]}
{"wire":[51,1,361,0]}
{"wire":[51,43,495,2]}
{"wire":[51,44,496,0]}
{"wire":[145,1,484,0]}
{"wire":[145,0,130,0]}
{"wire":[145,2,130,0]}
{"wire":[145,3,130,0]}
{"wire":[145,4,130,0]}
{"wire":[488,0,487,0]}
{"wire":[382,0,378,0]}
{"wire":[382,1,380,0]}
{"wire":[56,1,361,0]}
{"wire":[56,0,51,0]}
{"wire":[104,34,244,0]}
{"wire":[104,31,161,0]}
{"wire":[104,33,163,0]}
{"wire":[104,29,162,0]}
{"wire":[104,1,56,0]}
{"wire":[164,0,79,0]}
{"wire":[485,1,145,0]}
{"wire":[485,0,488,0]}
{"wire":[383,0,382,0]}
{"wire":[383,1,381,0]}
{"wire":[57,1,56,0]}
{"wire":[57,0,104,0]}
{"wire":[167,0,81,0]}
{"wire":[371,1,485,0]}
{"wire":[371,0,383,0]}
{"wire":[470,21,463,0]}
{"wire":[470,17,452,0]}
{"wire":[470,1,371,0]}
{"wire":[470,2,442,0]}
{"wire":[473,40,247,0]}
{"wire":[473,41,246,0]}
{"wire":[473,3,57,0]}
{"wire":[473,37,171,0]}
{"wire":[78,1,473,0]}
{"wire":[78,2,166,0]}
{"wire":[427,1,371,0]}
{"wire":[427,0,470,0]}
{"wire":[77,1,473,0]}
{"wire":[77,0,78,0]}
{"wire":[76,1,77,0]}
{"wire":[76,2,168,0]}
{"wire":[146,0,427,0]}
{"wire":[75,1,77,0]}
{"wire":[75,0,76,0]}
{"wire":[248,18,249,0]}
{"wire":[248,1,75,0]}
{"wire":[248,17,169,0]}
{"wire":[193,0,343,12]}
{"wire":[478,14,480,0]}
{"wire":[478,15,479,0]}
{"wire":[478,3,248,0]}
{"wire":[344,1,478,0]}
{"wire":[344,2,196,0]}
{"wire":[199,82,200,0]}
{"wire":[199,1,476,0]}
{"wire":[353,1,344,0]}
{"wire":[353,2,502,0]}
{"wire":[504,1,194,0]}
{"wire":[504,2,503,0]}
{"wire":[198,1,200,0]}
{"wire":[198,0,199,0]}
{"wire":[342,1,353,0]}
{"wire":[342,0,344,0]}
{"wire":[125,0,504,0]}
{"wire":[125,1,342,0]}
{"wire":[125,2,124,0]}
{"wire":[424,8,251,0]}
{"wire":[424,2,198,0]}
{"wire":[121,1,424,0]}
{"wire":[121,2,141,0]}
{"wire":[143,1,342,0]}
{"wire":[143,0,125,0]}
{"wire":[143,2,125,0]}
{"wire":[143,3,125,0]}
{"wire":[143,4,125,0]}
{"wire":[340,7,143,0]}
{"wire":[142,1,424,0]}
{"wire":[142,0,121,0]}
{"wire":[142,2,121,0]}
{"wire":[142,3,121,0]}
{"wire":[142,4,121,0]}
{"wire":[489,0,340,0]}
{"wire":[489,1,142,0]}
ASEEND*/
//CHKSM=B992A9A047C8A3306861B8D8B4D5B44F061BC6A3
