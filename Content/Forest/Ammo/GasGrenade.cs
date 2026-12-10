using SpiritReforged.Common;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using SpiritReforged.Content.Underground.Items;
using Terraria.Audio;
using Terraria.GameContent.Drawing;

namespace SpiritReforged.Content.Forest.Ammo;

public class GasGrenade : ModItem
{
	public class GasGrenadeProjectile : BombProjectile
	{
		public override LocalizedText DisplayName => ModContent.GetInstance<GasGrenade>().DisplayName;

		public override string Texture => ModContent.GetInstance<GasGrenade>().Texture;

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

			for (int i = 0; i < 1; i++)
			{
				Vector2 direction = Main.rand.NextVector2CircularEdge(1, 1);
				ParticleOrchestrator.SpawnParticlesDirect(ParticleOrchestraType.GasTrap, new() { PositionInWorld = Projectile.Center, MovementVector = direction });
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
		Item.shoot = ModContent.ProjectileType<GasGrenadeProjectile>();
		Item.ammo = ItemID.Grenade;
		Item.shootSpeed = 5f;
		Item.damage = 15;
		Item.knockBack = 2;
		Item.value = Item.buyPrice(copper: 15);
	}
}