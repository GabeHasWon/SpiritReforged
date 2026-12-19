using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Savanna.Items.HuntingRifle;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Desert;

public class Stryker : ReloadableItem
{
	public float SHOOT_SPREAD = 0f;
	public float MAX_SPREAD = 0.1f;

	public override IReloadable.MagazineInfo Magazine => new(12, Item.useTime * 13);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Dart);

	public override void SetDefaults()
	{
		Item.DefaultToBow(6, 15, true);
		Item.useAnimation = 6 * 4; // four-round burst
		Item.UseSound = SoundID.Item99;
		Item.useAmmo = AmmoID.Dart;
		Item.autoReuse = false;
		Item.damage = 12;
	}

	//Randomize spread and speed of bullets
	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
	{
		velocity *= Main.rand.NextFloat(0.9f, 1.1f);
		velocity = velocity.RotatedBy(SHOOT_SPREAD * 5 * -player.direction);
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		float rotation = velocity.ToRotation();
		var unit = Vector2.Normalize(velocity);
		float distance = 30;
		Vector2 projPosition = position + new Vector2(18, 3 * player.direction).RotatedBy(rotation).RotatedBy(player.direction * -MathHelper.PiOver2);

		ParticleRenderers.UnderProjectiles.Add(new SmokeCircleParticle(projPosition + unit * distance, unit, Color.DimGray, .25f, rotation, 20));

		Dust.NewDustPerfect(projPosition + unit * distance + Main.rand.NextVector2Unit() * Main.rand.NextFloat(20f),
			DustID.Sand, unit * Main.rand.NextFloat(), 140, default, Main.rand.NextFloat(0.25f, 0.65f));

		for (int i = 0; i < 5; i++)
			Dust.NewDustPerfect(projPosition + unit * distance + Main.rand.NextVector2Unit() * Main.rand.NextFloat(3f),
				DustID.Smoke, unit * Main.rand.NextFloat(), 220, default, Main.rand.NextFloat(0.65f, 0.95f));

		PreNewProjectile.New(source, projPosition, velocity, type, damage, knockback, player.whoAmI, preSpawnAction: (Projectile projectile) =>
		{
			if (projectile.TryGetGlobalProjectile(out StrykerTrailProjectile trail))
			{
				trail.firedbyStriker = true;
			}
		});
		return false;
	}

	public override bool? UseItem(Player player)
	{
		SHOOT_SPREAD = MathHelper.Lerp(SHOOT_SPREAD, MAX_SPREAD, 0.2f);
		return null;
	}

	public override void UpdateInventory(Player player)
	{
		if (!player.ItemAnimationActive)
			SHOOT_SPREAD = 0f;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(20, 22);

		if (ReloadInfo.IsReloading(player) && Item.TryGetGlobalItem(out ReloadableGlobalItem global)) //Draw reload visuals
		{
			float progress = 1f - global.reloadTime / (float)Magazine.GetReloadDuration(player);
			float rotation = drawData.rotation + EaseFunction.EaseCubicInOut.Ease(progress * 3f) * player.direction;

			if (progress > 0.8f)
				rotation = drawData.rotation + (1 - EaseFunction.EaseCubicIn.Ease((progress - 0.8f) / 0.2f)) * player.direction;
			else if (progress > 0.33f)
				rotation = drawData.rotation + 1 * player.direction;

			drawInfo.DrawDataCache.Add(GetDrawHeld(drawData with { rotation = rotation }, drawInfo.drawPlayer, origin, out float armRotation));

			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
			player.SetCompositeArmBack(true, progress > 0.5f ? Player.CompositeArmStretchAmount.Quarter : Player.CompositeArmStretchAmount.Full, armRotation);
		}
		else if (player.ItemAnimationActive) //Draw shoot visuals
		{
			drawInfo.DrawDataCache.Add(GetDrawHeld(drawData, drawInfo.drawPlayer, origin, out float armRotation, new Recoil(EaseFunction.EaseCubicOut, 1, 0.4f)));
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
			player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Quarter, armRotation);

		}

		return false;
	}
}

public class StrykerTrailProjectile : GlobalProjectile
{
	public bool firedbyStriker;

	public override bool InstancePerEntity => true;

	public override bool PreDraw(Projectile projectile, ref Color lightColor)
	{
		// adapted from hunting rifle
		const int trailLength = 10;

		Main.instance.LoadProjectile(ProjectileID.SolarFlareRay);
		var defaultTexture = TextureAssets.Projectile[projectile.type].Value;
		var brightest = new Color();

		if (firedbyStriker)
		{
			for (int i = 0; i < trailLength; i++)
			{
				var texture = TextureAssets.Projectile[ProjectileID.SolarFlareRay].Value;	 

				float lerp = 1f - i / (float)(trailLength - 1);

				if (projectile.type == ProjectileID.Seed || projectile.type == ProjectileID.PoisonDartBlowgun)
					brightest = Color.Bisque * 0.1f;
				else
					brightest = TextureColorCache.GetDarkestColor(defaultTexture);

				var color = ((Color.Lerp(Color.Black * .5f, brightest * 0.5f, lerp) with { A = 0 }) * lerp).MultiplyRGBA(lightColor);
				var position = projectile.Center - Main.screenPosition - projectile.velocity * i;
				var scale = new Vector2(.5f * lerp, 1f) * projectile.scale;
				Main.EntitySpriteDraw(texture, position, null, color, projectile.rotation, texture.Size() / 2, scale, SpriteEffects.None);
			}
		}

		return true;
	}
}