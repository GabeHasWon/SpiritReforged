using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.PrimitiveShape;
using SpiritReforged.Common.Visuals;
using System.IO;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;

namespace SpiritReforged.Content.Asteroid;

public partial class ModularGun : ModItem, IDrawScanlines
{
	/// <summary> A list of all possible modifiers. </summary>
	public static readonly List<Modifier> ModifierPool = [];

	/// <summary> A hash of modifiers currently applied to this item. </summary>
	public readonly HashSet<Modifier> Modifiers = [];

	public override void Load()
	{
		if (!Main.dedServ)
			LoadTextures(Mod.Assets);

		/*if (!Main.dedServ) //Create textures
		{
			const string assetsDirectory = "Content/Asteroids/Textures/";

			var tmodfile = (TmodFile)typeof(SpiritReforgedMod).GetProperty("File", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(SpiritReforgedMod.Instance);
			var files = (IDictionary<string, TmodFile.FileEntry>)typeof(TmodFile).GetField("files", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tmodfile);
			JsonObject[] objects = DeconstuctHjson("Content/Asteroids/TextureProperties.hjson");
			
			List<TextureSlice> parentSlices = [];
			List<TextureSlice> childSlices = [];

			foreach (KeyValuePair<string, TmodFile.FileEntry> kvp in files.Where(x => x.Key.Contains(assetsDirectory)))
			{
				if (kvp.Key.Contains(assetsDirectory) && kvp.Key.Contains(".rawimg"))
				{
					string texturePath = AssetLoader.RemoveExtension(kvp.Key, ".rawimg");
					string textureKey = AssetLoader.RemoveDirectory(texturePath, assetsDirectory);
					Texture2D texture = Mod.Assets.Request<Texture2D>(texturePath, AssetRequestMode.ImmediateLoad).Value;

					if (objects.FirstOrDefault(x => x.TryGetValue("name", out JsonValue jsonName) && jsonName.ToString() == textureKey) is not JsonObject myJsonObject)
						continue; //Find the json object in 'objects' matching this texture name

					foreach (string key in myJsonObject.Keys)
					{
						if (key.Contains("connector_"))
						{
							string array = myJsonObject[key].ToString();
							
							if (array.Split(',') is string[] split && split.Length == 2)
								childSlices.Add(new(texture, textureKey, int.par, key.Split('_')[1]));
						}
					}

					if (!myJsonObject.TryGetValue("connectors", out JsonValue cValue))
						continue;

					Connector connector = new(); //Initialize from raw data file
					parentSlices.Add(new(texture, connector, textureKey));
					//childSlices.Add(new(texture, connector, textureKey)); //Or this list based on raw data file
				}
			}

			Main.QueueMainThreadAction(() =>
			{
				var slices = FindSlices(
				[
					new(new(0, 0, 26, 26), new(new(26, 10), 0), "pistolbody"),
					new(new(28, 0, 42, 26), new(new(42, 10), 0), "riflebody"),
					new(new(72, 0, 42, 24), new(new(42, 10), 0), "riflebody2")
				],
				[
					new(new(0, 28, 22, 14), new(new(2, 8), 0), "squarebarrel"),
					new(new(24, 28, 22, 14), new(new(0, 8), 0), "triplebarrel"),
					new(new(48, 28, 22, 12), new(new(0, 8), 0), "thinbarrel")
				]);
				TextureByName = InitializeTextures(FindSlices(parentSlices.ToArray(), childSlices.ToArray()));
			});
		}*/
	}

	/*private static JsonObject[] DeconstuctHjson(string filePath)
	{
		string[] array = File.ReadAllLines(filePath, Encoding.UTF8);
		bool closedMainBody = true;
		bool closedConnectorBody = true;
		List<JsonObject> objects = [];

		foreach (string line in array)
		{
			string trimmedLine = line.Trim();
			if (trimmedLine.StartsWith('#'))
				continue; //Is a comment

			if (trimmedLine.Contains(':')) //Preceding element then definition
			{
				string[] elements = trimmedLine.Split(':');

				if (!closedConnectorBody) //In a connector body and is an element of such
				{
					objects[objects.Count - 1].Add("connector_" + elements[0], elements[1]);
					continue;
				}

				if (trimmedLine.Contains('{')) //Body start
				{
					if (!closedMainBody)
					{
						throw new Exception("The file in path \"" + filePath + "\" is malformed and failed to load.");
					}
					else
					{
						objects.Add(new JsonObject() { { "name", elements[0] } }); //Create a new JsonObject from the body
						closedMainBody = false;
					}
				}
				else if (trimmedLine.Contains("connectors:{"))
				{
					closedConnectorBody = false;
				}
				else if (trimmedLine.Contains("group"))
				{
					objects[objects.Count - 1].Add("group", elements[1]);
				}
			}
			else if (trimmedLine.Contains('}')) //Connector or main body end
			{
				if (!closedConnectorBody)
					closedConnectorBody = true;
				else
					closedMainBody = true;
			}
		}

		return objects.ToArray();
	}*/

