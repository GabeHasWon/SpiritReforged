using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Ocean.Items.Blunderbuss;
using SpiritReforged.Content.Particles;
using SpiritReforged.Content.Underground.Items;
using SpiritReforged.Content.Underground.Items.BigBombs;
using SpiritReforged.Content.Underground.Items.Zipline;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Misc;

public class Bazooka : ModItem
{
	public class BazookaRocket : ModProjectile
	{
		public override void SetDefaults()
		{
			Projectile.CloneDefaults(ProjectileID.RocketI);
			Projectile.extraUpdates = 1;
			Projectile.penetrate = 1;
			Projectile.aiStyle = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			if (Main.rand.NextBool(3))
			{
				Dust.NewDustDirect(Projectile.position - Projectile.velocity, Projectile.width, Projectile.height, DustID.Torch).noGravity = true;
			}
		}

		public override void OnKill(int timeLeft)
		{
			const int explosion = 100;

			Projectile.Resize(explosion, explosion);
			Projectile.Damage();

			SoundEngine.PlaySound(Bomb.Explosion with { Volume = 0.3f, PitchRange = (0.8f, 1f) }, Projectile.Center);
			ParticleRenderers.UnderProjectiles.Add(new PulseCircle(Projectile.Center, Color.Goldenrod.Additive(), Color.OrangeRed.Additive(), 1f, explosion * 1.3f, 20, EaseFunction.EaseOutBack(0.1f))
			{
				Angle = Main.rand.NextFloat(-MathHelper.TwoPi, MathHelper.TwoPi)
			});

			ParticleRenderers.UnderProjectiles.Add(new PulseCircle(Projectile.Center, Color.White.Additive(), Color.OrangeRed.Additive(), 0.9f, explosion * 1.3f, 20, EaseFunction.EaseOutBack(0.1f))
			{
				Angle = Main.rand.NextFloat(-MathHelper.TwoPi, MathHelper.TwoPi)
			});

			for (int i = 0; i < explosion / 10; i++)
			{
				float magnitude = Main.rand.NextFloat();
				var velocity = Main.rand.NextVector2Unit() * magnitude * 2;
				float scale = (1f - magnitude) * 0.02f * explosion;

				ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center + velocity * 10, velocity, Color.OrangeRed.Additive(), scale, 30, 3));
				ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center + velocity * 10, velocity, Color.White.Additive(), scale * 0.5f, 30, 3));

				Dust.NewDustPerfect(Projectile.Center + velocity * 5, DustID.Torch);

				if (Main.rand.NextBool())
				{
					ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(Projectile.Center + velocity * 5, velocity * 0.5f, Color.OrangeRed.Additive(100), Main.rand.Next(40, 60), new(false, false, 0.1f)));
					ParticleRenderers.UnderNPCs.Add(new CompositeSmoke(Projectile.Center + velocity * 10, -Vector2.UnitY, Color.DarkGray * 0.5f, Main.rand.Next(40, 60), new(false, true, 0.1f))
					{ Variant = CompositeSmoke.SmallVariant });
				}
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);

			return false;
		}
	}

	public override void SetDefaults()
	{
		Item.DefaultToBow(90, 4, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = ItemID.Grenade;
		Item.shoot = ModContent.ProjectileType<BazookaRocket>();
		Item.damage = 25;
		Item.knockBack = 2;
	}

	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
	{
		type = Item.shoot;
		Vector2 endPoint = position + Vector2.Normalize(velocity) * 36;

		if (Collision.CanHit(position, 2, 2, endPoint, 2, 2))
			position = endPoint;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		for (int i = 0; i < 10; i++)
			Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8, 8), DustID.Torch, velocity * 0.1f).noGravity = true;

		for (int i = 0; i < 3; i++)
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(position + Main.rand.NextVector2Circular(8, 8), Vector2.Normalize(velocity).RotatedByRandom(1), Color.Lerp(Color.Black, Color.Gray, Main.rand.NextFloat()) * 0.9f, 60, new(false, true, 0)));

		for (int i = 0; i < 3; i++)
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(position - Vector2.Normalize(velocity) * 70 + Main.rand.NextVector2Circular(8, 8), (Vector2.Normalize(velocity) * -0.2f).RotatedByRandom(1), Color.Gray * 0.5f, 120, new(false, true, 0)));

		SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Explosion_0" + Main.rand.Next(1, 3)) with { Volume = 0.2f, Pitch = 1f }, position); //CACHE ME
		return true;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		const float reload_interval = 0.5f;

		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(36, 20);
		float progress = 1f - player.itemAnimation / (float)player.itemAnimationMax;

		if (progress > reload_interval)
		{
			if (player.itemAnimation == 30)
			{
				SoundEngine.PlaySound(ReloadableItem.EmptyClipSound with { Volume = 0.3f, PitchRange = (-1f, -0.75f) }, player.Center);
				SoundEngine.PlaySound(ReloadableItem.ShellLoadSound with { Volume = 0.5f, PitchRange = (-0.2f, -0.1f) }, player.Center);
			}

			Texture2D rocketTexture = TextureAssets.Projectile[ModContent.ProjectileType<BazookaRocket>()].Value;
			float rotation = drawData.rotation += 0.3f * EaseFunction.EaseInOutBack().Ease((progress - reload_interval) / (1f - reload_interval)) * player.direction;

			if (player.direction == -1)
				rotation += MathHelper.Pi;

			Vector2 position = player.GetFrontHandPosition(player.compositeFrontArm.stretch, drawData.rotation) + new Vector2(origin.X + 30 * EaseFunction.EaseInOutBack(0.8f).Ease(1f - progress), -11 * player.direction).RotatedBy(rotation);
			Color color = Lighting.GetColor(position.ToTileCoordinates()) * Math.Min((progress - 0.5f) / 0.2f, 1);

			drawInfo.DrawDataCache.Add(new(rocketTexture, position - Main.screenPosition + new Vector2(0, player.gfxOffY), null, color, rotation, rocketTexture.Size() / 2, 1, 0));
			
			origin.X += 10 * EaseFunction.EaseSine.Ease((progress - reload_interval) / (1f - reload_interval));
			player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, rotation - MathHelper.PiOver2);
		}

		drawInfo.DrawDataCache.Add(ReloadableItem.GetDrawHeld(drawData, drawInfo.drawPlayer, origin, out float armRotation, new ReloadableItem.Recoil(EaseFunction.CompoundEase([EaseFunction.EaseOutBack(1), EaseFunction.EaseSine]), 3f, 0.8f)));
		
		if (progress > reload_interval)
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters, armRotation);
		else
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation + 0.5f * player.direction);

		return false;
	}
}