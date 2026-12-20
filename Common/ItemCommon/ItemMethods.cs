using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.TileCommon.PresetTiles;
using SpiritReforged.Content.Forest.Ammo;
using SpiritReforged.Content.Forest.Relics;
using SpiritReforged.Content.Forest.Trophies;
using SpiritReforged.Content.Glyphs;
using Terraria.DataStructures;

namespace SpiritReforged.Common.ItemCommon;

public static class ItemMethods
{
	/// <summary> Succinctly stores variables related to item drawing in-world. </summary>
	public readonly record struct ItemDrawParams(Texture2D Texture, Rectangle Source, Vector2 Position, Vector2 Origin, Color DrawColor, float Scale, float Rotation)
	{
		public readonly void Draw() => Main.EntitySpriteDraw(Texture, Position, Source, DrawColor, Rotation, Origin, Scale, default, 0);
	}

	public delegate void CoinAction(int type, int stack);

	/// <summary> Spawns an item and automatically syncs it for the multiplayer client. </summary>
	public static void NewItemSynced(IEntitySource source, Item item, Vector2 position, bool noGrabDelay = false)
	{
		int id = Item.NewItem(source, position, item, noGrabDelay: noGrabDelay);

		if (!noGrabDelay)
			Main.item[id].noGrabDelay = 100;

		if (Main.netMode == NetmodeID.MultiplayerClient)
			NetMessage.SendData(MessageID.SyncItem, number: id, number2: noGrabDelay ? 1 : 0);
	}

	/// <inheritdoc cref="NewItemSynced(IEntitySource, Item, Vector2, bool)"/>
	public static void NewItemSynced(IEntitySource source, int itemType, Vector2 position, bool noGrabDelay = false) => NewItemSynced(source, new Item(itemType), position, noGrabDelay);

	/// <summary> Splits the given coin value randomly into item stacks. </summary>
	public static void SplitCoins(int fullValue, CoinAction action, int stacks = 0)
	{
		int[] split = Utils.CoinsSplit(fullValue);

		for (int c = 0; c < split.Length; c++)
		{
			if (split[c] == 0)
				continue;

			int type = c switch
			{
				3 => ItemID.PlatinumCoin,
				2 => ItemID.GoldCoin,
				1 => ItemID.SilverCoin,
				_ => ItemID.CopperCoin,
			};

			int numStacks = (stacks < 1) ? Math.Min(Main.rand.Next(3) + 1, split[c]) : stacks;
			for (int r = 0; r < numStacks; r++)
				action?.Invoke(type, split[c] / numStacks);
		}
	}

	public static void DrawInWorld(this Item item, Color light, float rotation = 0, float scale = 1, Texture2D texture = null)
	{
		texture ??= TextureAssets.Item[item.type].Value;

		Rectangle source = (Main.itemAnimations[item.type] != null) ? Main.itemAnimations[item.type].GetFrame(texture) : texture.Frame();
		Vector2 position = item.Bottom - new Vector2(0, source.Height / 2) - Main.screenPosition; //Do some odd math because of how visual and item rectangles relate

		Main.EntitySpriteDraw(texture, position, source, item.GetAlpha(light), rotation, source.Size() / 2f, scale, default, 0);
	}

	//public static void DrawInWorld(this ItemDrawParams parameters) => Main.EntitySpriteDraw(parameters.Texture, parameters.Position, parameters.Source, parameters.DrawColor, parameters.Rotation, parameters.Origin, parameters.Scale, default, 0);

	/// <summary> Gets the draw parameters of an item in the world. </summary>
	public static ItemDrawParams GetDrawParams(this Item item, Color lightColor = default, float rotation = 0)
	{
		Main.GetItemDrawFrame(item.type, out Texture2D texture, out Rectangle frame);
		Vector2 position = item.Bottom - new Vector2(0, frame.Height / 2) - Main.screenPosition;
		Vector2 origin = frame.Size() / 2;

		if (lightColor == default)
			lightColor = Lighting.GetColor(item.Center.ToTileCoordinates()); //Sample lighting automatically

		return new(texture, frame, position, origin, item.GetAlpha(lightColor), item.scale, rotation);
	}

	/// <summary> Removes the equip texture associated with the provided item. </summary>
	public static void HideEquipSlot(int slot, Asset<Texture2D>[] array) => array[slot] = AssetLoader.GetTexture("Empty", AssetLoader.EmptyTexture);

	/// <inheritdoc cref="HideEquipSlot(int, Asset{Texture2D}[])"/>
	public static void HideEquipSlot(int type, EquipType equipType, Asset<Texture2D>[] array)
	{
		ModItem modItem = ItemLoader.GetItem(type);
		HideEquipSlot(EquipLoader.GetEquipSlot(modItem.Mod, modItem.Name, equipType), array);
	}

	#region extension methods
	public static bool SetGlyph(this Item item, GlyphItem.GlyphType type, GlyphItem.IApplicationContext context = default) => item.TryGetGlobalItem(out GlyphItem.GlyphGlobalItem glyphItem) && glyphItem.SetGlyph(item, type, context);

	public static GlyphItem.GlyphType GetGlyph(this Item item) => item.TryGetGlobalItem(out GlyphItem.GlyphGlobalItem glyphItem) ? glyphItem.Glyph : default;

	public static bool HasGlyph(this Item item) => item.GetGlyph().ItemType > 0;

	public static void DefaultToTrophy(this Item Item, int style)
	{
		Item.DefaultToPlaceableTile(ModContent.TileType<Trophies>(), style);
		Item.width = Item.height = 32;
		Item.rare = ItemRarityID.Blue;
		Item.value = Item.buyPrice(gold: 1);
	}

	public static void DefaultToRelic(this Item Item, int style)
	{
		Item.DefaultToPlaceableTile(ModContent.TileType<Relics>(), style);
		Item.width = 30;
		Item.height = 40;
		Item.maxStack = Item.CommonMaxStack;
		Item.rare = ItemRarityID.Master;
		Item.master = true;
		Item.value = Item.buyPrice(0, 5);
	}

	public static void DefaultToBossBag(this Item Item)
	{
		Item.Size = new(20);
		Item.maxStack = Item.CommonMaxStack;
		Item.consumable = true;
		Item.expert = true;
		Item.rare = -2;
	}

	public static void DefaultToShotgun(this Item Item, int singleShotTime, float shotVelocity)
	{
		Item.DefaultToBow(singleShotTime, shotVelocity, true);
		Item.DamageType = ModContent.GetInstance<ShotgunClass>();
		Item.useAmmo = ModContent.ItemType<Shot>();
		Item.shoot = ModContent.ProjectileType<ShotProjectile>();
	}

	public static void DefaultToFlamethrower(this Item Item, int useTime, float shotVelocity)
	{
		Item.DefaultToBow(useTime, shotVelocity, true);
		Item.DamageType = ModContent.GetInstance<FlamethrowerClass>();
		Item.useAmmo = AmmoID.Gel;
		Item.shoot = ProjectileID.Flames;
		Item.UseSound = SoundID.Item34;
	}

	public static void DefaultToFlamethrowerAmmo(this Item Item)
	{
		Item.DamageType = ModContent.GetInstance<FlamethrowerClass>();
		Item.ammo = AmmoID.Gel;
		Item.maxStack = Item.CommonMaxStack;
		Item.consumable = true;
	}
	#endregion
}