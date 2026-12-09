using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Misc;

public class Bazooka : ModItem
{
	public override void SetDefaults()
	{
		Item.DefaultToBow(50, 4, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = AmmoID.Rocket;
		Item.shoot = ProjectileID.RocketI;
		Item.damage = 25;
		Item.knockBack = 2;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		for (int i = 0; i < 10; i++)
			Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8, 8), DustID.Torch, velocity * 0.1f).noGravity = true;

		for (int i = 0; i < 3; i++)
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(position + Main.rand.NextVector2Circular(8, 8), Vector2.Normalize(velocity), Color.Lerp(Color.Black, Color.Gray, Main.rand.NextFloat()) * 0.5f, 60));

		return true;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(34, 22);

		drawInfo.DrawDataCache.Add(ReloadableItem.GetDrawHeld(drawData, drawInfo.drawPlayer, origin, out float armRotation, new ReloadableItem.Recoil(EaseFunction.CompoundEase([EaseFunction.EaseCubicOut, EaseFunction.EaseSine]), 3, 1.2f)));
		player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation + 0.5f * player.direction);

		return false;
	}
}