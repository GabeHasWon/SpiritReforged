using SpiritReforged.Common.NPCCommon;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Evil.Items.Ammo;
using SpiritReforged.Content.Forest.Ammo;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Jungle.Ammo;
public class SlagSlug : ShotgunAmmoItem
{
	static List<Projectile> Behavior(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 direction, int shotCount, float spreadAmount, float speed, int damage, float knockback)
	{
		float damageIncrease = 1f;

		// 10% damage increase per shot count after 1
		// Only happens with accessories and such
		for (int i = 1; i < shotCount; i++)
			damageIncrease += 0.1f;

		for (int i = 0; i < 5; i++)
		{
			for (int x = 0; x < 2; x++)
				Dust.NewDustPerfect(position, DustID.Torch, direction.RotatedByRandom(spreadAmount) * Main.rand.NextFloat(speed, speed * 2f), 0, default, Main.rand.NextFloat(3.5f)).noGravity = true;

			Dust.NewDustPerfect(position + direction * speed, DustID.Smoke, direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(3f), 240, default, Main.rand.NextFloat(3f, 6f));
		}

		return [Projectile.NewProjectileDirect(source, position, direction.RotatedByRandom(spreadAmount) * speed * Main.rand.NextFloat(1.25f, 1.5f), ModContent.ProjectileType<SlagSlugProjectile>(), damage, knockback, player.whoAmI)];
	}

	public SlagSlug() : base(Behavior, 1, .05f, 17f) { }

	public override void SafeSetDefaults()
	{
		Item.damage = 133;
		//Item.value = Item.buyPrice(copper: 50);
	}

	public override void AddRecipes()
	{
		CreateRecipe(50).
			AddIngredient<Slug>(50).
			AddIngredient(ItemID.SpiderFang, 3).
			AddTile(TileID.MythrilAnvil).
			Register();
	}
}

public class SlagSlugProjectile : SlugProjectile
{
	public override Asset<Texture2D> BaseTexture => DrawHelpers.RequestLocal<SlagSlugProjectile>("SlagSlugProjectile", false);
}