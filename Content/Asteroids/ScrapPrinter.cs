using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Visuals;
using Terraria.DataStructures;
using Terraria.GameContent.Drawing;
using TileHelper.Common;

namespace SpiritReforged.Content.Asteroids;

public class ScrapPrinter : ModTile, ILoadItem
{
	public override void SetStaticDefaults()
	{
		Main.tileFrameImportant[Type] = true;
		Main.tileNoAttach[Type] = true;
		Main.tileLavaDeath[Type] = true;

		TileID.Sets.HasOutlines[Type] = true;
		TileID.Sets.DisableSmartCursor[Type] = true;
		TileHelperSets.TileGlowmask[Type] = Helpers.RequestGlowmask(this);

		TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
		TileObjectData.newTile.Origin = new(1, 2);
		TileObjectData.newTile.CoordinateHeights = [16, 16, 18];
		TileObjectData.addTile(Type);

		DustType = -1;
		AddMapEntry(new Color(66, 76, 85), CreateMapEntryName());
	}

	public override void MouseOver(int i, int j)
	{
		Player player = Main.LocalPlayer;
		player.cursorItemIconEnabled = true;
		player.cursorItemIconID = this.AutoItemType();
		player.noThrow = 2;
	}

	public override bool RightClick(int i, int j) => base.RightClick(i, j);

	public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData)
	{
		if (TileObjectData.IsTopLeft(i, j))
		{
			IDrawScanlines.TileCoords.Add((i + 1, j + 1));
			Main.instance.TilesRenderer.AddSpecialPoint(i, j, TileDrawing.TileCounterType.CustomNonSolid);
		}
	}

	public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch)
	{
		if (IDrawScanlines.DrawingScanlines)
		{
			Vector2 position = new Vector2(i, j).ToWorldCoordinates(8, -1) - Main.screenPosition;
			DrawGlowEffect(position, Color.Goldenrod * 0.9f);
		}
		else
		{
			float time = (float)Main.timeForVisualEffects;
			float sine = 0.5f + EaseFunction.EaseSine.Ease(time / 180f) * 0.5f;

			Vector2 position = new Vector2(i, j).ToWorldCoordinates(0, 20 - (int)Math.Round(EaseFunction.EaseOutElastic().Ease(sine) * 4) * 2) - Main.screenPosition;
			Texture2D texture = TextureAssets.Tile[Type].Value;
			Rectangle source = new(0, 56, 26, 14);

			spriteBatch.Draw(TextureColorCache.ColorSolid(texture, Color.White), position + new Vector2(0, 2), source, Color.Black * 0.5f, 0, Vector2.Zero, 1, 0, 0);
			spriteBatch.Draw(texture, position, source, Lighting.GetColor((position + Main.screenPosition).ToTileCoordinates()), 0, Vector2.Zero, 1, 0, 0);

			if (Helpers.TryGetGlowmask(i, j, out Texture2D glowmask, out Color glowColor))
				spriteBatch.Draw(glowmask, position, source, glowColor.Additive(100), 0, Vector2.Zero, 1, 0, 0);

			if (sine < 0.05f && !Main.gamePaused && Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(position + Main.screenPosition + new Vector2(18, 14), DustID.YellowTorch, -Vector2.UnitY.RotatedByRandom(1f), newColor: Color.White.Additive());
				dust.noGravity = true;
				dust.noLightEmittence = true;
			}
		}
	}

	private static void DrawGlowEffect(Vector2 position, Color color)
	{
		(float left, float top, float right, float bottom) area = new(position.X - 20, position.Y - (24 + (int)(EaseFunction.EaseSine.Ease((float)Main.timeForVisualEffects / 80f) * 3)), position.X + 20, position.Y + 22);
		short[] indices = [0, 1, 2, 1, 3, 2];

		VertexPositionColorTexture[] vertices =
		[
			new(new Vector3(area.right, area.bottom, 0), Color.White, new Vector2(0, 0)),
			new(new Vector3(area.left, area.bottom, 0), Color.White, new Vector2(1, 0)),
			new(new Vector3(area.right, area.top, 0), Color.White, new Vector2(0, 1)),
			new(new Vector3(area.left, area.top, 0), Color.White, new Vector2(1, 1)),
		]; //Note that corner positions are reversed to flip the effect

		Matrix projection = Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
		Matrix view = (IDrawPixelated.DrawingPixelated || IDrawScanlines.DrawingScanlines) ? Matrix.Identity : Main.GameViewMatrix.TransformationMatrix;
		Effect effect = AssetLoader.LoadedShaders["ShadowFade"].Value;

		foreach (EffectPass pass in effect.CurrentTechnique.Passes)
		{
			effect.Parameters["baseShadowColor"].SetValue(color.ToVector4());
			effect.Parameters["adjustColor"].SetValue(color.ToVector4());
			effect.Parameters["noiseScroll"].SetValue(0);
			effect.Parameters["noiseStretch"].SetValue(0);
			effect.Parameters["uWorldViewProjection"].SetValue(view * projection);
			effect.Parameters["noiseTexture"].SetValue(AssetLoader.LoadedTextures["vnoise"].Value);
			pass.Apply();

			Main.instance.GraphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, 4, indices, 0, 2);
		}
	}
}