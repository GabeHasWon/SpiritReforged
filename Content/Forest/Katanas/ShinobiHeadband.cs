using SpiritReforged.Common;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;

namespace SpiritReforged.Content.Forest.Katanas;

[AutoloadEquip(EquipType.Face)]
public class ShinobiHeadband : ModItem, IFlagged
{
	public sealed class ShinobiHeadbandPlayer : ModPlayer
	{
		private int _hitCount;

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!Player.HasFlag<ShinobiHeadband>())
				return;

			DashSwordPlayer dashPlayer = Player.GetModPlayer<DashSwordPlayer>();
			if (SpiritSets.IsKatana[Player.HeldItem.type] && proj.whoAmI == Player.heldProj && !dashPlayer.Dashing && ++_hitCount >= 3)
			{
				_hitCount = 0;
				dashPlayer.internalCooldown = 0;

				SoundEngine.PlaySound(Katana.Swing with { Pitch = 0.6f });
				SoundEngine.PlaySound(SoundID.MaxMana with { PitchVariance = 0.2f });

				for (int i = 0; i < 4; i++)
					ParticleRenderers.OverPlayers.Add(new ImpactLinePrim(Main.rand.NextVector2FromRectangle(Player.Hitbox), -Vector2.UnitY, Color.PaleGoldenrod.Additive(), new Vector2(0.5f, 1f) * 0.5f, Main.rand.Next(10, 30), 0.97f, Player));
			}
		}
	}

	public override void SetDefaults()
	{
		Item.width = 30;
		Item.height = 34;
		Item.value = Item.sellPrice(gold: 1);
		Item.rare = ItemRarityID.Blue;
		Item.accessory = true;
	}
}