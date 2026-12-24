using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.Trail_Components;
using SpiritReforged.Common.PrimitiveRendering.Trails;
using SpiritReforged.Common.Visuals;

namespace SpiritReforged.Content.Forest.Ammo;

public class Sabot : ModItem
{
	public class SabotProjectile : ModProjectile, IDrawPixelated
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<Sabot>().DisplayName;

		private VertexTrail _trail;

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.CritChance = 8;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.extraUpdates = 2;
			Projectile.Size = new(4);
		}

		public override void AI()
		{
			const int fadeout_time = 20;

			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (Projectile.timeLeft <= fadeout_time)
			{
				Projectile.Opacity -= 1 / (float)fadeout_time;
				_trail?.Dissolve();
			}
		}

		public override void PostAI()
		{
			if (!Main.dedServ)
			{
				_trail ??= new VertexTrail(new LightColorTrail(Color.White * 0.8f, Color.Yellow * 0.5f), new TriangleCap(), new ProjectileOffsetTrailPosition(Projectile, new Vector2(0, -4)), new DefaultShader(), 6, 70, -1);
				_trail.Update();
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Vector2 finalPosition = Projectile.Center - Main.screenPosition;

			Main.EntitySpriteDraw(texture, finalPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			return false;
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch) => _trail?.Draw(TrailSystem.TrailShaders, Main.graphics.GraphicsDevice, Matrix.Identity);
	}

	public override void SetDefaults()
	{
		Item.DamageType = DamageClass.Ranged;
		Item.shoot = ModContent.ProjectileType<SabotProjectile>();
		Item.maxStack = Item.CommonMaxStack;
		Item.ammo = AmmoID.Bullet;
		Item.consumable = true;
		Item.shootSpeed = 6.5f;
		Item.damage = 6;
		Item.crit = 8;
		Item.knockBack = 2.5f;
		Item.SetShopValues(ItemRarityColor.Green2, Item.buyPrice(copper: 17));
	}

	public override void AddRecipes() => CreateRecipe(30).AddIngredient(ItemID.MusketBall, 30).AddIngredient(ItemID.Bone).AddTile(TileID.Anvils).Register();
}