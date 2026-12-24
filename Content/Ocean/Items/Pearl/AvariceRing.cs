using SpiritReforged.Common.PlayerCommon;

namespace SpiritReforged.Content.Ocean.Items.Pearl;

public class AvariceRing : ModItem
{
	public override void SetDefaults()
	{
		Item.width = 22;
		Item.height = 24;
		Item.accessory = true;
		Item.value = Item.sellPrice(gold: 15);
		Item.rare = ItemRarityID.Lime;
	}

	public override void UpdateAccessory(Player player, bool hideVisual)
	{
		// all the Greedy Ring Effects
		player.goldRing = true;
		player.hasLuckyCoin = true;
		player.hasLuck_LuckyCoin = true;
		player.discountEquipped = true;

		// Pearl String Effects
		player.luck += 0.15f;
		player.GetModPlayer<StatsPlayer>().CoinDrops += 0.1f;
	}

	public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.GreedyRing).AddIngredient<PearlString>().AddTile(TileID.TinkerersWorkbench).Register();
}