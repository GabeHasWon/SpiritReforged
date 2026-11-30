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
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Projectile.velocity.Y += 0.05f;
		}

		public override void PostAI()
		{
			if (!Main.dedServ)
			{
				_trail ??= new VertexTrail(new GradientTrail(Color.LightBlue, Color.Transparent), new NoCap(), new EntityTrailPosition(Projectile), new DefaultShader(), 5, 40, -1, (factor) => 5f);
				_trail.Update();
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.Bounce(oldVelocity);
			return --Projectile.penetrate < 1;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Color primaryColor = Color.DarkCyan;
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			int trailLength = Projectile.oldPos.Length;

			for (int i = 0; i < trailLength; i++)
			{
				float lerp = 1f - i / (float)(trailLength - 1f);
				float scale = 1.2f * Projectile.scale;
				Color color = Color.Lerp(primaryColor.MultiplyRGBA(Color.Black * 0.5f), primaryColor, lerp).Additive() * lerp;
				Vector2 position = Projectile.oldPos[i] - Main.screenPosition + Projectile.Size / 2;

				Main.EntitySpriteDraw(TextureColorCache.ColorSolid(texture, Color.White), position, null, color.Additive(), Projectile.rotation, texture.Size() / 2, scale, SpriteEffects.None);
			}

			Vector2 finalPosition = Projectile.Center - Main.screenPosition;
			Main.EntitySpriteDraw(texture, finalPosition, null, Projectile.GetAlpha(Lighting.GetColor(Projectile.Center.ToTileCoordinates())), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			return false;
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch) => _trail?.Draw(TrailSystem.TrailShaders, Main.graphics.GraphicsDevice, Matrix.Identity);

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SoundEngine.PlaySound(SoundID.Item10, target.Center);
			SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/BulletHit") with { Volume = 0.25f, Pitch = 0.1f }, target.Center); //CACHE ME

			ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center, Vector2.Zero, Color.Orange, 0.4f, 30)
			{
				TimeActive = 15
			});

			ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center, Vector2.Zero, Color.White.Additive(), 0.3f, 25)
			{
				TimeActive = 12
			});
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
		Item.damage = 0;
		Item.knockBack = 5;
		Item.value = Item.buyPrice(copper: 15);
	}
}