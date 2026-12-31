using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Subclasses.Wrenches;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using System.IO;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;

namespace SpiritReforged.Content.Forest.Wrenches;

public class FixerUpper : ModItem
{
	private class BoostProjectile : WrenchGlobal
	{
		public static readonly Asset<Texture2D> HologramTexture = typeof(FixerUpper).Texture("HologramNoise");
		public bool TemporarySentry { get; set; }

		public override void PostAI(Projectile projectile)
		{
			if (Duration > 0)
			{
				Duration--;
				projectile.GetGlobalProjectile<SpeedModifierProjectile>().SpeedModifier += 0.2f;

				ClientPassiveEffects(projectile, 0.5f);
			}

			if (TemporarySentry)
			{
				if (Main.rand.NextBool(8))
					ParticleRenderers.UnderProjectiles.Add(new TriangleParticle(Main.rand.NextVector2FromRectangle(projectile.Hitbox), -Vector2.UnitY, Color.White, Color.Cyan, Main.rand.NextFloat(0.25f, 0.5f), 30, AddLight: false));

				//if (Main.rand.NextBool(20))
				//	ParticleRenderers.OverPlayers.Add(new TriangleParticle(Main.rand.NextVector2FromRectangle(projectile.Hitbox), -Vector2.UnitY, Color.White * 0.3f, Color.LightBlue * 0.3f, Main.rand.NextFloat(0.5f, 0.75f), 30, AddLight: false));
			}
		}

		public override bool PreDraw(Projectile projectile, ref Color lightColor)
		{
			if (TemporarySentry)
			{
				Texture2D texture = TextureAssets.Projectile[projectile.type].Value;
				Texture2D noiseTexture = HologramTexture.Value;
				float opacity = (float)Math.Sin(Main.timeForVisualEffects / 30f);

				Effect effect = AssetLoader.LoadedShaders["HolographicGradient"].Value;
				effect.Parameters["dimensions"].SetValue(texture.Size());
				effect.Parameters["noiseDimensions"].SetValue(noiseTexture.Size());
				effect.Parameters["outlineColor"].SetValue((Color.White * (1f - opacity)).ToVector4());
				effect.Parameters["opacity"].SetValue(opacity);
				effect.Parameters["displacement"].SetValue(new Vector2((float)(Main.timeForVisualEffects / 1200.0), 0));
				effect.Parameters["overlayTexture"].SetValue(noiseTexture);

				Main.spriteBatch.End();
				Main.spriteBatch.Begin(SpriteSortMode.Immediate, default, SamplerState.PointClamp, DepthStencilState.Default, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);

				lightColor = Color.White;
			}

			return true;
		}

		public override void PostDraw(Projectile projectile, Color lightColor)
		{
			base.PostDraw(projectile, lightColor);

			if (TemporarySentry)
			{
				Main.spriteBatch.End();
				Main.spriteBatch.BeginDefault();
			}
		}

