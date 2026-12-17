using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ModCompat.Replacement;
using Terraria.DataStructures;
using TileHelper.Common;

namespace SpiritReforged.Content.Forest.Misc;

public class HerosMemorialStatue : ModTile, ILoadItem
{
	public void SetItemDefaults(ModItem modItem)
	{
		modItem.Item.rare = ItemRarityID.Orange;
		modItem.Item.Size = new Vector2(30, 48);
	}

	public void AddItemRecipes(ModItem modItem) => modItem.CreateRecipe()
			.AddIngredient(ItemID.StoneBlock, 50)
			.AddTile(TileID.HeavyWorkBench)
			.Register();

	public override void SetStaticDefaults()
	{
		Main.tileFrameImportant[Type] = true;
		Main.tileNoAttach[Type] = true;
		Main.tileLavaDeath[Type] = true;

		TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
		TileObjectData.newTile.Width = 3;
		TileObjectData.newTile.Height = 5;
		TileObjectData.newTile.Origin = new Point16(2, 3);
		TileObjectData.newTile.CoordinateHeights = [16, 16, 16, 16, 18];
		TileObjectData.newTile.Direction = TileObjectDirection.PlaceLeft;
		TileObjectData.newTile.StyleWrapLimit = 2;
		TileObjectData.newTile.StyleMultiplier = 2;
		TileObjectData.newTile.StyleHorizontal = true;

		TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
		TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceRight;

		TileObjectData.addAlternate(1);
		TileObjectData.addTile(Type);

		AddMapEntry(new Color(216, 216, 216), Language.GetText("Mods.SpiritReforged.Items.HerosMemorialStatueItem.DisplayName"));
		ReplacementSystem.AddItemReplacement("SpiritMod/HerosMemorialStatue", AutoContent.ItemType<HerosMemorialStatue>()); //Register a Classic item replacement

		DustType = DustID.Stone;
	}
}