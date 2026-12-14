using SpiritReforged.Common.TileCommon;
using SpiritReforged.Common.Visuals.RenderTargets;
using Terraria.Graphics.Renderers;

namespace SpiritReforged.Common.Visuals;

[Autoload(Side = ModSide.Client)]
public interface IDrawScanlines
{
	public sealed class ScanlineDrawLoader : ILoadable
	{
		public static readonly EasyTarget ScanlineTarget = new(new Vector2(0.5f));
		public static Texture2D ScanlineTexture { get; private set; }

		// Reusable collection to avoid allocation & resize allocation while drawing
		private static readonly List<IDrawScanlines> _elements = new(20);

		void ILoadable.Load(Mod mod)
		{
			TargetSetup.DrawIntoRendertargets += SetupScanlineTarget;
			On_Main.DoDraw_Tiles_NonSolid += On_Main_DoDraw_Tiles_NonSolid;
			TileEvents.AddPreDrawAction(false, TileCoords.Clear);

			if (!Main.dedServ) //Create textures
				Main.QueueMainThreadAction(() =>
				{
					Texture2D texture = new(Main.instance.GraphicsDevice, 1, 2);
					texture.SetData([Color.White, new Color(180, 180, 180, 255)]);

					ScanlineTexture = texture;
				});
		}

		void ILoadable.Unload() { }

		private static void SetupScanlineTarget()
		{
			const float scanline_scale = 1f;

			SpriteBatch spriteBatch = Main.spriteBatch;
			GraphicsDevice graphics = Main.graphics.GraphicsDevice;

			_elements.Clear(); //Setup queue

			foreach (Item item in Main.ActiveItems)
			{
				if (item.ModItem is IDrawScanlines iDrawScanlines)
					_elements.Add(iDrawScanlines);
			}

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.ModProjectile is IDrawScanlines iDrawScanlines)
					_elements.Add(iDrawScanlines);
			}

			foreach (ParticleRenderer renderer in ParticleRenderers.Renderers)
			{
				foreach (IParticle particle in renderer.Particles)
				{
					if (particle is IDrawScanlines iDrawScanlines)
						_elements.Add(iDrawScanlines);
				}
			}

			if (_elements.Count > 0 || TileCoords.Count > 0) //Avoid restarting the spritebatch if there is nothing in queue
			{
				graphics.SetRenderTarget(ScanlineTarget.Value);
				graphics.Clear(Color.Transparent);
				spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null);

				graphics.BlendState = BlendState.AlphaBlend; //Required for prims
				DrawingScanlines = true;

				foreach (IDrawScanlines iDrawScanlines in _elements)
					iDrawScanlines.DrawScanlines(spriteBatch);

				foreach ((int i, int j) in TileCoords)
					TileLoader.SpecialDraw(Framing.GetTileSafely(i, j).TileType, i, j, Main.spriteBatch); //Special tile drawing

				spriteBatch.End();
				spriteBatch.Begin(SpriteSortMode.Deferred, MultiplyBlend, SamplerState.PointWrap, DepthStencilState.None, Main.Rasterizer, null);

				graphics.BlendState = MultiplyBlend; //Required for prims
				spriteBatch.Draw(ScanlineTexture, new Vector2((float)Main.timeForVisualEffects / 20f % (scanline_scale * ScanlineTexture.Height)), new Rectangle(0, 0, ScanlineTarget.Value.Width, ScanlineTarget.Value.Height), Color.White, 0, Vector2.Zero, scanline_scale, 0, 0);

				DrawingScanlines = false;
				//TileCoords.Clear();

				spriteBatch.End();

				graphics.SetRenderTarget(null);
				//graphics.Clear(Color.Transparent);
			}
		}

		private static void On_Main_DoDraw_Tiles_NonSolid(On_Main.orig_DoDraw_Tiles_NonSolid orig, Main self)
		{
			if (ScanlineTarget.Value != null)
			{
				Vector2 offset = Main.screenPosition;

				offset.X %= 2;
				offset.Y %= 2;

				Main.spriteBatch.Draw(ScanlineTarget.Value, -offset, null, Color.White, 0, Vector2.Zero, 2, 0, 0);
			}

			orig(self);
		}
	}

	public static readonly BlendState MultiplyBlend = new()
	{
		ColorSourceBlend = Blend.DestinationColor,
		ColorDestinationBlend = Blend.Zero,
		AlphaSourceBlend = Blend.DestinationAlpha,
		AlphaDestinationBlend = Blend.Zero
	};

	/// <summary> Whether scanline effects are currently being drawn via <see cref="DrawScanlines"/>. </summary>
	public static bool DrawingScanlines { get; private set; }

	public static readonly HashSet<(int i, int j)> TileCoords = []; //TODO: Make a dedicated system

	public void DrawScanlines(SpriteBatch spriteBatch);

	public static void PixelateDrawPosition(ref Vector2 position)
	{
		position += Main.screenPosition;
		position /= 2f;
		position.X -= (int)Main.screenPosition.X / 2;
		position.Y -= (int)Main.screenPosition.Y / 2;
	}
}