		public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter) => bitWriter.WriteBit(TemporarySentry);
		public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader) => TemporarySentry = bitReader.ReadBit();
	}

	public class FixerUpperSwing : SwungProjectile, IDrawPixelated, IHitSentry
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<FixerUpper>().DisplayName;

		public override string Texture => ModContent.GetInstance<FixerUpper>().Texture;

		public ref float AltFunctionsUse => ref Projectile.ai[0];

		public override IConfiguration SetConfiguration() => new BasicConfiguration(EaseFunction.EaseCubicOut, 40, 25);

		public override float GetRotation(out float armRotation, out Player.CompositeArmStretchAmount stretch)
		{
			float value = base.GetRotation(out armRotation, out stretch);
			return value + (MathHelper.PiOver4 - Progress) * SwingDirection;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => IHitSentry.DropScrap(Main.player[Projectile.owner], target);

		void IHitSentry.OnHitSentry(Player player, Projectile sentry, ref int cooldown)
		{
			IHitSentry.ClientHitEffects(sentry);

			if (AltFunctionsUse == 2) //Spawn a temporary copy
			{
				player.FindSentryRestingSpot(sentry.type, out int worldX, out int worldY, out int pushYUp);
				PreNewProjectile.New(Projectile.GetSource_FromAI(), new Vector2(worldX, worldY - pushYUp), Vector2.Zero, sentry.type, sentry.damage, sentry.knockBack, player.whoAmI, preSpawnAction: (projectile) =>
				{
					if (projectile.TryGetGlobalProjectile(out BoostProjectile global))
						global.TemporarySentry = true;
				});

				player.GetModPlayer<WrenchPlayer>().StoredScrap -= 3;
			}
			else
			{
				player.GetModPlayer<WrenchPlayer>().StoredScrap--;
				sentry.GetGlobalProjectile<BoostProjectile>().SetDuration(5 * 60);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			SpriteEffects effects = (SwingDirection == -1) ? SpriteEffects.FlipVertically : default;
			Vector2 origin = new(4, (effects == SpriteEffects.FlipVertically) ? 6 : texture.Height - 6); //The handle

			DrawHeld(lightColor, origin, Projectile.rotation, effects);
			return false;
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch) => DrawPixelatedSmear(spriteBatch, new Color(183, 88, 35));

		public void DrawPixelatedSmear(SpriteBatch spriteBatch, Color color)
		{
			Player owner = Main.player[Projectile.owner];

			//Draw a custom smear
			Main.instance.LoadProjectile(985);
			Texture2D smear = TextureAssets.Projectile[985].Value;

			SpriteEffects effects = (SwingDirection == -1) ? SpriteEffects.FlipVertically : default;
			Rectangle source = smear.Frame(1, 4, 0, (int)(Progress * 14f));
			float rotation = Projectile.rotation - MathHelper.PiOver2 * SwingDirection + SwingDirection * Progress;

			Color lightColor = Lighting.GetColor(Projectile.Center.ToTileCoordinates());
			Vector2 origin = new(source.Width, source.Height / 2);
			Vector2 smearWorldPosition = owner.Center + (Vector2.UnitX * (GetConfig<BasicConfiguration>().Reach + 20)).RotatedBy(rotation);
			Vector2 smearDrawPosition = smearWorldPosition - Main.screenPosition;

			IDrawPixelated.PixelateDrawPosition(ref smearDrawPosition);

			spriteBatch.Draw(smear, smearDrawPosition, source, Projectile.GetAlpha(lightColor.MultiplyRGB(color)), rotation, origin, 0.25f, effects, 0);
			spriteBatch.Draw(smear, smearDrawPosition, source, Projectile.GetAlpha(lightColor.MultiplyRGB(color)).Additive(100), rotation, origin, 0.2f, effects, 0);
		}
	}

	public override void Load() => On_Projectile.TurretShouldPersist += ForcePersist;

	private static bool ForcePersist(On_Projectile.orig_TurretShouldPersist orig, Projectile self)
	{
		bool result = orig(self) || self.TryGetGlobalProjectile(out BoostProjectile global) && global.TemporarySentry;
		return result;
	}

	public static int CountSentries(Player player)
	{
		int count = 0;
		foreach (Projectile projectile in Main.ActiveProjectiles)
		{
			if (projectile.owner == player.whoAmI && projectile.WipableTurret)
				count++;
		}

		return count;
	}

	public override void SetDefaults()
	{
		Item.Size = new(38, 40);
		Item.damage = 12;
		Item.useTime = Item.useAnimation = 22;
		Item.useStyle = ItemUseStyleID.Swing;
		Item.noUseGraphic = true;
		Item.noMelee = true;
		Item.DamageType = ModContent.GetInstance<WrenchClass>();
		Item.knockBack = 4;
		Item.useTurn = true;
		Item.rare = ItemRarityID.Blue;
		Item.shootSpeed = 1;
		Item.shoot = ModContent.ProjectileType<FixerUpperSwing>();
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		SwungProjectile.Spawn(position, velocity, type, damage, knockback, player, 3, source, player.altFunctionUse);
		return false;
	}

	public override bool AltFunctionUse(Player player)
	{
		foreach (Projectile projectile in Main.ActiveProjectiles)
		{
			if (projectile.owner == player.whoAmI && projectile.TryGetGlobalProjectile(out BoostProjectile global) && global.TemporarySentry)
				return false;
		}

		return true;
	}
}