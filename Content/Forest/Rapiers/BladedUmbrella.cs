using SpiritReforged.Common;
using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ModCompat;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Forest.Stand;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Rapiers;

public class BladedUmbrella : ModItem, SwordStand.ISwordStandTexture
{
	public class SlowfallPlayer : ModPlayer
	{
		public override void PostUpdateEquips()
		{
			if (!Player.ItemAnimationActive && Player.velocity.Y >= 0 && Player.HeldItem.type == ModContent.ItemType<BladedUmbrella>())
				Player.slowFall = true;
		}
	}

	public class BladedUmbrellaSwing : RapierProjectile
	{
		public override string Texture => ModContent.GetInstance<BladedUmbrella>().Texture;

		public override LocalizedText DisplayName => ModContent.GetInstance<BladedUmbrella>().DisplayName;

		private BasicNoiseCone _motionCone;

		public override void SetStaticDefaults() => Main.projFrames[Type] = 2;

		public override IConfiguration SetConfiguration() => new RapierConfiguration(EaseFunction.EaseCubicOut, 70, 12, 24, 0);

		public override void AI()
		{
			base.AI();

			if (!Main.dedServ && Counter == 1)
				ParticleRenderers.OverPlayers.Add(_motionCone = (BasicNoiseCone)new BasicNoiseCone(Projectile.Center, Projectile.velocity, 20, new(120, 150)).SetColors(Color.White.Additive(100), Color.HotPink).SetIntensity(1.2f).AttachTo(Projectile));
		}

		public override float GetRotation(out float armRotation, out Player.CompositeArmStretchAmount stretch) => base.GetRotation(out armRotation, out stretch) + MathHelper.PiOver2;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (hitSweetSpot)
			{
				for (int i = 0; i < 5; i++)
				{
					float magnitude = Main.rand.NextFloat();
					ParticleRenderers.OverPlayers.Add(new EmberParticle(GetEndPosition(), Projectile.velocity.RotatedByRandom(0.5f) * magnitude * -5f, Color.DeepPink, 0.4f * (1f - magnitude), 30, 3));
				}

				if (Projectile.frame == 0 && Main.player[Projectile.owner].HeldItem.ModItem is BladedUmbrella bladedUmbrella && ++bladedUmbrella._numHits >= 3) //Must be synced
				{
					bladedUmbrella._numHits = 0;
					Projectile.frame = 1; //Expand

					SoundEngine.PlaySound(SoundID.DD2_WyvernDiveDown with { PitchRange = (0.8f, 1f )}, Projectile.Center);

					Projectile.ResetLocalNPCHitImmunity();
					Projectile.Damage();
				}
			}
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			base.ModifyHitNPC(target, ref modifiers);

			if (Projectile.frame == 1) //Expanded
				modifiers.Knockback *= 3;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float offset = Math.Max(50 * (0.5f - Progress * 2), -2);
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle source = texture.Frame(1, Main.projFrames[Type], 0, Projectile.frame, 0, -2);
			Vector2 origin = new(source.Width / 2, source.Height);
			Vector2 position = Projectile.Center - Main.screenPosition + new Vector2(0, Projectile.gfxOffY);

			Main.EntitySpriteDraw(texture, position, source, Projectile.GetAlpha(lightColor), Projectile.rotation, origin + new Vector2(0, offset), Projectile.scale, 0);
			return false;
		}
	}

	public Asset<Texture2D> StandTexture => typeof(BladedUmbrella).Texture("BladedUmbrella_Stand");

	private int _numHits;

	public override void SetStaticDefaults()
	{
		Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 2) { NotActuallyAnimating = true });
		SpiritSets.IsSword[Type] = true;
	}

	public override void SetDefaults()
	{
		Item.DefaultToSpear(ModContent.ProjectileType<BladedUmbrellaSwing>(), 1f, 18);
		Item.SetShopValues(ItemRarityColor.Blue1, Item.sellPrice(silver: 25));
		Item.noUseGraphic = false; //Required for Item.holdStyle to work
		Item.holdStyle = ItemHoldStyleID.HoldUp;
		Item.damage = 16;
		Item.knockBack = 2.8f;
		Item.UseSound = RapierProjectile.DefaultSwing;
		Item.autoReuse = true;
		MoRHelper.SetSlashBonus(Item);
	}

	public override bool MeleePrefix() => true;

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		SwungProjectile.Spawn(position, velocity, type, damage, knockback, player, Main.rand.NextFromList(-0.1f, 0.1f), source);
		return false;
	}

	public override void ModifyTooltips(List<TooltipLine> tooltips) => tooltips.RemoveAll(static x => x.Mod == "Terraria" && x.Name == "CritChance"); //Remove the line indicating crit chance

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		if (!player.ItemAnimationActive)
		{
			Texture2D texture = TextureAssets.Item[Type].Value;
			Rectangle source = texture.Frame(1, 2, 0, 1, 0, -2);
			Vector2 position = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.ThreeQuarters, -MathHelper.PiOver2 * player.direction) - Main.screenPosition + new Vector2(0, player.gfxOffY);

			drawInfo.DrawDataCache.Add(new(texture, position.ToPoint().ToVector2(), source, drawData.color, 0, new Vector2(source.Width / 2, source.Height), 1, 0, 0));
		}

		return false;
	}

	public override void AddRecipes()
	{
		CreateRecipe().AddIngredient(ItemID.Umbrella).AddIngredient(ItemID.CrimtaneBar, 8).AddTile(TileID.Anvils).Register();
		CreateRecipe().AddIngredient(ItemID.TragicUmbrella).AddIngredient(ItemID.CrimtaneBar, 8).AddTile(TileID.Anvils).Register();
	}
}