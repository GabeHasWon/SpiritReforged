using SpiritReforged.Common.Easing;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.PrimitiveShape;
using SpiritReforged.Common.Visuals;
using System.IO;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;

namespace SpiritReforged.Content.Asteroid;

public partial class ModularGun : ModItem, IDrawPixelated
{
	#region global
	public static Dictionary<string, Texture2D> TextureByName { get; private set; }
	public static readonly Asset<Texture2D> FullSheet = DrawHelpers.RequestLocal<ModularGun>("FullSheet", true);

	/// <summary> A list of all possible modifiers. </summary>
	public static readonly List<Modifier> ModifierPool = [];
	#endregion

	/// <summary> A hash of modifiers currently applied to this item. </summary>
	public readonly HashSet<Modifier> modifiers = [];

	public override void SetStaticDefaults()
	{
		//Populate modifier pool

		if (!Main.dedServ) //Create textures
		{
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
				TextureByName = InitializeTextures(slices);
			});
		}
	}

	public override void SetDefaults() => Item.DefaultToBow(20, 10, true);

	public override void OnCreated(ItemCreationContext context)
	{
		if (context is not InitializationItemCreationContext)
		{
			//Apply modifiers and sync
		}
	}

	/// <summary> Adds and applies <paramref name="modifier"/> to <see cref="modifiers"/>. </summary>
	public bool AddModifier(Modifier modifier)
	{
		if (modifiers.Add(modifier))
		{
			modifier.OnApply(Item);
			return true;
		}

		return false;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		foreach (var modifier in modifiers)
			modifier.OnShoot(Item, player, source, position, velocity, type, damage, knockback);

		return false;
	}

	public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
	{
		Texture2D texture = TextureByName["pistolbody-squarebarrel"];
		spriteBatch.Draw(texture, position, texture.Frame(), drawColor, 0, origin, scale, 0, 0);

		return false;
	}

	public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
	{
		return true;
	}

	public void DrawPixelated(SpriteBatch spriteBatch)
	{
		Texture2D texture = Main.Assets.Request<Texture2D>("Images/Misc/Ripples").Value;
		Rectangle source = texture.Frame(1, 2);

		Vector2 screenPos = Main.screenPosition;
		screenPos = (screenPos / 2).ToPoint().ToVector2() * 2;

		Vector2 position = Item.Center - screenPos;

		//IDrawPixelated.PixelateDrawPosition(ref position); //Breaks prim drawing

		//spriteBatch.Draw(texture, position, source, Color.White, (float)Main.timeForVisualEffects / 30f, source.Size() / 2, 0.5f, 0, 0);

		Effect effect = AssetLoader.LoadedShaders["PulseCircle"].Value;
		Color color = Color.White;
		float rotation = (float)Main.timeForVisualEffects / 30f;

		effect.Parameters["RingColor"].SetValue(color.ToVector4());
		effect.Parameters["BloomColor"].SetValue(color.ToVector4());
		effect.Parameters["RingWidth"].SetValue(0.2f);

		SquarePrimitive square = new()
		{
			Color = color,
			Height = 80,
			Length = 80,
			Position = position,
			Rotation = rotation,
			ColorXCoordMod = 0f
		};

		PrimitiveRenderer.DrawPrimitiveShape(square, effect, "GeometricStyle");
	}

	public override void NetSend(BinaryWriter writer)
	{
		writer.Write((byte)modifiers.Count);

		foreach (Modifier modifier in modifiers)
			writer.Write((ushort)modifier.Type);
	}

	public override void NetReceive(BinaryReader reader)
	{
		modifiers.Clear();
		byte count = reader.ReadByte();

		for (int c = 0; c < count; c++)
			AddModifier(ModifierPool[reader.ReadUInt16()]);
	}

	public override void SaveData(TagCompound tag) => base.SaveData(tag);
	public override void LoadData(TagCompound tag) => base.LoadData(tag);
}