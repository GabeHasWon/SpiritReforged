sampler uImage0 : register(s0);

texture overlayTexture;
sampler overlaySampler = sampler_state
{
    Texture = (overlayTexture);
    AddressU = wrap;
    AddressV = wrap;
};

float2 dimensions;
float2 noiseDimensions;
float opacity;
float4 outlineColor;
float2 displacement;

struct VertexShaderInput
{
    float2 TextureCoordinates : TEXCOORD0;
    float4 Position : POSITION0;
    float4 Color : COLOR0;
};

struct VertexShaderOutput
{
    float2 TextureCoordinates : TEXCOORD0;
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
};

float4 HologramShader(VertexShaderOutput input) : COLOR0
{
    float2 coords = input.TextureCoordinates;
    float4 color = tex2D(uImage0, coords);
    float4 noiseColor = tex2D(overlaySampler, (coords + displacement) / noiseDimensions.xy * dimensions.xy);

    float2 pixelCoords = float2(2.0 / dimensions.x, 2.0 / dimensions.y);
    float4 outline = outlineColor * color.a * input.Color;

    if (tex2D(uImage0, coords + float2(pixelCoords.x, 0)).a == 0.0)
        return outline;
    if (tex2D(uImage0, coords - float2(pixelCoords.x, 0)).a == 0.0)
        return outline;
    if (tex2D(uImage0, coords + float2(0, pixelCoords.y)).a == 0.0)
        return outline;
    if (tex2D(uImage0, coords - float2(0, pixelCoords.y)).a == 0.0)
        return outline;

    return lerp(noiseColor, color, opacity) * color.a * input.Color;
}

technique BasicColorDrawing
{
    pass HologramShaderPass
    {
        PixelShader = compile ps_2_0 HologramShader();
    }
};