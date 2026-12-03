using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Ocean.Items;

public class Broadside : ReloadableItem
{
	public class CannonnballPickup : ModItem
	{
		public override string Texture => ModContent.GetInstance<BlackCannonball>().Texture;

		public override void SetStaticDefaults() => ItemID.Sets.IsAPickup[Type] = true;

		public override void SetDefaults() => base.SetDefaults();

		public override bool CanPickup(Player player) => player.HeldItem.shoot == ModContent.ProjectileType<BlackCannonball>() && player.HeldItem.ModItem is ReloadableItem reloadable && reloadable.ReloadInfo.capacity < reloadable.Magazine.GetFullCapacity(player);

		public override bool OnPickup(Player player)
		{
			if (player.HeldItem.ModItem is ReloadableItem reloadable)
				reloadable.ReloadInfo.capacity++; //Restore one shot

			return false;
		}
	}

	public class BlackCannonball : ModProjectile
	{
		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.Size = new Vector2(12);
		}

		public override void AI()
		{
			Projectile.velocity.Y += 0.1f;
		}

		public override void OnKill(int timeLeft)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				Item.NewItem(Projectile.GetSource_Death(), Projectile.Center, ModContent.ItemType<CannonnballPickup>());
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Projectile.GetAlpha(lightColor), Projectile.rotation, texture.Size() / 2, Projectile.scale, 0);

			return false;
		}
	}

	public override IReloadable.MagazineInfo Magazine => new(3, Item.useTime * 3);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Rocket);

	public override void SetDefaults()
	{
		Item.DefaultToBow(30, 10, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = AmmoID.Bullet;
		Item.damage = 30;
		Item.shoot = ModContent.ProjectileType<BlackCannonball>();
	}

	public override void OnReload(Item item, Player player, IReloadable.ReloadContext context)
	{
		if (context == IReloadable.ReloadContext.Ended && ++ReloadInfo.capacity < Magazine.GetFullCapacity(player)) //Reload one shot at a time
			ReloadInfo.StartReload(player, item);
	}

	public override bool? UseItem(Player player)
	{
		return null;
	}

	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) => type = Item.shoot;

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(14, 22);

		if (ReloadInfo.IsReloading(player) && Item.TryGetGlobalItem(out ReloadableGlobalItem global)) //Draw reload visuals
		{
			float progress = 1f - global.reloadTime / (float)Magazine.GetReloadDuration(player);
			float rotation = drawData.rotation + EaseFunction.EaseCubicInOut.Ease(progress * 3f) * player.direction;

			if (progress > 0.8f)
				rotation = drawData.rotation + (1 - EaseFunction.EaseCubicIn.Ease((progress - 0.8f) / 0.2f)) * player.direction;
			else if (progress > 0.33f)
				rotation = drawData.rotation + 1 * player.direction;

			drawInfo.DrawDataCache.Add(GetDrawHeld(drawData with { rotation = rotation }, drawInfo.drawPlayer, origin, out float armRotation));

			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
			player.SetCompositeArmBack(true, progress > 0.5f ? Player.CompositeArmStretchAmount.Quarter : Player.CompositeArmStretchAmount.Full, armRotation);
		}
		else if (player.ItemAnimationActive) //Draw shoot visuals
		{
			drawInfo.DrawDataCache.Add(GetDrawHeld(drawData, drawInfo.drawPlayer, origin, out float armRotation, new Recoil(EaseFunction.EaseSine, 2, 0.4f)));
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
		}

		return false;
	}
}