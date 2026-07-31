namespace SpiritReforged.Content.Asteroid;

public partial class ModularGun : ModItem
{
	public readonly record struct Connector(Point Point, int Type);
	public readonly record struct TextureSlice(Rectangle Source, Connector Connector, string Identifier = null);

	private static TextureSlice[] CompoundSlice(Rectangle source, string identifier, params Connector[] connectors)
	{
		List<TextureSlice> result = [];
		foreach (var connector in connectors)
			result.Add(new(source, connector, identifier));

		return result.ToArray();
	}

	private static (TextureSlice, TextureSlice)[] FindSlices(TextureSlice[] parents, TextureSlice[] children)
	{
		List<(TextureSlice, TextureSlice)> result = [];
		foreach (var s_a in parents)
		{
			foreach (var s_b in children)
			{
				if (s_a.Connector.Type == s_b.Connector.Type)
					result.Add((s_a, s_b));
			}
		}

		return result.ToArray();
	}

	public static Dictionary<string, Texture2D> InitializeTextures(params (TextureSlice, TextureSlice)[] slices)
	{
		Dictionary<string, Texture2D> result = [];
		var fullColor2D = CreateColorData(FullSheet.Value); //The full color of the entire sheet

		foreach (var pair in slices)
		{
			TextureSlice parent = pair.Item1;
			TextureSlice child = pair.Item2;

			(int width, int height) = (parent.Source.Width + child.Source.Width, parent.Source.Height + child.Source.Height); //parent.Source; //ENSURE TEXTURE DIMENSIONS ARE PROPERLY SET
			var localColorData = new Color[width * height]; //The color of this specific slice to sample

			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					Color sample = SampleColor(new(x, y), parent);

					if (sample != Color.Transparent)
						localColorData[x + y * width] = sample;
				}
			}

			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					Color sample = SampleColor(new(x, y), child);

					if (sample != Color.Transparent)
					{
						Point offset = parent.Connector.Point - child.Connector.Point;
						localColorData[x + offset.X + (y + offset.Y) * width] = sample;
					}
				}
			}

			var textureToCache = new Texture2D(Main.graphics.GraphicsDevice, width, height);
			textureToCache.SetData(localColorData);

			result.Add($"{parent.Identifier}-{child.Identifier}", textureToCache);
		}

		return result;

		Color SampleColor(Point coordinates, TextureSlice slice)
		{
			Rectangle scissor = slice.Source;
			(int x, int y) = (coordinates.X + scissor.X, coordinates.Y + scissor.Y);

			if (!scissor.Contains(x, y))
				return Color.Transparent;

			return fullColor2D[x, y];
		}
	}

	public static Color[,] CreateColorData(Texture2D texture)
	{
		var fullColor = new Color[texture.Width * texture.Height];
		texture.GetData(fullColor);
		var result = new Color[texture.Width, texture.Height];

		for (int y = 0; y < texture.Height; y++)
		{
			for (int x = 0; x < texture.Width; x++)
			{
				result[x, y] = fullColor[x + y * texture.Width];
			}
		}

		return result;
	}
}