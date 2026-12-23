using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;

namespace SpiritReforged.Content.Underworld.Ammo;

// TODO: Obtainment / World Generation
public class GhostPepper : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(33, 222, 225);

	public float FuelMultiplier => 2.75f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Orange;
	}

	// TODO: Lingering Flames
	void IFlamethrowerAmmo.FlameUpdate(Projectile projectile) 
	{
		
	}

	//public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.BeeWax, 5).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}