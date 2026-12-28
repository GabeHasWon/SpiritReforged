using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Subclasses.Wrenches;
using SpiritReforged.Common.Visuals;
using System.IO;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;

namespace SpiritReforged.Content.Forest.Wrenches;

public class FixerUpper : ModItem
{
	private class ScrapSentryPlayer : ModPlayer //Allow the player to create temporary scrap sentries
	{
		public static readonly Asset<Texture2D> IconTexture = typeof(FixerUpper).Texture("WrenchIcon");

		public override void Load()
		{
			On_Projectile.TurretShouldPersist += ForcePersist;
			CustomCursor.DrawCustomCursor += DrawCustomCursor;
		}

		private static bool ForcePersist(On_Projectile.orig_TurretShouldPersist orig, Projectile self)
		{
			bool result = orig(self); //|| self.TryGetGlobalProjectile(out ScrapBoostProjectile global) && global.temporarySentry;
			return result;
		}

		private static void DrawCustomCursor(bool thick)
		{
			Player player = Main.LocalPlayer;
			if (Main.gameMenu || player.mouseInterface || !ContentSamples.ProjectilesByType[player.HeldItem.shoot].sentry || !player.HasItem(ModContent.ItemType<FixerUpper>()))
				return;

			//CustomCursor.HideCursor = true;
			if (!thick)
			{
				bool sentryLimit = CountSentries(Main.LocalPlayer) == Main.LocalPlayer.maxTurrets;

				Texture2D texture = IconTexture.Value;
				Vector2 origin = new(texture.Width, 0);
				Vector2 position = Main.MouseScreen + new Vector2(12, -12);

				float scale = Main.cursorScale * 0.6f;
				float rotation = -MathHelper.PiOver2;

				//if (!Main.gameMenu && Main.LocalPlayer.hasRainbowCursor) //Rainbow cursor color
				//	color = Main.hslToRgb(Main.GlobalTimeWrappedHourly * 0.25f % 1f, 1f, 0.5f);

				Graphics.DrawOutline((offset) =>
				Main.spriteBatch.Draw(TextureColorCache.ColorSolid(texture, Color.White), position + offset * scale, null, Main.MouseBorderColor * (sentryLimit ? 2f : 0.25f), rotation, origin, scale, 0, 0));

				Main.spriteBatch.Draw(texture, position, null, Main.cursorColor * (sentryLimit ? 1f : 0.25f), rotation, origin, scale, 0, 0);
			}
		}

		public override void ResetEffects()
		{
		}

		public override bool CanUseItem(Item item) => base.CanUseItem(item);

		public override bool Shoot(Item item, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			if (ContentSamples.ProjectilesByType[type].sentry && Player.HasItem(ModContent.ItemType<FixerUpper>()) && CountSentries(Player) == Player.maxTurrets) //At sentry limit
			{
				Player.FindSentryRestingSpot(type, out int worldX, out int worldY, out int pushYUp);
				PreNewProjectile.New(source, new Vector2(worldX, worldY - pushYUp), Vector2.Zero, type, damage, knockback, Player.whoAmI, preSpawnAction: (projectile) =>
				{
					if (projectile.TryGetGlobalProjectile(out ScrapBoostProjectile global))
						global.temporarySentry = true;
				});

				Main.NewText(Player.maxTurrets);
				return false;
			}

			return true;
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
	}

	private class ScrapBoostProjectile : WrenchGlobal
	{
		public bool temporarySentry;

		public override void PostAI(Projectile projectile)
		{
			if (Duration > 0)
			{
				Duration--;
				projectile.GetGlobalProjectile<SpeedModifierProjectile>().SpeedModifier += 0.2f;

				ClientPassiveEffects(projectile, 0.5f);
			}

			if (temporarySentry)
			{
				if (Main.rand.NextBool(4))
					Dust.NewDustDirect(projectile.position, projectile.width, projectile.height, DustID.Torch);

				Main.player[projectile.owner].maxTurrets++;
			}
		}

		public override bool PreDraw(Projectile projectile, ref Color lightColor)
		{
			return true;
		}

		public override void PostDraw(Projectile projectile, Color lightColor)
		{

		}

		public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter) => bitWriter.WriteBit(temporarySentry);
		public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader) => temporarySentry = bitReader.ReadBit();
	}

	public class FixerUpperSwing : SwungProjectile, IDrawPixelated, IHitSentry
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<FixerUpper>().DisplayName;

		public override string Texture => ModContent.GetInstance<FixerUpper>().Texture;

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

			player.GetModPlayer<WrenchPlayer>().StoredScrap--;
			sentry.GetGlobalProjectile<ScrapBoostProjectile>().SetDuration(5 * 60);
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
		SwungProjectile.Spawn(position, velocity, type, damage, knockback, player, 3, source);
		return false;
	}
}