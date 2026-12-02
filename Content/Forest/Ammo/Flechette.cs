using SpiritReforged.Common.NPCCommon;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.Trail_Components;
using SpiritReforged.Common.PrimitiveRendering.Trails;
using SpiritReforged.Common.Visuals;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Ammo;

public class Flechette : ModItem
{
	public class FlechetteModPlayer : ModPlayer
	{
		public override bool Shoot(Item item, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			if (type == ModContent.ProjectileType<FlechetteProjectile>())
			{
				float spread = Player.GetModPlayer<StatsPlayer>().Inaccuracy.ApplyTo(0.4f);
				for (int i = 0; i < COUNT; i++)
					Projectile.NewProjectile(source, position, (velocity * Main.rand.NextFloat(0.8f, 1.2f)).RotatedByRandom(spread), type, damage, knockback, Player.whoAmI);

				return false;
			}
			else
			{
				return true;
			}
		}
	}

	public class FlechetteProjectile : ModProjectile, IDrawPixelated
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<Flechette>().DisplayName;

		private VertexTrail _trail;

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.ArmorPenetration = 5;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.extraUpdates = 1;
			Projectile.timeLeft = 60;
			Projectile.Size = new(4);
		}

		public override void AI()
		{
			const int fadeout_time = 20;

			if (Projectile.timeLeft <= fadeout_time)
			{
				Projectile.Opacity -= 1 / (float)fadeout_time;
				_trail?.Dissolve();
			}

			if (Projectile.timeLeft <= 35)
			{
				Projectile.velocity.Y += 1f;
				Projectile.velocity.X *= 0.99f;

				Projectile.rotation += Projectile.velocity.X / 20f;
			}
			else
			{
				Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			}
		}

		public override void PostAI()
		{
			if (!Main.dedServ)
			{
				_trail ??= new VertexTrail(new LightColorTrail(Color.White * 0.5f, Color.Transparent), new TriangleCap(), new ProjectileOffsetTrailPosition(Projectile, new Vector2(0, -8)), new DefaultShader(), 6, 70, -1);
				_trail.Update();
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.velocity.X *= 0.7f;
			_trail?.Dissolve();

			return false;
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

	public const int COUNT = 3;

	public override void SetStaticDefaults() => NPCShopHelper.AddEntry(new NPCShopHelper.ConditionalEntry(static (shop) => shop.NpcType == NPCID.ArmsDealer, new NPCShop.Entry(ModContent.ItemType<Flechette>(), Condition.DownedEowOrBoc)));

	public override void SetDefaults()
	{
		Item.DamageType = DamageClass.Ranged;
		Item.shoot = ModContent.ProjectileType<FlechetteProjectile>();
		Item.maxStack = Item.CommonMaxStack;
		Item.ammo = AmmoID.Bullet;
		Item.consumable = true;
		Item.shootSpeed = 5f;
		Item.damage = 4;
		Item.ArmorPenetration = 5;
		Item.knockBack = 1;
		Item.SetShopValues(ItemRarityColor.Blue1, Item.buyPrice(copper: 15));
	}

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.MusketBall, 50).AddRecipeGroup("PHMEvilMaterial").AddTile(TileID.Anvils).Register();
}