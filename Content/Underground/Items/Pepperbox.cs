using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.NPCCommon;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Forest.Survivalist;
using SpiritReforged.Content.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.Renderers;

namespace SpiritReforged.Content.Underground.Items;

public class Pepperbox : ReloadableItem
{
	private class PepperboxFlash : Particle
	{
		private readonly int _variant;

		public PepperboxFlash(Vector2 position, Vector2 velocity, float scale, int maxTime)
		{
			Position = position;
			Velocity = velocity;
			Scale = scale;
			MaxTime = maxTime;

			Color = Color.White;

			_variant = Main.rand.Next(3);
		}

		public override void Update(ref ParticleRendererSettings settings)
		{
			base.Update(ref settings);
			Velocity *= 0.95f;
		}

		public override void Draw(ref ParticleRendererSettings settings, SpriteBatch spriteBatch)
		{
			Texture2D bloom = AssetLoader.LoadedTextures["Bloom"].Value;
			Rectangle frame = Texture.Frame(1, 3, 0, _variant);

			float progress = EaseFunction.EaseCircularOut.Ease(1f - Progress);

			if (progress > 0.9f)
			{
				float lerp = (progress - 0.9f) / 0.1f;
				spriteBatch.Draw(Texture, Position - Main.screenPosition, frame, Color * lerp, 0f, frame.Size() / 2f, MathHelper.Lerp(Scale, Scale * 0.75f, 1f - lerp), 0f, 0f);
			}

			spriteBatch.Draw(bloom, Position - Main.screenPosition, null, new Color(255, 150, 0, 0) * progress * 0.25f, 0f, bloom.Size() / 2f, MathHelper.Lerp(Scale, Scale * 0.75f, 1f - progress) * 0.33f, 0f, 0f);
			spriteBatch.Draw(bloom, Position - Main.screenPosition, null, new Color(255, 180, 0, 0) * progress * 0.2f, 0f, bloom.Size() / 2f, MathHelper.Lerp(Scale, Scale * 0.75f, 1f - progress) * 0.25f, 0f, 0f);
		}
	}

	public static readonly SoundStyle MiniFire = new("SpiritReforged/Assets/SFX/Item/Subclasses/Shotguns/ShotgunMini", 3);