	public override void SetStaticDefaults()
	{
		if (!Main.dedServ) //Causes freezing
		{
			Main.QueueMainThreadAction(() =>
			{
				(TextureSlice, TextureSlice)[] slices = GroupSlices(
					new(_temporaryAssets["PistolBody"].Value, "PistolBody", new Point(26, 10), "A", GroupFlags.Exclusive),
					new(_temporaryAssets["RifleBody"].Value, "RifleBody", new Point(42, 10), "A", GroupFlags.Exclusive),
					new(_temporaryAssets["WireBody"].Value, "WireBody", new Point(42, 10), "A", GroupFlags.Exclusive),
					new(_temporaryAssets["SquareBarrel"].Value, "SquareBarrel", new Point(2, 8), "A", GroupFlags.Inclusive),
					new(_temporaryAssets["TripleBarrel"].Value, "TripleBarrel", new Point(0, 8), "A", GroupFlags.Inclusive),
					new(_temporaryAssets["LongBarrel"].Value, "LongBarrel", new Point(0, 8), "A", GroupFlags.Inclusive));

				_temporaryAssets = null;
				TextureByName = InitializeTextures(slices);
			});
		}

		//Populate modifier pool
	}

	public override void SetDefaults() => Item.DefaultToBow(20, 10, true);

	public override void OnCreated(ItemCreationContext context)
	{
		if (context is not InitializationItemCreationContext)
		{
			//Apply modifiers and sync
		}
	}

	/// <summary> Adds and applies <paramref name="modifier"/> to <see cref="Modifiers"/>. </summary>
	public bool AddModifier(Modifier modifier)
	{
		if (Modifiers.Add(modifier))
		{
			modifier.OnApply(Item);
			return true;
		}

		return false;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		foreach (var modifier in Modifiers)
			modifier.OnShoot(Item, player, source, position, velocity, type, damage, knockback);

		return false;
	}

	public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
	{
		Texture2D texture = TextureByName["PistolBody/SquareBarrel"];
		spriteBatch.Draw(texture, position, texture.Frame(), drawColor, 0, origin, scale, 0, 0);

		return false;
	}

	public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
	{
		return true;
	}

	public void DrawScanlines(SpriteBatch spriteBatch)
	{
		Texture2D texture = Main.Assets.Request<Texture2D>("Images/Misc/Ripples").Value;
		Rectangle source = texture.Frame(1, 2);

		Vector2 screenPos = Main.screenPosition;
		screenPos = (screenPos / 2).ToPoint().ToVector2() * 2;

		Vector2 position = Item.Center - screenPos;
		//spriteBatch.Draw(texture, position, source, Color.White, (float)Main.timeForVisualEffects / 30f, source.Size() / 2, 0.5f, 0, 0);

		Effect effect = AssetLoader.LoadedShaders["PulseCircle"].Value;
		Color color = Color.Cyan;
		float rotation = (float)Main.timeForVisualEffects / 30f;

		effect.Parameters["RingColor"].SetValue(Color.White.ToVector4());
		//effect.Parameters["BloomColor"].SetValue(color.ToVector4());
		effect.Parameters["RingWidth"].SetValue(0.3f);

		SquarePrimitive square = new()
		{
			Color = Color.Cyan.Additive(150) * 0.4f,
			Height = 60,
			Length = 60,
			Position = position,
			Rotation = rotation
		};

		PrimitiveRenderer.DrawPrimitiveShape(square, effect, "GeometricStyle");

		/*SquarePrimitive square2 = new()
		{
			Color = color * 0.5f,
			Height = 60,
			Length = 60,
			Position = position,
			Rotation = rotation
		};

		effect.Parameters["RingWidth"].SetValue(0.3f);
		PrimitiveRenderer.DrawPrimitiveShape(square2, effect, "GeometricStyle");*/
	}

	public override void NetSend(BinaryWriter writer)
	{
		writer.Write((byte)Modifiers.Count);

		foreach (Modifier modifier in Modifiers)
			writer.Write((ushort)modifier.Type);
	}

	public override void NetReceive(BinaryReader reader)
	{
		Modifiers.Clear();
		byte count = reader.ReadByte();

		for (int c = 0; c < count; c++)
			AddModifier(ModifierPool[reader.ReadUInt16()]);
	}

	public override void SaveData(TagCompound tag) => base.SaveData(tag);
	public override void LoadData(TagCompound tag) => base.LoadData(tag);
}