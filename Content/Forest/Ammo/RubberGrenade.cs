using SpiritReforged.Common;
using SpiritReforged.Common.ProjectileCommon;
using Terraria.Audio;

namespace SpiritReforged.Content.Forest.Ammo;

public class RubberGrenade : ModItem
{
	public class RubberGrenadeProjectile : ModProjectile
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<RubberGrenade>().DisplayName;

		public override string Texture => ModContent.GetInstance<RubberGrenade>().Texture;

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.timeLeft = 240;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 2;
			Projectile.Size = new(4);
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			Projectile.rotation += Projectile.velocity.X / 10f;
			Projectile.velocity.Y += 0.2f;

			if (Projectile.timeLeft <= 60)
				Projectile.Opacity -= 1 / 60f;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.Bounce(oldVelocity, 0.7f);
			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SoundEngine.PlaySound(SoundID.Item10, target.Center);

			for (int i = 0; i < 5; i++)
				Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.t_Slime, newColor: Color.Blue * 0.5f);

			Projectile.Bounce(Projectile.velocity);
			Projectile.velocity *= Main.rand.NextFloat(0.1f, 0.3f);
			Projectile.velocity.Y -= Main.rand.NextFloat(4f, 6f);
			Projectile.timeLeft = 60;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Vector2 finalPosition = Projectile.Center - Main.screenPosition;

			Main.EntitySpriteDraw(texture, finalPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);
			return false;
		}
	}

	public override void SetStaticDefaults() => SpiritSets.Grenade[Type] = true;

	public override void SetDefaults()
	{
		Item.CloneDefaults(ItemID.Grenade);
		Item.shoot = ModContent.ProjectileType<RubberGrenadeProjectile>();
		Item.ammo = ItemID.Grenade;
		Item.shootSpeed = 7.5f;
		Item.damage = 15;
		Item.knockBack = 2;
		Item.value = Item.buyPrice(copper: 15);
	}
}