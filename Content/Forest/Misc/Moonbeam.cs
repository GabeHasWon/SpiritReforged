using SpiritReforged.Common.Easing;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.PrimitiveShape;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Common.Visuals.Glowmasks;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.Misc;

[AutoloadGlowmask("255,255,255")]
public class Moonbeam : ModItem
{
	public class MoonBurn : ModBuff
	{
		public override string Texture => "Terraria/Images/Buff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			npc.lifeRegen = Math.Min(npc.lifeRegen - 6, -6);
			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, Main.rand.NextFromList(DustID.SilverFlame, DustID.Frost));
				dust.noGravity = true;
				dust.noLightEmittence = true;
			}
		}
	}

	public class MoonbeamSwing : SwungProjectile, IDrawPixelated
	{
		public override string Texture => ModContent.GetInstance<Moonbeam>().Texture;

		public override LocalizedText DisplayName => ModContent.GetInstance<Moonbeam>().DisplayName;

		public static float GetAngle => ((float)(Main.time / Main.nightLength) - 0.5f) * 0.25f;

		private Vector2 _tracePosition;

		public override IConfiguration SetConfiguration()
		{
			Projectile.localNPCHitCooldown = 20;
			PauseUseAnimation = true;

			return new BasicConfiguration(new PolynomialEase(static (x) => Math.Min(x * 3, 1)), 30, 10);
		}

		public override void AI()
		{
			base.AI();
			Player owner = Main.player[Projectile.owner];

			if (owner.channel) //Freeze everything
				owner.itemTime = owner.itemAnimation = Projectile.timeLeft = 2;

			if (Counter > SwingTime)
				Counter = (int)SwingTime;

			float angle = GetAngle;
			Vector2 mousePosition = PlayerMouseHandler.GetMouse(Projectile.owner);

			if (Counter == SwingTime - 30)
			{
				SoundEngine.PlaySound(SoundID.Item160 with { Pitch = 1f, Volume = 0.1f });
				SoundEngine.PlaySound(SoundID.DD2_DarkMageCastHeal);

				ParticleRenderers.UnderSolids.Add(new SmokeCloud(_tracePosition + Main.rand.NextVector2Circular(10, 10), Vector2.UnitY.RotatedBy(angle) * -Main.rand.NextFloat(0.1f, 3f), Color.Silver.Additive() * 0.8f, 0.2f, EaseFunction.EaseCubicOut, 30, false)
				{
					Pixellate = true,
					PixelDivisor = 3
				});

				ParticleRenderers.OverPlayers.Add(new ImpactLinePrim(_tracePosition, Vector2.UnitY.RotatedBy(angle) * -Main.rand.NextFloat(0.1f, 3f), Color.Silver.Additive() * 0.8f, new Vector2(1), 20, 0));
			}

			if (_tracePosition == Vector2.Zero)
				_tracePosition = mousePosition; //Initialize

			var direction = _tracePosition.DirectionTo(mousePosition) * 0.5f;
			if (!direction.HasNaNs())
				_tracePosition += direction;

			_tracePosition.Y = mousePosition.ToTileCoordinates().ToWorldCoordinates().Y; //Round to tile coordinates

			while (Collision.SolidCollision(_tracePosition - new Vector2(4), 8, 8))
				_tracePosition.Y -= 16;

			while (!Collision.SolidCollision(_tracePosition - new Vector2(4), 8, 8))
				_tracePosition.Y += 16;

			if (Progress > 0.8f)
			{
				if (Main.rand.NextBool(3))
					ParticleRenderers.UnderSolids.Add(new CompositeSmoke(_tracePosition + Main.rand.NextVector2Circular(10, 10), Vector2.UnitY.RotatedBy(angle) * -Main.rand.NextFloat(0.1f, 3f), Color.Cyan.Additive() * 0.3f, 40));

				if (Main.rand.NextBool(6))
					ParticleRenderers.UnderSolids.Add(new SharpStarParticle(_tracePosition + Main.rand.NextVector2Circular(20, 10), Vector2.UnitY.RotatedBy(angle) * -Main.rand.NextFloat(2, 4), Color.White, Color.Cyan, 0.2f, 40, 0, AddLight: false));
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Progress < 0.5f)
				return false;

			Rectangle beamHitbox = new((int)_tracePosition.X - 8, (int)_tracePosition.Y - 32, 16, 32);
			return beamHitbox.Intersects(targetHitbox);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => target.AddBuff(ModContent.BuffType<MoonBurn>(), 180);

		public override float GetRotation(out float armRotation, out Player.CompositeArmStretchAmount stretch)
		{
			float value = base.GetRotation(out armRotation, out _);
			stretch = Player.CompositeArmStretchAmount.Full;

			return value + MathHelper.PiOver4;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle source = texture.Frame(1, 2, 0, 0, 0, -2);
			Vector2 origin = new(2, source.Height - 2);

			DrawHeld(lightColor, origin, Projectile.rotation, frame: source);
			DrawHeld(Color.White, origin, Projectile.rotation, frame: source, texture: GlowmaskItem.ItemIdToGlowmask[ModContent.ItemType<Moonbeam>()].Glowmask.Value);

			return false;
		}

		void IDrawPixelated.DrawPixelated(SpriteBatch spriteBatch)
		{
			Vector2 position = _tracePosition;
			DrawAttackVisuals(position);
		}

		public void DrawAttackVisuals(Vector2 position)
		{
			float progress = EaseFunction.EaseInOutBack().Ease(Math.Min(Progress, 1));
			float opacity = progress * 0.5f;
			var subColor = Color.Lerp(Color.Silver, new Color(100, 255, 255), EaseFunction.EaseSine.Ease((float)Main.timeForVisualEffects / 50f)); //Color.Lerp(Color.Lerp(Color.PaleTurquoise, Color.White, 1f - progress), Color.LightBlue, progress);

			DrawLightBeam(position, subColor, opacity * progress);

			for (int i = 0; i < 2; i++)
			{
				SquarePrimitive blurLine = new()
				{
					Position = position - Main.screenPosition,
					Height = 72,
					Length = 36,
					Rotation = MathHelper.PiOver2 + GetAngle,
					Color = ((i == 0) ? Color.Cyan : Color.White).Additive() * progress * opacity
				};

				PrimitiveRenderer.DrawPrimitiveShape(blurLine, AssetLoader.LoadedShaders["BlurLine"].Value);
			}

			Lighting.AddLight(position, new Vector3(0.2f, 0.4f, 0.5f) * progress * 3);
		}

		public static void DrawLightBeam(Vector2 position, Color color, float opacity)
		{
			const float sampleHeight = 4;

			Texture2D texture = AssetLoader.LoadedTextures["GlowTrail"].Value;
			Rectangle screen = new((int)Main.screenPosition.X, (int)Main.screenPosition.Y, Main.screenWidth, Main.screenHeight);
			Vector2 origin = new(0, texture.Height / 2);
			float rotation = -MathHelper.PiOver2 + GetAngle;

			while (screen.Contains(position.ToPoint()) && opacity > 0)
			{
				Vector2 drawpos = position - Main.screenPosition;
				IDrawPixelated.PixelateDrawPosition(ref drawpos);

				Main.EntitySpriteDraw(texture, drawpos, null, color.Additive() * opacity, rotation, origin, new Vector2(1f / texture.Height * sampleHeight, 0.5f) / 2, default);
				Main.EntitySpriteDraw(texture, drawpos, null, Color.White.Additive() * opacity, rotation, origin, new Vector2(1f / texture.Height * sampleHeight, 0.25f) / 2, default);

				position += (Vector2.UnitX * sampleHeight).RotatedBy(rotation);
				opacity -= 0.01f;

			}
		}
	}

	public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 2) { NotActuallyAnimating = true });

	public override void SetDefaults()
	{
		Item.damage = 22;
		Item.channel = true;
		Item.mana = 10;
		Item.knockBack = 6.5f;
		Item.width = Item.height = 46;
		Item.useTime = Item.useAnimation = 60;
		Item.DamageType = DamageClass.Magic;
		Item.useStyle = ItemUseStyleID.Swing;
		Item.value = Item.sellPrice(gold: 1);
		Item.rare = ItemRarityID.Blue;
		Item.UseSound = SoundID.DD2_BookStaffCast with { Pitch = 0.3f };
		Item.shoot = ModContent.ProjectileType<MoonbeamSwing>();
		Item.shootSpeed = 1f;
		Item.autoReuse = true;
		Item.useTurn = true;
		Item.noUseGraphic = true;
		Item.noMelee = true;
	}

	public override void AddRecipes() => CreateRecipe()/*.AddIngredient(ModContent.ItemType<StaffHandle>())*/.AddIngredient(ItemID.MeteoriteBar, 6).AddIngredient(ModContent.ItemType<MoonPiece>());
}