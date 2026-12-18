using SpiritReforged.Common.DebuffOverhaul;
using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Multiplayer;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Glyphs.Rot;
using SpiritReforged.Content.Particles;
using static SpiritReforged.Common.DebuffOverhaul.BuffExtension;
using static SpiritReforged.Common.DebuffOverhaul.DoTExtension;
using Terraria.Audio;
using Terraria.DataStructures;
using SpiritReforged.Content.Particles.Basic;

namespace SpiritReforged.Content.Jungle.Ammo;

public class SlagDebuff : ModBuff
{
	public class SlagExtension : DoTExtension
	{
		public override BuffSettings Settings => new(/*0.06f, 500, true,*/ Category.Poison);

		public override void PostDrawHealthBar(SpriteBatch spriteBatch, NPC npc, HealthBarHook.Options options)
		{
			float progress = (float)npc.life / npc.lifeMax;
			float fadeout = MathHelper.Min(BuffTime / 30f, 1);
			float lightness = options.Lightness;
			float sine = EaseFunction.EaseSine.Ease((float)Main.timeForVisualEffects / 30f);

			Texture2D front = TextureAssets.Hb1.Value;
			Rectangle bounds = new(0, 0, (int)(front.Width * progress), front.Height);
			Color color = Color.Purple;

			HealthBarHook.DrawSimpleBar(spriteBatch, front, options.Position, bounds, options.Scale, color * fadeout * lightness);

			Vector2 endPosition = options.Position + new Vector2(front.Width * progress, front.Height / 2) * options.Scale;
			Texture2D icon = ModContent.Request<Texture2D>("SpiritReforged/Content/Jungle/Ammo/SlagDebuffIcon").Value;

			spriteBatch.Draw(icon, endPosition, null, color * fadeout * lightness * 2, sine * 0.1f, icon.Size() / 2, Math.Min(progress * 10, options.Scale) + sine * 0.1f, default, 0);

			if ((int)Main.timeForVisualEffects % 18 == 0 && fadeout == 1)
				ParticleRenderers.OverHealthBars.Add(new BubbleParticle(40, color * lightness, npc)
				{
					LocalPosition = endPosition + Main.screenPosition - npc.Center,
					Scale = new Vector2(0.8f) * options.Scale,
					AccelerationPerFrame = new(Main.rand.NextFloat(-0.01f, 0.01f), -0.02f)
				});
		}
	}

	public sealed class SlagNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public int stacks;

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			int buffType = ModContent.BuffType<SlagDebuff>();
			if (npc.HasBuff(buffType))
			{
				float intensity = stacks / (float)MAX_STACKS;
				drawColor = Color.Lerp(drawColor, Color.Lerp(drawColor, Color.Purple, (float)Math.Abs(Math.Sin(Main.GlobalTimeWrappedHourly * 2f))), intensity);
			}
		}

		public override void UpdateLifeRegen(NPC npc, ref int damage)
		{
			if (npc.HasBuff<SlagDebuff>())
			{
				npc.lifeRegen -= 25 * stacks;
			}
			else
			{
				stacks = 0;
			}
		}
	}

	public const int STACK_TIME = 150;
	public const int MAX_STACKS = 10;

	public override void SetStaticDefaults()
	{
		Main.buffNoSave[Type] = true;
		Main.debuff[Type] = true;
		BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;

		BuffHandler.Register(ModContent.GetInstance<SlagExtension>(), ModContent.BuffType<SlagDebuff>());
	}

	public override bool ReApply(NPC npc, int time, int buffIndex)
	{
		npc.buffTime[buffIndex] = STACK_TIME;

		if (npc.TryGetGlobalNPC(out SlagNPC gNPC))
			gNPC.stacks = Math.Min(gNPC.stacks + 1, MAX_STACKS);

		return true;
	}

	public override void Update(NPC npc, ref int buffIndex) => UpdateSlag(npc, npc.TryGetGlobalNPC(out SlagNPC gNPC) ? MathHelper.Lerp(0.1f, 0.5f, (float)gNPC.stacks / MAX_STACKS) : 0);

	private static void UpdateSlag(Entity entity, float intensity)
	{
		if (Main.dedServ || Main.rand.NextFloat() > intensity)
			return;

		Vector2 position = Main.rand.NextVector2FromRectangle(entity.Hitbox);

		ParticleRenderers.UnderNPCs.Add(new CompositeSmoke(position, -Vector2.UnitY * Main.rand.NextFloat(1.5f), Color.Purple * 0.4f, 60, new(false, false, 0), SmokeUpdate)
		{
			Variant = CompositeSmoke.SmallVariant
		}.AttachTo(entity));

		if (Main.rand.NextBool(3))
		{
			ParticleRenderers.UnderNPCs.Add(new CompositeSmoke(position, -Vector2.UnitY * Main.rand.NextFloat(1.5f), new Color(221, 58, 218) * 0.2f, 30, new(false, false, 0), SmokeUpdate)
			{
				Variant = CompositeSmoke.SmallVariant
			}
			.AttachTo(entity));
		}

		Dust.NewDustPerfect(position, DustID.Venom, -Vector2.UnitY * 3f, 160, default, Main.rand.NextFloat(4f)).noGravity = true;

		static void SmokeUpdate(Particle p)
		{
			p.Velocity.Y -= 0.02f;
			p.Velocity.X *= 0.95f;
		}
	}
}