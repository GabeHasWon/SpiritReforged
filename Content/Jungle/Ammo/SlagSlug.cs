using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Evil.Items.Ammo;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Jungle.Ammo;

public class SlagSlug : ModItem, IShotgunAmmo
{
	public StatModifiers Modifiers => new(1, 0.05f);

	public Projectile OnShoot(Item item, Player player, IEntitySource source, Vector2 position, Vector2 velocity, int type, int damage, float knockback, int index)
	{
		damage = (int)(damage * (1f + (Modifiers.GetShotCount(player) - 1) * 0.1f)); //Provide a 10% damage increase for every shot after the first
		float spread = Modifiers.GetShotSpread(player);

		for (int i = 0; i < 5; i++)
		{
			for (int x = 0; x < 2; x++)
				Dust.NewDustPerfect(position, DustID.Torch, velocity.RotatedByRandom(spread) * Main.rand.NextFloat(1f, 2f), 0, default, Main.rand.NextFloat(3.5f)).noGravity = true;

			Dust.NewDustPerfect(position + velocity, DustID.Smoke, Vector2.Normalize(velocity).RotatedByRandom(0.4f) * Main.rand.NextFloat(3f), 240, default, Main.rand.NextFloat(3f, 6f));
		}

		return Projectile.NewProjectileDirect(source, position, velocity * Main.rand.NextFloat(1.25f, 1.5f), ModContent.ProjectileType<SlagSlugProjectile>(), damage, knockback, player.whoAmI);
	}

	public override void SetDefaults()
	{
		Item.damage = 133;
		Item.shootSpeed = 7f;
	}

	public override void AddRecipes() => CreateRecipe(50)
		.AddIngredient<Slug>(50)
		.AddIngredient(ItemID.SpiderFang, 3)
		.AddTile(TileID.MythrilAnvil)
		.Register();
}

public class SlagSlugProjectile : SlugProjectile
{
	public override Asset<Texture2D> BaseTexture => DrawHelpers.RequestLocal<SlagSlugProjectile>("SlagSlugProjectile", false);
}