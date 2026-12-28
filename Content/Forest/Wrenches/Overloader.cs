using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.NPCCommon;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.PrimitiveShape;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Subclasses.Wrenches;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;

namespace SpiritReforged.Content.Forest.Wrenches;

public class Overloader : CopperSpanner
{
	private class ToastedProjectile : WrenchGlobal
	{
		public override void PostAI(Projectile projectile)
		{
			if (Duration > 0)
			{
				Duration--;
				if (Main.rand.NextBool(10))
				{
					Vector2 position = projectile.Center + Main.rand.NextVector2Circular(30, 30) * Main.rand.NextFloat();

					ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(position, -Vector2.UnitY, Color.Black * 0.5f, 40, new(false, true, 0)));
					ParticleRenderers.UnderProjectiles.Add(new CompositeSmoke(position, -Vector2.UnitY, Color.Gray, 40, new(false, true, 0)) { Variant = Main.rand.Next(3, 6) });
				}
			}
		}

		public override void PostDraw(Projectile projectile, Color lightColor) { }

		public override Color? GetAlpha(Projectile projectile, Color lightColor) => (Duration > 0) 
			? lightColor.MultiplyRGB(Color.Lerp(Color.White, Color.DarkGray, Duration / (float)FullDuration * 5)) * projectile.Opacity 
			: null;
	}

	public sealed class OverloaderExplosion : ModProjectile
	{
		public ref float Power => ref Projectile.ai[0];

		private bool _initialized;
		public int timeLeftMax = 18; //CHANGE TO CONST

		public override void SetStaticDefaults() => Main.projFrames[Type] = 9;

		public override void SetDefaults()
		{
			Projectile.Size = new Vector2(100);
			Projectile.ignoreWater = true;
			Projectile.tileCollide = false;
			Projectile.friendly = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = timeLeftMax;

			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			if (!_initialized)
			{
				Vector2 center = Projectile.Center;
				Projectile.Size += new Vector2((int)(Power * 20));
				Projectile.Center = center;

				if (!Main.dedServ) //One-time explosion effects
				{
					Main.LocalPlayer.SimpleShakeScreen(4, 5, 10, 300);

					SoundEngine.PlaySound(SoundID.Item53 with { Pitch = 0.5f, PitchVariance = 0.3f });
					SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, Projectile.Center);
					SoundEngine.PlaySound(SoundID.DD2_KoboldExplosion with { Pitch = -0.2f, Volume = 0.8f }, Projectile.Center);
					Vector2 stretch = Vector2.One;

					for (int i = 0; i < 8 + Power * 0.2f; i++)
					{
						Vector2 direction = Main.rand.NextVector2Circular(1, 1);
						Vector2 position = Projectile.Center + direction * 50;
						int timeLeft = Main.rand.Next(20, 50);

						ParticleRenderers.OverNPCs.Add(new CompositeSmoke(position, direction * 2, Color.Black * 0.4f, timeLeft, new(false, true, 0))
						{
							Scale = Main.rand.NextFloat(1f, 1.5f)
						});

						ParticleRenderers.OverNPCs.Add(new CompositeSmoke(position, direction * 2, Color.Gray, timeLeft, new(false, true, 0)) { Variant = Main.rand.Next(3, 6) });
						ParticleRenderers.OverNPCs.Add(new EmberParticle(position, Projectile.Center.DirectionTo(position) * Main.rand.NextFloat(5), Color.OrangeRed, 0.8f, Main.rand.Next(10, 20), 5));
					}
				}

				_initialized = true;
			}

			Projectile.UpdateFrame((int)((Main.projFrames[Type] + 1) * (60f / timeLeftMax)));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.OnFire, 120 + 10 * (int)Power);

			ParticleRenderers.OverNPCs.Add(new FireParticle(target.Center, Vector2.UnitY * -4f, [Color.White, Color.Orange, Color.Red], 1f, 0.12f, EaseFunction.EaseCircularOut, 35)
			{ PixelDivisor = 2 });

			for (int i = 0; i < 3; i++)
			{
				Vector2 position = target.Center + Main.rand.NextVector2Circular(20, 20) * Main.rand.NextFloat();

				ParticleRenderers.OverNPCs.Add(new CompositeSmoke(position, -Vector2.UnitY, Color.Black, 30, new(false, false, 0)) { Variant = Main.rand.Next(3, 6) });
				ParticleRenderers.OverNPCs.Add(new CompositeSmoke(position, -Vector2.UnitY, Color.Gray, 30, new(false, false, 0)) { Variant = Main.rand.Next(3, 6) });
			}

			ParticleRenderers.OverNPCs.Add(new ImpactLinePrim(target.Center, Vector2.UnitX * Main.rand.NextFloat(-0.1f, 0.1f), Color.OrangeRed.Additive(), new Vector2(1, 2), 10, 0));
			ParticleRenderers.OverNPCs.Add(new ImpactLinePrim(target.Center, Vector2.UnitX * Main.rand.NextFloat(-0.1f, 0.1f), Color.White.Additive(), Vector2.One, 10, 0));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle source = texture.Frame(1, Main.projFrames[Type], 0, Projectile.frame, 0, -2);

			for (int i = 0; i < 3; i++)
			{
				Color color = Projectile.GetAlpha(Color.White.Additive(100) * (1f - i * 0.2f));
				Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, color, Projectile.rotation, source.Size() / 2, Projectile.scale + i * 0.1f, 0);
			}

			Texture2D bloom = AssetLoader.LoadedTextures["Bloom"].Value;
			float progress = (float)Projectile.timeLeft / timeLeftMax;
			Main.EntitySpriteDraw(bloom, Projectile.Center - Main.screenPosition, null, Color.White.Additive() * 0.75f, Projectile.rotation, bloom.Size() / 2, Projectile.scale * progress * 0.5f, 0);
			Main.EntitySpriteDraw(bloom, Projectile.Center - Main.screenPosition, null, Color.Orange.Additive() * 0.5f, Projectile.rotation, bloom.Size() / 2, Projectile.scale * progress, 0);

			Effect blurEffect = AssetLoader.LoadedShaders["BlurLine"].Value;
			var blurLine = new SquarePrimitive()
			{
				Position = Projectile.Center - Main.screenPosition,
				Height = 200,
				Length = 36 * progress,
				Rotation = MathHelper.PiOver2,
				Color = Color.Goldenrod * progress
			};
			PrimitiveRenderer.DrawPrimitiveShape(blurLine, blurEffect);

			return false;
		}
	}

	public sealed class OverloaderSwing : CopperSpannerSwing, IDrawPixelated, IHitSentry
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<Overloader>().DisplayName;
		public override string Texture => ModContent.GetInstance<Overloader>().Texture;

		public override IConfiguration SetConfiguration() => new BasicConfiguration(EaseFunction.EaseCubicOut, 50, 25);

		void IHitSentry.OnHitSentry(Player player, Projectile sentry, ref int cooldown)
		{
			const int scrap_limit = 3;

			if (player.TryGetModPlayer(out WrenchPlayer wrenchPlayer))
			{
				int totalScrap = Math.Min(wrenchPlayer.StoredScrap, scrap_limit);
				wrenchPlayer.StoredScrap = Math.Max(wrenchPlayer.StoredScrap - scrap_limit, 0);

				if (player.whoAmI == Main.myPlayer) //EXPLODE
					Projectile.NewProjectile(sentry.GetSource_Misc("WrenchHit"), sentry.Center + Main.rand.NextVector2Circular(10, 10), Vector2.Zero, ModContent.ProjectileType<OverloaderExplosion>(), 999, 9, Projectile.owner, totalScrap);
			}

			sentry.GetGlobalProjectile<ToastedProjectile>().SetDuration(5 * 60);
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch)
		{
			if (!_recoiling)
				DrawPixelatedSmear(spriteBatch, new Color(187, 165, 124));
		}
	}

	public override void SetStaticDefaults() => NPCShopHelper.AddEntry(new NPCShopHelper.ConditionalEntry(static (shop) => shop.NpcType == NPCID.GoblinTinkerer, new NPCShop.Entry(Type)));

	public override void SetDefaults()
	{
		base.SetDefaults();

		Item.SetShopValues(ItemRarityColor.Orange3, Item.buyPrice(gold: 4, silver: 30));
		Item.damage = 20;
		Item.useTime = Item.useAnimation = 22;
		Item.shoot = ModContent.ProjectileType<OverloaderSwing>();
	}
}