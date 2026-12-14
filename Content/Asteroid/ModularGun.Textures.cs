using System.Linq;
using System.Reflection;
using Terraria.ModLoader.Core;

namespace SpiritReforged.Content.Asteroid;

public partial class ModularGun : ModItem
{
	public enum GroupFlags
	{
		Exclusive,
		Inclusive
	}

	public readonly record struct TextureSlice(Texture2D Texture, string Name, Point Connection, string Group, GroupFlags Flags = GroupFlags.Exclusive);

	/// <summary> A dictionary of all assembled textures by name. </summary>
	public static Dictionary<string, Texture2D> TextureByName { get; private set; }

	private static Dictionary<string, Asset<Texture2D>> _temporaryAssets = [];

	private static void LoadTextures(AssetRepository assets)
	{
		const string assetsDirectory = "Content/Asteroid/Textures/";

		var tmodfile = (TmodFile)typeof(SpiritReforgedMod).GetProperty("File", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(SpiritReforgedMod.Instance);
		var files = (IDictionary<string, TmodFile.FileEntry>)typeof(TmodFile).GetField("files", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tmodfile);

		foreach (KeyValuePair<string, TmodFile.FileEntry> kvp in files.Where(x => x.Key.Contains(assetsDirectory)))
		{
			if (kvp.Key.Contains(assetsDirectory) && kvp.Key.Contains(".rawimg"))
			{
				string texturePath = AssetLoader.RemoveExtension(kvp.Key, ".rawimg");
				string textureKey = AssetLoader.RemoveDirectory(texturePath, assetsDirectory);

				_temporaryAssets.Add(textureKey, assets.Request<Texture2D>(texturePath));
			}
		}
	}

	private static (TextureSlice, TextureSlice)[] GroupSlices(params TextureSlice[] elements)
	{
		List<(TextureSlice, TextureSlice)> result = [];
		foreach (TextureSlice s_a in elements)
		{
			foreach (TextureSlice s_b in elements)
			{
				if (s_a == s_b || s_a.Group != s_b.Group)
					continue;

				if (s_a.Flags == GroupFlags.Exclusive && s_b.Flags == GroupFlags.Inclusive)
					result.Add((s_a, s_b));
			}
		}

		return result.ToArray();
	}

	public static Dictionary<string, Texture2D> InitializeTextures(params (TextureSlice, TextureSlice)[] slices)
	{
		Dictionary<string, Texture2D> result = [];
		foreach ((TextureSlice, TextureSlice) pair in slices)
		{
			TextureSlice parent = pair.Item1;
			TextureSlice child = pair.Item2;

			(int width, int height) = (parent.Texture.Width + child.Texture.Width, parent.Texture.Height + child.Texture.Height); //parent.Source; //ENSURE TEXTURE DIMENSIONS ARE PROPERLY SET
			Color[] localColorData = new Color[width * height]; //The color of this specific slice to sample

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
						Point offset = parent.Connection - child.Connection;

						if (x + offset.X + (y + offset.Y) * width is int coordinate && coordinate > 0 && coordinate < localColorData.Length)
							localColorData[coordinate] = sample;
					}
				}
			}

			Texture2D textureToCache = new(Main.graphics.GraphicsDevice, width, height);
			textureToCache.SetData(localColorData);

			result.Add($"{parent.Name}/{child.Name}", textureToCache);
		}

		return result;

		static Color SampleColor(Point coordinates, TextureSlice slice)
		{
			Color[,] fullColor2D = CreateColorData(slice.Texture); //The full color of the entire texture
			Rectangle scissor = slice.Texture.Frame();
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