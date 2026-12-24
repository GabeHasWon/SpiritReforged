using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;

namespace SpiritReforged.Content.Forest.Ammo;

public class Napalm : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(255, 207, 0);
	public int DustType => DustID.YellowTorch;

	public float FuelMultiplier => 1.75f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Blue;
	}

	// TODO: Lingering Napalm
	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		target.AddBuff(BuffID.OnFire, 180);
	}

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.PinkGel, 50).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}