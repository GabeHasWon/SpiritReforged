using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Content.Forest.Ammo;

namespace SpiritReforged.Content.Jungle.Ammo;

public class Paraffin : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(252, 255, 219);
	public int DustType => DustID.BubbleBurst_White;

	public float FuelMultiplier => 2.5f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Orange;
	}

	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		target.AddBuff(BuffID.OnFire, 240);
		// TODO: Debuff
	}

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.BeeWax, 5).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}