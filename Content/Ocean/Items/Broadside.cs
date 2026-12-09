using Mono.Cecil;
using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Ocean.Items;

public class Broadside : ReloadableItem
{
	public class CannonballPickup : ModItem
	{
		public override string Texture => ModContent.GetInstance<BlackCannonball>().Texture;

		private int _timeLeft = 60 * 10; //10 seconds

		public override void SetStaticDefaults() => ItemID.Sets.IsAPickup[Type] = true;

		public override void SetDefaults() => Item.Size = new Vector2(20);

		public override void Update(ref float gravity, ref float maxFallSpeed)
		{
			if (--_timeLeft <= 0)
				Item.active = false;

			Item.alpha = (int)((1f - Math.Min(_timeLeft / 20f, 1)) * 255f);
		}

		public override bool CanPickup(Player player) => player.HeldItem.shoot == ModContent.ProjectileType<BlackCannonball>() && player.HeldItem.ModItem is ReloadableItem reloadable && reloadable.ReloadInfo.capacity < reloadable.Magazine.GetFullCapacity(player);

		public override bool OnPickup(Player player)
		{
			if (player.HeldItem.ModItem is ReloadableItem reloadable && reloadable.ReloadInfo.capacity < reloadable.Magazine.GetFullCapacity(player))
				reloadable.ReloadInfo.capacity++; //Restore one shot

			SoundEngine.PlaySound(SoundID.Grab, Item.Center);
			SoundEngine.PlaySound(EmptyClipSound with { Volume = 0.5f, Pitch = -0.2f }, Item.Center);
			return false;
		}
	}

	public class BlackCannonball : ModProjectile
	{
		public override void SetStaticDefaults() => Projectile.SetTrail(8);

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.Size = new Vector2(12);
		}

		public override void AI()
		{
			Projectile.velocity.Y += 0.1f;
		}

		public override void OnKill(int timeLeft)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				Item.NewItem(Projectile.GetSource_Death(), Projectile.Center, ModContent.ItemType<CannonballPickup>());

			if (!Main.dedServ)
			{
				for (int i = 0; i < 9; i++)
					Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Asphalt);

				ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(Projectile.Center, -Vector2.UnitY, Color.Black * 0.5f, 30));
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			for (int i = 0; i < ProjectileID.Sets.TrailCacheLength[Type]; i++)
			{
				float opacity = (ProjectileID.Sets.TrailCacheLength[Type] - i) / (float)ProjectileID.Sets.TrailCacheLength[Type] * 0.5f;
				Vector2 trailPosition = Projectile.oldPos[i] + Projectile.Size / 2 - Main.screenPosition + Vector2.UnitY * Projectile.gfxOffY;

				Main.EntitySpriteDraw(texture, trailPosition, null, Projectile.GetAlpha(lightColor) * opacity, Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			}

			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			return false;
		}
	}

	public override IReloadable.MagazineInfo Magazine => new(3, Item.useTime * 3);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Rocket);

	public override void SetDefaults()
	{
		Item.DefaultToBow(30, 10, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = AmmoID.Bullet;
		Item.damage = 30;
		Item.shoot = ModContent.ProjectileType<BlackCannonball>();
	}

	public override void OnReload(Item item, Player player, IReloadable.ReloadContext context)
	{
		SequenceReload(player, 10, 20);
	}

	public override bool? UseItem(Player player)
	{
		return null;
	}

	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) => type = Item.shoot;

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		var direction = Vector2.Normalize(velocity);
		for (int i = 0; i < 3; i++)
		{
			ParticleRenderers.OverPlayers.Add(new FireParticle(position + direction * 40, direction * 2, [Color.Red, Color.Yellow, Color.Orange], 1, 0.1f, EaseFunction.EaseCubicOut, 20)
			{
				PixelDivisor = 2,
				Pixellate = true
			});

			ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(position + direction * Main.rand.Next(38, 44), -Vector2.UnitY, Color.Lerp(Color.Black, Color.Gray, Main.rand.NextFloat()) * 0.8f, 30));
		}

		return true;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(14, 22);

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
			drawInfo.DrawDataCache.Add(GetDrawHeld(drawData, drawInfo.drawPlayer, origin, out float armRotation, new Recoil(EaseFunction.EaseSine, 2, 0.4f)));
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
		}

		return false;
	}
}