using SpiritReforged.Common.ItemCommon;

namespace SpiritReforged.Content.Forest.Misc;

public class BlastPlating : ModItem, IFlagged
{
	public class BlastProtectionPlayer : ModPlayer
	{
		public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers) => base.ModifyHitByProjectile(proj, ref modifiers);

		public override void OnHitByProjectile(Projectile proj, Player.HurtInfo hurtInfo) => base.OnHitByProjectile(proj, hurtInfo);
	}

	public override void SetDefaults()
	{
		Item.DefaultToAccessory();
		Item.rare = ItemRarityID.Orange;
	}
}