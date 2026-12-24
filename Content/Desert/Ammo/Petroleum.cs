using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Content.Forest.Ammo;

namespace SpiritReforged.Content.Desert.Ammo;

public class Petroleum : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(255, 175, 62);
	public int DustType => DustID.Torch;

	public float FuelMultiplier => 2.25f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Blue;
	}

	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		target.AddBuff(BuffID.OnFire, 240);
		// TODO: Crackle Pops
	}

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.FossilOre, 5).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}