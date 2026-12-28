using SpiritReforged.Common;
using SpiritReforged.Common.BuffCommon;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ModCompat;
using SpiritReforged.Common.NPCCommon;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Katanas.LightningSword;

[AutoloadBuff]
public class Vajra : ModItem, IDrawHeld
{
	public sealed class LightningVisualNPC : GlobalNPC
	{
		public static readonly Asset<Texture2D> Electricity = typeof(Vajra).Texture("VajraMark");

		public override void HitEffect(NPC npc, NPC.HitInfo hit)
		{
			const int zap_distance = 200;

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			int buffType = BuffAutoloader.GetAutoloadedBuffType<Vajra>();
			if (npc.HasBuff(buffType))
			{
				npc.RemoveBuff(buffType);

				foreach (NPC otherNPC in Main.ActiveNPCs)
				{
					if (otherNPC != npc && (otherNPC.CanBeChasedBy() || otherNPC.active && otherNPC.type == NPCID.TargetDummy) && otherNPC.DistanceSQ(npc.Center) < zap_distance * zap_distance)
					{
						Projectile.NewProjectile(npc.GetSource_OnHurt(null), npc.Center, Vector2.Zero, ModContent.ProjectileType<VajraLightning>(), 10, 2, -1, otherNPC.whoAmI);
						break;
					}
				}
			}
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(BuffAutoloader.GetAutoloadedBuffType<Vajra>()))
				return;

			Texture2D texture = Electricity.Value;
			Rectangle source = texture.Frame(1, 4, 0, (int)Main.timeForVisualEffects / 4 % 4);

			Graphics.DrawOutline((offset) =>
				spriteBatch.Draw(texture, npc.Center - screenPos + offset, source, npc.GetAlpha(Color.White).Additive() * 0.3f, 0, source.Size() / 2, 1, 0, 0));

			spriteBatch.Draw(texture, npc.Center - screenPos, source, npc.GetAlpha(Color.White), 0, source.Size() / 2, 1, 0, 0);
		}
	}

	public static readonly Asset<Texture2D> HeldTexture = typeof(Vajra).Texture("Vajra_Held");
	private float _swingArc;

	public override void SetStaticDefaults()
	{
		SpiritSets.IsSword[Type] = SpiritSets.IsKatana[Type] = true;
		MoRHelper.AddElement(Item, MoRHelper.Thunder, true);
	}

	public static readonly SoundStyle SpecialSwing = new("SpiritReforged/Assets/SFX/Item/VajraSwing", 3)
	{
		Volume = 0.35f,
	};

	public static readonly SoundStyle Dash = new("SpiritReforged/Assets/SFX/Item/VajraDash")
	{
		Pitch = -0.1f,
		Volume = 0.65f,
	};

	public override void SetDefaults()
	{
		Item.DefaultToSpear(ModContent.ProjectileType<VajraSwing>(), 1, 40);
		Item.SetShopValues(ItemRarityColor.Orange3, Item.sellPrice(gold: 1));
		Item.damage = 22;
		Item.crit = 4;
		Item.knockBack = 5.5f;
		Item.autoReuse = false;
		Item.channel = true;
		Item.UseSound = Katana.Swing;
		MoRHelper.SetSlashBonus(Item);
	}

	public override void HoldItem(Player player)
	{
		if (!player.ItemAnimationActive)
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, -1.1f * player.direction);
	}

	public override bool AltFunctionUse(Player player) => player.GetModPlayer<DashSwordPlayer>().HasDashCharge;

	public override bool MeleePrefix() => true;

	public override bool? UseItem(Player player)
	{ 
		if (player.altFunctionUse == 2)
			SoundEngine.PlaySound(Dash, player.Center);
		else
			SoundEngine.PlaySound(SpecialSwing, player.Center);
		return true;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		_swingArc = (_swingArc == 0) ? Main.rand.NextFromList(-5, 5) : 0;
		SwungProjectile.Spawn(position, velocity, type, damage, knockback, player, _swingArc, source, player.altFunctionUse - 1);

		return false;
	}

	public override void AddRecipes() { }

	void IDrawHeld.DrawHeld(ref PlayerDrawSet drawinfo)
	{
		if (!drawinfo.drawPlayer.ItemAnimationActive)
			IDrawHeld.DrawSwordHeld(ref drawinfo, HeldTexture.Value);
	}
}