using SpiritReforged.Common.MathHelpers;
using SpiritReforged.Content.Glyphs;

namespace SpiritReforged.Common.ProjectileCommon;

internal static class ProjectileExtensions
{
	public static Rectangle DrawFrame(this Projectile projectile)
	{
		Texture2D texture = TextureAssets.Projectile[projectile.type].Value;
		return new Rectangle(0, projectile.frame * texture.Height / Main.projFrames[projectile.type], texture.Width, texture.Height / Main.projFrames[projectile.type]);
	}

	public static void Bounce(this Projectile projectile, Vector2 oldVelocity, float VelocityKeptRatio = 1f)
	{
		if (projectile.velocity == oldVelocity) //Diminish velocity if otherwise unchanged
		{
			if (Math.Abs(projectile.velocity.X) > Math.Abs(projectile.velocity.Y))
				projectile.velocity.X *= 0.5f;
			else if (Math.Abs(projectile.velocity.Y) > Math.Abs(projectile.velocity.X))
				projectile.velocity.Y *= 0.5f;
		}

		float x = (projectile.velocity.X == oldVelocity.X) ? projectile.velocity.X : -oldVelocity.X * VelocityKeptRatio;
		float y = (projectile.velocity.Y == oldVelocity.Y) ? projectile.velocity.Y : -oldVelocity.Y * VelocityKeptRatio;

		projectile.velocity = new Vector2(x, y);
	}

	/// <summary> Attempt to bounce off of shimmer when in contact. Use this for projectiles with AI styles of 0. </summary>
	public static void TryShimmerBounce(this Projectile projectile)
	{
		if (projectile.shimmerWet && projectile.wetCount == 0)
		{
			projectile.velocity.Y = -projectile.velocity.Y;

			projectile.wetCount = 10;
			projectile.shimmerWet = false;
			projectile.wet = false;
		}
	}

	/// <summary> Helps <paramref name="projectile"/> surface through full solid and platform tiles. </summary>
	/// <param name="maxPixels"> The maximum number of pixels this projectile can move through before failure. </param>
	public static bool Surface(this Projectile projectile, int maxPixels = 40)
	{
		int surfaceDuration = 0;
		while (CollisionChecks.Tiles(projectile.Hitbox, CollisionChecks.SolidOrPlatform))
		{
			projectile.position.Y--; //Move up out of solid tiles

			if (Invalid())
				return false;
		}

		surfaceDuration = 0;
		while (!CollisionChecks.Tiles(projectile.Hitbox with { Y = projectile.Hitbox.Y + 1 }, CollisionChecks.SolidOrPlatform))
		{
			projectile.position.Y++; //Move down onto solid tiles

			if (Invalid())
				return false;
		}

		return true;

		bool Invalid() => ++surfaceDuration > maxPixels;
	}

	public static void PlotTileCut(this Projectile projectile, float distance, float width)
	{
		var owner = Main.player[projectile.owner];

		DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
		var cut = new Utils.TileActionAttempt(DelegateMethods.CutTiles);
		var endPoint = owner.MountedCenter + owner.DirectionTo(projectile.Center) * distance;

		Utils.PlotTileLine(owner.MountedCenter, endPoint, width, cut);

		//Additional line plotted between the projectile's current and last position, to catch instances where it moves super fast
		var startCenter = Vector2.Lerp(projectile.position, owner.MountedCenter, 0.5f);
		var oldCenter = Vector2.Lerp(projectile.oldPosition, owner.MountedCenter, 0.5f);

		Utils.PlotTileLine(startCenter, oldCenter, width, cut);
	}

	/// <summary> Draws the projectile similar to how vanilla would by default. </summary>
	/// <param name="proj">The projectile to draw.</param>
	/// <param name="batch">The batch to draw from. If null, this method will use <see cref="Main"/>'s EntitySpriteDraw instead of <see cref="SpriteBatch"/>'s Draw.</param>
	/// <param name="rot">The projectile's rotation. If null, uses the projectile's rotation.</param>
	/// <param name="effect">The sprite effect. If null, will use <see cref="Projectile.spriteDirection"/> to get the appropriate effect.</param>
	/// <param name="drawColor">The draw color. If null, will use <see cref="Lighting.GetColor(int, int)"/> at the projectile's center.</param>
	/// <param name="origin">The draw origin. If null, will use the half-size of the projectile's current frame size.</param>
	public static void QuickDraw(this Projectile proj, SpriteBatch batch = null, float? rot = null, SpriteEffects? effect = null, Color? drawColor = null, Vector2? origin = null)
	{
		Texture2D tex = TextureAssets.Projectile[proj.type].Value;
		Color color = proj.GetAlpha(drawColor ?? Lighting.GetColor((int)proj.Center.X / 16, (int)proj.Center.Y / 16));

		if (drawColor != null)
			color.A = (byte)(drawColor.Value.A * proj.Opacity);

		effect ??= proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

		if (batch == null)
			Main.EntitySpriteDraw(tex, proj.Center - Main.screenPosition + Vector2.UnitY * proj.gfxOffY, proj.DrawFrame(), color, rot ?? proj.rotation,
				origin ?? proj.DrawFrame().Size() / 2, proj.scale, effect ?? (proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None), 0);
		else
			batch.Draw(tex, proj.Center - Main.screenPosition + Vector2.UnitY * proj.gfxOffY, proj.DrawFrame(), color, rot ?? proj.rotation,
				origin ?? proj.DrawFrame().Size() / 2, proj.scale, effect ?? (proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None), 0);
	}

