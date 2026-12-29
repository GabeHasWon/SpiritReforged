using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;

namespace SpiritReforged.Content.Forest.Ammo;

public class Gasoline : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => Color.OrangeRed;
	public int DustType => DustID.Torch;

	public float FuelMultiplier => 2f; 

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.White;
		Item.damage = 3;
	}

	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone) => target.AddBuff(BuffID.OnFire, 120);

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.Gel, 50).AddRecipeGroup(RecipeGroupID.IronBar, 5).AddTile(TileID.Bottles).Register();
}
