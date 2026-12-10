using SpiritReforged.Common;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using SpiritReforged.Content.Underground.Items;
using Terraria.Audio;
using static SpiritReforged.Content.Forest.Ammo.GasGrenade;

namespace SpiritReforged.Content.Forest.Ammo;

public class Firecracker : ModItem
{
	public class FirecrackerProjectile : BombProjectile
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<Firecracker>().DisplayName;

		public override string Texture => ModContent.GetInstance<Firecracker>().Texture;

		public override void SetDefaults()
		{
			base.SetDefaults();
			SetDamage(150);

			Projectile.Size = new Vector2(8);
			area = 3;
		}

		public override void OnKill(int timeLeft)
		{
			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);

			for (int i = 0; i < 3; i++)
			{
				Vector2 direction = Main.rand.NextVector2CircularEdge(1, 1);
				ParticleRenderers.OverPlayers.Add(new Pepperbox.PepperboxFlash(Projectile.Center + direction * Main.rand.NextFloat(10), direction, 1, 10));
			}

			for (int i = 0; i < area * 2; i++)
			{
				float magnitude = Main.rand.NextFloat();

				var color = Color.OrangeRed.Additive();
				var velocity = Main.rand.NextVector2Unit() * magnitude * 10f;
				float scale = (1f - magnitude) * 0.08f * area;

				ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center + velocity * 10, velocity, color, scale, 10, 3));
				ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Projectile.Center + velocity * 10, velocity, Color.White.Additive(), scale * .5f, 10, 3));

				Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Unit() * Main.rand.NextFloat(16f * area), DustID.Torch, Scale: Main.rand.NextFloat() + 0.5f);
				d.noGravity = true;
			}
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
		Item.shoot = ModContent.ProjectileType<FirecrackerProjectile>();
		Item.ammo = ItemID.Grenade;
		Item.shootSpeed = 5f;
		Item.damage = 15;
		Item.knockBack = 2;
		Item.value = Item.buyPrice(copper: 15);
	}
}