	/// <summary>
	/// Draws the projectile similar to how vanilla would by default.
	/// </summary>
	/// <param name="proj">The projectile to draw.</param>
	/// <param name="batch">The batch to draw from. If null, this method will use <see cref="Main"/>'s EntitySpriteDraw instead of <see cref="SpriteBatch"/>'s Draw.</param>
	/// <param name="baseOpacity">The base opacity of the drawn sprite, which is used to multiply by the fadeout of the trail.</param>
	/// <param name="rotation">The projectile's rotation. If null, uses the projectile's rotation.</param>
	/// <param name="effect">The sprite effect. If null, will use <see cref="Projectile.spriteDirection"/> to get the appropriate effect.</param>
	/// <param name="drawColor">The draw color. If null, will use <see cref="Lighting.GetColor(int, int)"/> at the projectile's center.</param>
	/// <param name="drawOrigin">The draw origin. If null, will use the half-size of the projectile's current frame size.</param>
	public static void QuickDrawTrail(this Projectile proj, SpriteBatch batch = null, float baseOpacity = 0.5f, float? rotation = null, 
		SpriteEffects? effect = null, Color? drawColor = null, Vector2? drawOrigin = null)
	{
		Texture2D tex = TextureAssets.Projectile[proj.type].Value;
		Color color = proj.GetAlpha(drawColor ?? Lighting.GetColor((int)proj.Center.X / 16, (int)proj.Center.Y / 16));
		if (drawColor != null)
			color.A = drawColor.Value.A;

		effect ??= proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

		for (int i = 0; i < ProjectileID.Sets.TrailCacheLength[proj.type]; i++)
		{
			float opacityMod = (ProjectileID.Sets.TrailCacheLength[proj.type] - i) / (float)ProjectileID.Sets.TrailCacheLength[proj.type];
			opacityMod *= baseOpacity;
			Vector2 drawPosition = proj.oldPos[i] + proj.Size / 2 - Main.screenPosition + Vector2.UnitY * proj.gfxOffY;

			if (batch == null)
				Main.EntitySpriteDraw(tex, drawPosition, proj.DrawFrame(), color * opacityMod,
					rotation ?? proj.oldRot[i], drawOrigin ?? proj.DrawFrame().Size() / 2, proj.scale,
					effect ?? (proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None), 0);
			else
				batch.Draw(tex, drawPosition, proj.DrawFrame(), color * opacityMod,
					rotation ?? proj.oldRot[i], drawOrigin ?? proj.DrawFrame().Size() / 2, proj.scale,
					effect ?? (proj.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None), 0);
		}
	}

	public static void SetTrail(this Projectile projectile, int trailLength, int trailingMode = 0)
	{
		ProjectileID.Sets.TrailingMode[projectile.type] = trailingMode;
		ProjectileID.Sets.TrailCacheLength[projectile.type] = trailLength;
	}

	/// <summary>
	/// Adjusts the projectile's frame using a given framerate, and within a given range if specified
	/// </summary>
	/// <param name="projectile">The projectile to draw.</param>
	/// <param name="framespersecond">The amount of frames to cycle through each second.</param>
	/// <param name="loopFrame">The frame to loop to after reaching the maximum frame count. Defaults to zero.</param>
	/// <param name="maxFrame">The frame to loop the animation upon reaching. If null, will use <see cref="Main.projFrames"/> to get the default maximum frame count.</param>
	public static void UpdateFrame(this Projectile projectile, int framespersecond, int loopFrame = 0, int? maxFrame = null)
	{
		if (framespersecond == 0)
			return;

		if (++projectile.frameCounter > 60 / framespersecond)
		{
			projectile.frameCounter = 0;
			projectile.frame++;

			maxFrame ??= Main.projFrames[projectile.type];
			if (projectile.frame >= maxFrame)
				projectile.frame = loopFrame;
		}
	}

	public static void UpdateFrame(this Projectile projectile, byte ticksPerFrame)
	{
		if (++projectile.frameCounter >= ticksPerFrame)
		{
			projectile.frameCounter = 0;
			projectile.frame = ++projectile.frame % Main.projFrames[projectile.type];
		}
	}

	public static bool BelongsToPlayer(this Projectile p) => !(p.npcProj || p.owner == 255 || p.trap);

	public static GlyphItem.GlyphType GetGlyph(this Projectile projectile) => projectile.TryGetGlobalProjectile(out GlyphGlobalProjectile glyphProjectile) ? glyphProjectile.glyph : default;
}