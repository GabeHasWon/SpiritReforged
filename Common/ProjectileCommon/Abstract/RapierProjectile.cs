using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;

namespace SpiritReforged.Common.ProjectileCommon.Abstract;

public abstract class RapierProjectile : SwungProjectile
{
	public readonly record struct RapierConfiguration(EaseFunction Easing, int Reach, int Width, int SweetSpotScale, int ParryWindow) : IConfiguration;

	public static readonly SoundStyle DefaultSwing = new("SpiritReforged/Assets/SFX/Item/RapierSwing", 3)
	{
		PitchVariance = 0.15f
	};

	public static readonly SoundStyle SweetspotHit = new("SpiritReforged/Assets/SFX/NPCHit/SweetspotHit")
	{
		PitchVariance = 0.25f,
		Volume = 1.5f,
		Pitch = -0.25f
	};

	public static readonly SoundStyle HardHit = new("SpiritReforged/Assets/SFX/Projectile/Impact_Hard")
	{
		Pitch = -0.5f
	};

	public float FreeDodgeTime => Main.player[Projectile.owner].GetModPlayer<FreeDodgePlayer>().freeDodgeTime.ApplyTo(GetConfig<RapierConfiguration>().ParryWindow);

	protected bool hitSweetSpot;

	public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
	{
		if (InSweetSpot(target, GetConfig<RapierConfiguration>().SweetSpotScale))
		{
			SoundEngine.PlaySound(SoundID.NPCHit18 with { PitchVariance = 0.4f }, target.Center);
			SoundEngine.PlaySound(SweetspotHit, target.Center);
			SoundEngine.PlaySound(HardHit, target.Center);

			modifiers.SetCrit(); //Sweet spot crit
			hitSweetSpot = true;

			Vector2 direction = (-Projectile.velocity).RotatedBy(Main.rand.NextFromList(-1f, -0.5f, 0.5f, 1f));
			ParticleRenderers.OverPlayers.Add(new CartoonHit(GetEndPosition() + direction * 20, 17, Main.rand.NextFloat(0.75f, 1.75f), direction.ToRotation() - MathHelper.PiOver2 - MathHelper.PiOver4, direction * Main.rand.NextFloat(1, 2), Color.White));
		}
		else
		{
			modifiers.DisableCrit();
		}
	}

	public override bool PreDraw(ref Color lightColor)
	{
		float offset = Math.Max(30 * (0.5f - Progress * 2), -2);
		DrawHeld(lightColor, new Vector2(0, TextureAssets.Projectile[Type].Value.Height) + new Vector2(-offset, offset), Projectile.rotation);

		return false;
	}

	public override bool? CanDamage() => (Counter <= 5) ? null : false;

	#region helpers
	public bool InSweetSpot(NPC target, int scale)
	{
		float reach = GetConfig<RapierConfiguration>().Reach - scale;
		return Projectile.Center.DistanceSQ(target.Hitbox.ClosestPointInRect(Projectile.Center)) > reach * reach;
	}

	public void DrawStar(Color lightColor, float intensity, Color? outline = null)
	{
		Main.instance.LoadProjectile(ProjectileID.RainbowRodBullet);
		Texture2D texture = TextureAssets.Projectile[ProjectileID.RainbowRodBullet].Value;

		Vector2 position = GetEndPosition(0, GetRotation(out _, out _) - MathHelper.PiOver4) - Main.screenPosition;
		Color color = Projectile.GetAlpha(lightColor);
		float scale = 1f / texture.Width * GetConfig<RapierConfiguration>().SweetSpotScale * Projectile.scale * intensity * 2;

		Main.EntitySpriteDraw(texture, position, null, color.MultiplyRGB(outline ?? Color.SteelBlue).Additive() * intensity, 0, texture.Size() / 2, scale, default);
		Main.EntitySpriteDraw(texture, position, null, color.MultiplyRGB(Color.White).Additive() * intensity, 0, texture.Size() / 2, scale * 0.8f, default);
	}
	#endregion
}