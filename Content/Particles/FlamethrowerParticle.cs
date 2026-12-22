using Microsoft.Xna.Framework.Graphics;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using Terraria.Graphics.Renderers;
using static Terraria.GameContent.Animations.IL_Actions.NPCs;

namespace SpiritReforged.Content.Particles;
public class FlamethrowerParticle : Particle, IDrawPixelated
{
	const int FRAME_COUNT = 4;

	private readonly int _frame;
	private Entity owner;
	public FlamethrowerParticle(Vector2 position, Vector2 velocity, Color BaseColor, float scale, int maxTime, Entity Owner = null)
	{
		Position = position;
		Velocity = velocity;
		Rotation = Main.rand.NextFloat(6.28f);
		Scale = scale;
		MaxTime = maxTime;
		Color = BaseColor;

		_frame = Main.rand.Next(FRAME_COUNT);

		owner = Owner;
	}

	public override void Update(ref ParticleRendererSettings settings)
	{
		base.Update(ref settings);

		Velocity *= 0.97f;
		Velocity.Y -= 0.05f;
		Rotation += Velocity.Length() * 0.05f;

		Lighting.AddLight(Position, Color.ToVector3() * (1f - Progress));

		if (owner is not null)
		{
			if (Progress < 0.66f)
			{
				float lerp = Progress / 0.66f;
				Position += owner.velocity * (1 - lerp) * 0.1f;
			}
		}
	}

	public override void Draw(ref ParticleRendererSettings settings, SpriteBatch spriteBatch)
	{
		var bloom = AssetLoader.LoadedTextures["BloomNonPremult"].Value;

		float progress = Progress;
		/*float fadeOut = 1f;

		if (progress < 0.1f)
			fadeOut = progress / 0.1f;

		if (progress > 0.5f)
			fadeOut = 1f - (progress - 0.5f) / 0.5f;*/

		spriteBatch.End(); //BATCH ME
		spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, Main.DefaultSamplerState, default, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix); //BATCH ME

		spriteBatch.Draw(bloom, Position - Main.screenPosition, null, Color.Black * 0.1f * progress, 0f, bloom.Size() / 2, 0.2f + Scale * 5f, 0, 0); //BATCH ME

		spriteBatch.End(); //BATCH ME
		spriteBatch.BeginDefault(); //BATCH ME 

	}

	public void DrawPixelated(SpriteBatch spriteBatch)
	{
		var additiveFrame = Texture.Frame(2, FRAME_COUNT, 0, _frame);
		//var nonPremultFrame = Texture.Frame(2, FRAME_COUNT, 1, _frame);

		Vector2 position = Position - Main.screenPosition;
		IDrawPixelated.PixelateDrawPosition(ref position);

		float progress = Progress;
		float fadeOut = 1f;

		if (progress < 0.25f)
			fadeOut = progress / 0.25f;

		if (progress > 0.5f)
			fadeOut = 1f - (progress - 0.5f) / 0.5f;

		spriteBatch.Draw(Texture, position, additiveFrame, new Color(Color.R - 155, Color.G - 155, Color.B - 155).Additive() * 0.1f, Rotation + MathHelper.PiOver2, additiveFrame.Size() / 2, Scale * 3f * fadeOut, SpriteEffects.None, 0);

		spriteBatch.Draw(Texture, position, additiveFrame, Color.Additive(), Rotation + MathHelper.PiOver2, additiveFrame.Size() / 2, Scale * fadeOut, SpriteEffects.None, 0);

		spriteBatch.Draw(Texture, position, additiveFrame, Color.Lerp(Color, Color.White, 0.5f).Additive() * 0.85f, Rotation + MathHelper.PiOver2, additiveFrame.Size() / 2, Scale * 0.5f * fadeOut, SpriteEffects.None, 0);
	}
}
