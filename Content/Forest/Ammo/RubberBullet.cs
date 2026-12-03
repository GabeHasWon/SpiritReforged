using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.Trail_Components;
using SpiritReforged.Common.PrimitiveRendering.Trails;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;

namespace SpiritReforged.Content.Forest.Ammo;

public class RubberBullet : ModItem
{
	public class RubberBulletProjectile : ModProjectile, IDrawPixelated
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<RubberBullet>().DisplayName;

		private VertexTrail _trail;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailingMode[Type] = 0;
			ProjectileID.Sets.TrailCacheLength[Type] = 5;
		}

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 2;
			Projectile.extraUpdates = 1;
			Projectile.Size = new(4);
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Projectile.velocity.Y += 0.1f;

			if (Projectile.timeLeft <= 60)
			{
				Projectile.Opacity -= 1 / 60f;
				_trail?.Dissolve();
			}
		}

		public override void PostAI()
		{
			if (!Main.dedServ)
			{
				_trail ??= new VertexTrail(new LightColorTrail(Color.LightCyan * 0.3f, Color.Transparent), new NoCap(), new ProjectileOffsetTrailPosition(Projectile, new Vector2(0, -8)), new DefaultShader(), 6, 70, -1);
				_trail.Update();
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.Bounce(oldVelocity);
			return --Projectile.penetrate < 1;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SoundEngine.PlaySound(SoundID.Item10, target.Center);

			if (Projectile.penetrate > 1)
			{
				ParticleRenderers.OverNPCs.Add(new PulseCircle(Projectile.Center, Color.Cyan, 0.2f, 100, 15, Common.Easing.EaseFunction.EaseCubicOut).WithSkew(0.5f, Projectile.velocity.ToRotation()));

				for (int i = 0; i < 3; i++)
					ParticleRenderers.OverNPCs.Add(new EmberParticle(Projectile.Center + Main.rand.NextVector2Circular(14, 14), Vector2.Normalize(Projectile.velocity) * -Main.rand.NextFloat(), Color.DarkCyan, 0.3f, 10, 2));
			}

			Projectile.Bounce(Projectile.velocity);
			Projectile.velocity *= Main.rand.NextFloat(0.1f, 0.3f);
			Projectile.velocity.Y -= Main.rand.NextFloat(4f, 6f);
			Projectile.timeLeft = 60;
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => overWiresUI.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Vector2 finalPosition = Projectile.Center - Main.screenPosition;

			Main.EntitySpriteDraw(texture, finalPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			return false;
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch)
		{
			Color lightColor = Lighting.GetColor(Projectile.Center.ToTileCoordinates());
			Color primaryColor = Color.DarkCyan;

			Texture2D texture = TextureAssets.Projectile[Type].Value;
			int trailLength = Projectile.oldPos.Length;
			float fadeout = Math.Clamp((Projectile.timeLeft - 30f) / 30f, 0f, 1f);

			if (fadeout > 0)
			{
				for (int i = 0; i < trailLength; i++)
				{
					float lerp = 1f - i / (float)(trailLength - 1f);
					float scale = 1.4f * Projectile.scale / 2;
					Color color = Color.Lerp(primaryColor.MultiplyRGBA(Color.Black * 0.5f), primaryColor, lerp).Additive() * lerp * fadeout;
					Vector2 position = Projectile.oldPos[i] - Main.screenPosition + Projectile.Size / 2;

					IDrawPixelated.PixelateDrawPosition(ref position);

					Main.EntitySpriteDraw(TextureColorCache.ColorSolid(texture, Color.White), position, null, lightColor.MultiplyRGB(color).Additive() * 0.6f, Projectile.rotation, texture.Size() / 2, scale, SpriteEffects.None);
				}
			}

			_trail?.Draw(TrailSystem.TrailShaders, Main.graphics.GraphicsDevice, Matrix.Identity);
		}
	}

	public override void SetDefaults()
	{
		Item.DamageType = DamageClass.Ranged;
		Item.shoot = ModContent.ProjectileType<RubberBulletProjectile>();
		Item.maxStack = Item.CommonMaxStack;
		Item.ammo = AmmoID.Bullet;
		Item.consumable = true;
		Item.shootSpeed = 5f;
		Item.damage = 3;
		Item.knockBack = 7;
		Item.value = Item.buyPrice(copper: 15);
	}

	public override void AddRecipes() => CreateRecipe(20).AddIngredient(ItemID.Gel).AddTile(TileID.Solidifier).Register();
}