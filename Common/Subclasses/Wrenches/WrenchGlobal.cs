using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;

namespace SpiritReforged.Common.Subclasses.Wrenches;

public abstract class WrenchGlobal : GlobalProjectile
{
	public override bool InstancePerEntity => true;

	public int Duration { get; protected set; }
	public int FullDuration { get; private set; }

	public void SetDuration(int value) => FullDuration = Duration = value;

	public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => entity.sentry;

	public override void PostAI(Projectile projectile)
	{
		if (Duration > 0)
		{
			Duration--;
			ClientPassiveEffects(projectile, 0.5f);
		}
	}

	public override void PostDraw(Projectile projectile, Color lightColor)
	{
		if (Duration > 0)
			DrawDurationBar(projectile, Duration / (float)FullDuration);
	}

	public static void ClientPassiveEffects(Projectile sentry, float intensity = 1)
	{
		if (Main.rand.NextBool(10))
		{
			Vector2 position = sentry.BottomLeft + new Vector2(Main.rand.NextFloat(sentry.width), 0);
			Vector2 velocity = Vector2.UnitY * -(Main.rand.NextFloat(4) * intensity);

			ParticleRenderers.UnderProjectiles.Add(new ImpactLine(position, velocity, Color.PaleGoldenrod.Additive(100), new Vector2(0.5f, Math.Abs(velocity.Y) / 2), 30));
			ParticleRenderers.UnderProjectiles.Add(new ImpactLine(position, velocity, Color.White.Additive(), new Vector2(0.25f, Math.Abs(velocity.Y) / 4), 30));
		}
	}

	public static void DrawDurationBar(Projectile projectile, float progress)
	{
		Texture2D bar = Main.Assets.Request<Texture2D>("Images/HealthBar1").Value;
		Texture2D barBack = Main.Assets.Request<Texture2D>("Images/HealthBar2").Value;
		Texture2D grid = AssetLoader.LoadedTextures["GridPattern"].Value;

		float grabProgress = Main.LocalPlayer.GetModPlayer<WrenchPlayer>().scrapGrabTimer / (float)WrenchPlayer.SCRAP_GRAB_MAX;
		float rotation = grabProgress * 0.2f;

		Vector2 position = projectile.Bottom - Main.screenPosition + new Vector2(-(bar.Width / 2), 6 - grabProgress * 4);
		Main.EntitySpriteDraw(barBack, position, null, Color.White, rotation, Vector2.Zero, 1, 0);

		int width = (int)Math.Round(bar.Width * progress / 2f) * 2;
		Main.EntitySpriteDraw(bar, position, new Rectangle(0, 0, width, bar.Height), Color.Lerp(Color.Red, Color.Orange, progress).Additive(100), rotation, Vector2.Zero, 1, 0);

		int scroll = (int)Math.Round(Main.timeForVisualEffects * 0.3f / 2f) * 2;
		Main.EntitySpriteDraw(grid, position, new Rectangle(scroll % (grid.Width - 32), scroll % (grid.Height - 32), width, bar.Height), Color.Lerp(Color.OrangeRed, Color.Yellow, progress).Additive() * 0.4f, rotation, Vector2.Zero, 1, 0);
	}
}