	public override IReloadable.MagazineInfo Magazine => new(5, 120);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Shell);

	private bool _spawnedReloadDust = false;

	public override void SetStaticDefaults()
	{
		Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 3) { NotActuallyAnimating = true });
		NPCShopHelper.AddEntry(NPCShopHelper.ConditionalEntry.FromNPC(NPCID.ArmsDealer, new NPCShop.Entry(Type, Condition.DownedEyeOfCthulhu)));
	}

	public override void SetDefaults()
	{
		Item.DefaultToShotgun(25, 10);
		Item.UseSound = MiniFire;
		Item.damage = 4;
		Item.knockBack = 6;
		Item.width = 40;
		Item.height = 20;
		Item.value = Item.buyPrice(0, 5, 0, 0);
		Item.rare = ItemRarityID.Blue;
	}

	public override void OnReload(Item item, Player player, IReloadable.ReloadContext context) => SequenceReload(player, 15, 30);

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		StatModifiers modifiers = new(
			StatModifier.Default,
			StatModifier.Default);

		ShotgunGlobalItem.ShotgunShoot(modifiers, source, position, velocity, type, damage, knockback);

		var direction = Vector2.Normalize(velocity);
		Vector2 shellPosition = position + new Vector2(12, -10 * player.direction).RotatedBy(velocity.ToRotation());
		Vector2 muzzlePosition = position + new Vector2(56, -2 * player.direction).RotatedBy(velocity.ToRotation());

		if (ContentSamples.ItemsByType[source.AmmoItemIdUsed].ModItem is IShotgunAmmo shotgunAmmo)
			ParticleRenderers.OverPlayers.Add(new ShotgunShellParticle(shellPosition, -direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(1f, 4f) - Vector2.UnitY * Main.rand.NextFloat(3f), 1f, 120, shotgunAmmo));
		
		ParticleRenderers.OverPlayers.Add(new PepperboxFlash(muzzlePosition, direction, Main.rand.NextFloat(0.9f, 1.1f), 20 + Main.rand.Next(5, 10)));

		for (int i = 0; i < 3; i++)
		{
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(muzzlePosition + Main.rand.NextVector2Circular(5f, 5f), direction, Color.White * 0.4f, 75, default, (particle) => particle.Velocity.Y -= 0.01f));
			ParticleRenderers.OverPlayers.Add(new EmberParticle(muzzlePosition, direction.RotatedByRandom(0.3f) * Main.rand.NextFloat(3f), new Color(200, 160, 0, 0), 0.2f, 30, 2));
		}

		_spawnedReloadDust = false;
		return false;
	}

	public override void ItemStyle(Player player, Rectangle heldItemFrame, bool inUse)
	{
		if (ReloadInfo.IsReloading(player))
		{
			float animProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);
			float itemRotation = ReloadRotation(player, animProgress) + MathHelper.PiOver2 * player.gravDir;

			if (animProgress <= 0f && !player.compositeBackArm.enabled)
				itemRotation = ReloadInfo.LastRotation;

			Vector2 itemPosition = player.MountedCenter;

			int direction = ReloadInfo.LastDirection;

			if (animProgress < 0.15f)
			{
				float lerper = animProgress / 0.15f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(-4f, -8f, EaseFunction.EaseCircularInOut.Ease(lerper));
			}
			else
			{
				if (animProgress < 0.75f)
				{
					itemPosition += itemRotation.ToRotationVector2() * -8f;
				}
				else
				{
					float lerper = (animProgress - 0.75f) / 0.25f;
					itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(-8f, -2f, EaseFunction.EaseCircularInOut.Ease(lerper));
				}
			}

			if (animProgress > 0.2f && !_spawnedReloadDust)
			{
				Vector2 breakPosition = itemPosition + new Vector2(12f, -8f * direction).RotatedBy(itemRotation);
				Vector2 breakVelocity = -Vector2.UnitY - Vector2.UnitX * direction;

				for (int i = 0; i < 2; i++)
				{
					Dust.NewDustPerfect(breakPosition + Main.rand.NextVector2Circular(15, 15), DustID.Torch, breakVelocity + Main.rand.NextVector2Circular(0.5f, 0.5f), 0, default, Main.rand.NextFloat(1.5f)).noGravity = true;

					ParticleRenderers.OverPlayers.Add(new CompositeSmoke(breakPosition + Main.rand.NextVector2Circular(5, 5), breakVelocity + Main.rand.NextVector2Circular(0.25f, 0.25f), Color.AntiqueWhite * 0.5f, 45)
					{
						Variant = CompositeSmoke.SmallVariant
					});
				}

				SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/ShotgunOpen"), breakPosition); //CACHE ME

				_spawnedReloadDust = true;
			}

			ItemVisualHelpers.CleanHoldStyle(player, itemRotation, itemPosition, new(52, 24), new(-24, -2), true, false, true);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseStyle(player, Item, ReloadInfo.LastDirection, -6, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack(), new(52, 24), new(-24, -2));

	}

	public override void ItemFrame(Player player, bool inUse)
	{
		if (ReloadInfo.IsReloading(player))
		{
			float animProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);

			float rotation = ReloadRotation(player, animProgress);
			float frontArmRotation = (ReloadInfo.LastRotation + MathHelper.Pi) * player.gravDir + MathHelper.PiOver2;

			Player.CompositeArmStretchAmount frontStretch = Player.CompositeArmStretchAmount.Full;

			int direction = ReloadInfo.LastDirection;

			if (animProgress < 0.25f)
			{
				if (animProgress < 0.1f)
				{
					float lerper = animProgress / 0.1f;
					frontArmRotation += MathHelper.Lerp(0f, -0.15f, EaseFunction.EaseCircularOut.Ease(lerper)) * player.direction;
				}
				else
					frontArmRotation -= 0.15f * direction;
			}
			else if (animProgress < 0.75f)
			{
				frontStretch = Player.CompositeArmStretchAmount.Quarter;

				frontArmRotation -= 0.15f * direction;
			}

			player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, rotation);
			player.SetCompositeArmFront(true, frontStretch, frontArmRotation);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseItemFrame(player, ReloadInfo.LastDirection, ReloadInfo.LastRotation + MathHelper.Pi, -0.15f, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack());
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;

		if (ReloadInfo.IsReloading(player))
		{
			Rectangle handleSource = drawData.texture.Frame(1, 3, 0, 1, 0, -2);
			Rectangle barrelSource = drawData.texture.Frame(1, 3, 0, 2, 0, -2);

			float progress = 1f - ReloadInfo.reloadTime / (float)Magazine.ReloadDuration;
			float maxRotation = 0.9f * drawInfo.drawPlayer.direction;
			float barrelRot = drawData.rotation;

			if (progress is > 0.1f and < 0.4f)
			{
				float lerp = EaseFunction.EaseCircularOut.Ease((progress - 0.1f) / 0.3f);
				barrelRot += MathHelper.Lerp(0, maxRotation, lerp);
			}
			else if (progress is >= 0.4f and < 0.7f)
			{
				barrelRot += maxRotation;
			}
			else if (progress >= 0.7f)
			{
				float lerp = EaseFunction.EaseInOutBack().Ease((progress - 0.7f) / 0.3f);
				barrelRot += MathHelper.Lerp(maxRotation, 0, lerp);
			}

			Vector2 hinge = new(22f, 8f); // hinge point on the item sprite for the barrels rotation

			Vector2 barrelOrigin = drawData.effect == SpriteEffects.FlipHorizontally
				? new Vector2(barrelSource.Width - hinge.X, hinge.Y)
				: hinge;

			Vector2 barrelOffset = ((barrelOrigin - drawData.origin) * drawData.scale).RotatedBy(drawData.rotation);

			drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with { sourceRect = handleSource });
			drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with
			{
				sourceRect = barrelSource,
				position = drawData.position + barrelOffset,
				origin = barrelOrigin,
				rotation = barrelRot
			});

			return false;
		}
		else if (player.ItemAnimationActive)
			return true;

		return false;
	}

	private float ReloadRotation(Player player, float animProgress)
	{
		float shootRotation = ReloadInfo.LastRotation + MathHelper.Pi;
		float rotation = shootRotation * player.gravDir + 1.5707964f;

		int direction = ReloadInfo.LastDirection;

		if (animProgress < 0.25f)
		{
			if (animProgress < 0.1f)
			{
				float lerper = animProgress / 0.1f;
				rotation += MathHelper.Lerp(0f, -0.15f, EaseFunction.EaseCircularOut.Ease(lerper)) * direction;
			}
			else
			{
				float lerper = (animProgress - 0.1f) / 0.15f;
				rotation += MathHelper.Lerp(-0.15f, 0.25f, EaseFunction.EaseCircularInOut.Ease(lerper)) * direction;
			}
		}
		else
		{
			if (animProgress > 0.75f)
			{
				float lerper = (animProgress - 0.75f) / 0.25f;
				rotation += MathHelper.Lerp(0.25f, 0f, EaseFunction.EaseInOutBack().Ease(lerper)) * direction;
			}
			else
				rotation += 0.25f * player.direction;
		}

		return rotation;
	}
}