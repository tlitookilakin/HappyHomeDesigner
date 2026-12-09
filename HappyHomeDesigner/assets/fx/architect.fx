#if OPENGL
	#define VS_SHADERMODEL vs_3_0
	#define PS_SHADERMODEL ps_3_0
#else
	#define VS_SHADERMODEL vs_4_0_level_9_1
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

float Time;

sampler2D SpriteTextureSampler = sampler_state
{
	Texture = <SpriteTexture>;
};

struct VertexShaderOutput
{
	float4 Position : SV_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};

float3 h2rgb(float v)
{
	float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	float3 p = abs((frac(K.xyz + v)) * 6.0 - K.www);
	return clamp(p - K.xxx, 0.0, 1.0);
}

float2 random2(float2 p)
{
	return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453);
}

float voroni(float2 uv, float2 grid, float2 offset, float2 period, float speed)
{
	uv = uv + offset;
	float2 cell = floor(uv / grid);
	float2 fr = fmod(uv, grid) / grid;

	float m_dist = 1.0; // minimum distance

	for (int y = -1; y <= 1; y++)
	{
		for (int x = -1; x <= 1; x++)
		{
			// Neighbor place in the grid
			float2 neighbor = float2(float(x), float(y));

			// Random position from current + neighbor place in the grid
			float2 pnt = random2(abs(fmod(cell + neighbor, period)));

			// Animate the point
			pnt = 0.5 + 0.5 * sin(Time * speed + 6.2831 * pnt);

			// Vector between the pixel and the point
			float2 diff = neighbor + pnt - fr;

			// Distance to the point
			float dist = length(diff);

			// Keep the closer distance
			m_dist = min(m_dist, dist);
		}
	}
	
	return m_dist * m_dist * .75;
}

float4 MainPS(VertexShaderOutput input) : COLOR
{
	float4 c = tex2D(SpriteTextureSampler, input.TextureCoordinates);
	float4 t = input.Color;
	
	float v = frac((input.Position.x + input.Position.y) / 64. + Time * .015);
	v += voroni(input.Position.xy, float2(6., 6.), float2(0., 0.), float2(9., 9.), .05) * .3;
	
	float3 o = (h2rgb(v) * .5 + .5) * c.r;
	return float4(o * c.a, c.a);
}

technique SpriteDrawing
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL MainPS();
	}
};