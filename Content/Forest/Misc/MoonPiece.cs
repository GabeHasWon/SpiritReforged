using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Misc;

public class MoonPiece : ModItem
{
	public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 3) { NotActuallyAnimating = true });

	public override void SetDefaults()
	{
		Item.Size = new(24);
		Item.value = Item.sellPrice(gold: 1);
		Item.rare = ItemRarityID.Blue;
	}

	public override void Update(ref float gravity, ref float maxFallSpeed)
	{
		if (!Main.dedServ)
		{
			if (Main.rand.NextBool(15))
			{
				Dust dust = Dust.NewDustDirect(Item.position, Item.width, Item.height, DustID.SilverCoin);
				dust.noGravity = true;
				dust.velocity = -Vector2.UnitY;
				dust.noLightEmittence = true;
			}

			Lighting.AddLight(Item.Center, new Vector3(0.2f, 0.2f, 0.3f));
		}
	}

	public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
	{
		Rectangle source = GetSource(out Texture2D texture, out SpriteEffects effects);
		spriteBatch.Draw(texture, position, source, drawColor, 0, origin, scale, effects, 0);

		return false;
	}

	public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
	{
		Rectangle source = GetSource(out Texture2D texture, out SpriteEffects effects);
		var parameters = Item.GetDrawParams(lightColor, rotation);
		float _rotation = rotation;
		float _scale = scale;

		Graphics.DrawOutline((offset) =>
		spriteBatch.Draw(texture, parameters.Position + offset, source, Item.GetAlpha(Color.White).Additive() * 0.2f, _rotation, parameters.Origin, _scale, effects, 0));

		spriteBatch.Draw(texture, parameters.Position, source, Item.GetAlpha(Color.White), _rotation, parameters.Origin, _scale, effects, 0);

		return false;
	}

	private Rectangle GetSource(out Texture2D texture, out SpriteEffects effects)
	{
		texture = TextureAssets.Item[Type].Value;
		effects = SpriteEffects.None;
		int frame = 0;

		switch (Main.GetMoonPhase())
		{
			case MoonPhase.Full:
				frame = 0;
				break;

			case MoonPhase.ThreeQuartersAtLeft:
				frame = 1;
				break;

			case MoonPhase.HalfAtLeft:
				frame = 1;
				break;

			case MoonPhase.QuarterAtLeft:
				frame = 2;
				break;

			case MoonPhase.QuarterAtRight:
				frame = 2;
				effects |= SpriteEffects.FlipHorizontally;
				break;

			case MoonPhase.HalfAtRight:
				frame = 1;
				effects |= SpriteEffects.FlipHorizontally;
				break;

			case MoonPhase.ThreeQuartersAtRight:
				frame = 1;
				effects |= SpriteEffects.FlipHorizontally;
				break;
		}

		return texture.Frame(1, Main.itemAnimations[Type].FrameCount, 0, frame, 0, -2);
	}
}