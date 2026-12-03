using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Misc;

public class SpikebombLauncher : ModItem
{
	public class Spikebomb : ModProjectile
	{
		public override string Texture => ModContent.GetInstance<SpikebombLauncher>().Texture;

		private int _targetWhoAmI = -1;

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.Size = new Vector2(12);
			Projectile.hide = true;
			Projectile.penetrate = -1;
		}

		public override void AI()
		{
			if (_targetWhoAmI != -1 && Main.npc[_targetWhoAmI] is NPC target && target.active) //Stuck to a target
			{
				Projectile.Center = target.Center;
				Projectile.gfxOffY = target.gfxOffY;
				Projectile.timeLeft = 2;
			}
			else
			{
				Projectile.rotation += Projectile.velocity.X * 0.05f;
				Projectile.velocity.Y += 0.1f;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (target.life > 0)
			{
				_targetWhoAmI = target.whoAmI;
				Projectile.velocity = Projectile.Center - target.Center;
			}
		}

		public override bool? CanDamage() => (_targetWhoAmI == -1 || Projectile.timeLeft < 2) ? null : false;

		public override void OnKill(int timeLeft)
		{
			const int range = 100;

			Projectile.Resize(range, range);
			Projectile.Damage();

			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
			PolynomialEase ease = new(static x => (float)(0.5 + 0.5 * Math.Pow(x, 0.5)));
			Vector2 stretch = new(2, 1);

			ParticleRenderers.UnderProjectiles.Add(new TexturedPulseCircle(Projectile.Center, Color.OrangeRed.Additive(100), Color.Red, 1f, range * 2, 20, "Star2", stretch, ease)
			{ Angle = Main.rand.NextFloatDirection() });

			ParticleRenderers.UnderProjectiles.Add(new TexturedPulseCircle(Projectile.Center, Color.LightGoldenrodYellow.Additive(150), Color.Red, 0.5f, range * 2, 20, "Star2", stretch, ease)
			{ Angle = Main.rand.NextFloatDirection() });

			float lightRotation = Main.rand.NextFloatDirection(); //Burst of light in the center
			for (int i = 0; i < 3; i++)
				ParticleRenderers.UnderProjectiles.Add(new DissipatingImage(Projectile.Center, Color.Goldenrod.Additive(), Main.rand.NextFloatDirection(), 0.002f * range, 0, "GodrayCircle", 15));

			for (int i = 0; i < range / 10; i++)
				ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(Projectile.Center + Main.rand.NextVector2Circular(range / 2, range / 2), -Vector2.UnitY, Color.Lerp(Color.Black, Color.DimGray, Main.rand.NextFloat()), Main.rand.Next(40, 80)));

			for (int i = 0; i < range / 20; i++)
				ParticleRenderers.OverPlayers.Add(new CompositeSmoke(Projectile.Center + Main.rand.NextVector2Circular(range / 2, range / 2), -Vector2.UnitY, Color.Lerp(Color.DarkGray, Color.Gray, Main.rand.NextFloat()), Main.rand.Next(40, 80))
				{ Variant = CompositeSmoke.SmallVariant });
		}

		public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
		{
			fallThrough = false;
			return true;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.velocity = Vector2.Zero;
			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle source = new(0, 64, 22, 22);

			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, Projectile.GetAlpha(lightColor), Projectile.rotation, source.Size() / 2, Projectile.scale, 0);
			return false;
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => behindNPCsAndTiles.Add(index);
	}

	public const int LIMIT = 4;

	public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 3) { NotActuallyAnimating = true });

	public override void SetDefaults()
	{
		Item.DefaultToBow(50, 4, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = ItemID.Grenade;
		Item.shoot = ModContent.ProjectileType<Spikebomb>();
		Item.damage = 25;
		Item.knockBack = 2;
	}

	public override bool AltFunctionUse(Player player) => player.ownedProjectileCounts[Item.shoot] > 0;

	public override bool CanUseItem(Player player)
	{
		if (player.altFunctionUse == 2)
		{
			foreach (Projectile projectile in Main.ActiveProjectiles) //Detonate all spikebombs
			{
				if (projectile.owner == player.whoAmI && projectile.type == Item.shoot)
					projectile.Kill();
			}

			return false;
		}

		return true;
	}

	public override bool? UseItem(Player player)
	{
		if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[Item.shoot] + 1 > LIMIT)
		{
			Projectile oldest = null;
			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.owner == player.whoAmI && projectile.type == Item.shoot && (oldest is null || projectile.timeLeft < oldest.timeLeft))
					oldest = projectile;
			}

			oldest?.Kill(); //Kill only the oldest projectile
		}

		return true;
	}

	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) => type = Item.shoot;

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		for (int i = 0; i < 10; i++)
			Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8, 8), DustID.Torch, velocity * 0.1f).noGravity = true;

		for (int i = 0; i < 3; i++)
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(position + Main.rand.NextVector2Circular(8, 8), Vector2.Normalize(velocity), Color.Lerp(Color.Black, Color.Gray, Main.rand.NextFloat()) * 0.5f, 60));

		return true;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(10, 26);
		Rectangle source = drawData.texture.Frame(1, 3, 0, 1, 0, -2);

		drawInfo.DrawDataCache.Add(ReloadableItem.GetDrawHeld(drawData with { sourceRect = source }, drawInfo.drawPlayer, origin, out float armRotation, new ReloadableItem.Recoil(EaseFunction.CompoundEase([EaseFunction.EaseCubicOut, EaseFunction.EaseSine]), 3, 1.2f)));
		player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);

		return false;
	}
}