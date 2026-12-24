sampler uImage0 : register(s0); // The contents of the screen.
sampler uImage1 : register(s1); // Up to three extra textures you can use for various purposes (for instance as an overlay).
sampler uImage2 : register(s2);
sampler uImage3 : register(s3);

float3 uColor;
float3 uSecondaryColor;
float2 uScreenResolution;
float2 uScreenPosition; // The position of the camera.
float2 uTargetPosition; // The "target" of the shader, what this actually means tends to vary per shader.
float2 uDirection;
float uOpacity;
float uTime;
float uIntensity;
float uProgress;
float2 uImageSize1;
float2 uImageSize2;
float2 uImageSize3;
float2 uImageOffset;
float uSaturation;
float4 uSourceRect; // Doesn't seem to be used, but included for parity.
float2 uZoom;

float4 main(float2 coords : TEXCOORD0) : COLOR0
{
    float2 uv = coords;
    
    float2 size = uImageSize1 / (uZoom.x * 2);
    uv = floor(coords * size) / size;   

    float4 screenTarget = tex2D(uImage1, uv);
    float4 originalScreen = tex2D(uImage0, coords);
    
    // find the max of the RGB value
    float mask = screenTarget.b;
    
    if (mask < 0.001) // no distortion
        return originalScreen;
    
    float strength = screenTarget.r / max(mask, 0.001);

    float2 noiseCoords = frac(coords * 1.5 + float2(uTime * 0.15, uTime * 0.2));   
    float3 noise = tex2D(uImage2, noiseCoords).rgb;
    
    float2 ripple = (noise.rg - 0.5) * 0.05 * strength;
    
    float4 distortedScreen = tex2D(uImage0, uv + ripple);

    return lerp(originalScreen, distortedScreen, pow(mask, 2));

}

technique Technique1
{
    pass ScreenPass
    {
        PixelShader = compile ps_3_0 main();
    }
}