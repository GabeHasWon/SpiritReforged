 using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using static AssGen.Assets;

namespace SpiritReforged.Content.Forest.Flakker;

public class Flakker : ReloadableItem
{
	private bool[] _reloadEffects = new bool[5];

	public override IReloadable.MagazineInfo Magazine => new(7, 120);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Shell);

	public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 4) { NotActuallyAnimating = true });

	public override void SetDefaults()
	{
		Item.DefaultToShotgun(55, 10);
		Item.damage = 25;
		Item.knockBack = 2f;
		Item.width = 66;
		Item.height = 24;
		Item.value = Item.buyPrice(0, 3, 50, 0);
		Item.rare = ItemRarityID.Orange;
		Item.UseSound = new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Shotguns/ShotgunShoot", 3) with { PitchVariance = 0.1f };
	}

	public override bool? UseItem(Player player)
	{
		_reloadEffects = new bool[5]; //Reset reloadEffects
		return null;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		if (ContentSamples.ItemsByType[source.AmmoItemIdUsed].ModItem is not IShotgunAmmo ammo)
			return false;

		var direction = Vector2.Normalize(velocity);
		Vector2 muzzlePosition = position + new Vector2(56, -2 * player.direction).RotatedBy(direction.ToRotation());
		Vector2 shellPosition = position + new Vector2(12, -10 * player.direction).RotatedBy(direction.ToRotation());

		for (int i = 0; i < player.GetModPlayer<StatsPlayer>().ShotCount.ApplyTo(3); i++)
		{
			ParticleRenderers.OverPlayers.Add(new ShotgunShellParticle(shellPosition, -direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(1f, 4f) - Vector2.UnitY * Main.rand.NextFloat(3f), 1f, 120, ammo));
			float baseSpread = i == 0 ? 0 : 0.25f;

			PreNewProjectile.New(source, position, direction.RotatedByRandom(player.GetModPlayer<StatsPlayer>().Inaccuracy.ApplyTo(baseSpread)) * Main.rand.NextFloat(10, 15),
				ModContent.ProjectileType<FlakkerProjectile>(), damage / 3, knockback, player.whoAmI, source.AmmoItemIdUsed, preSpawnAction: p => (p.ModProjectile as FlakkerProjectile).parent = Item.ModItem as Flakker);
		}

		for (int i = 0; i < 5; i++)
		{
			Dust.NewDustPerfect(shellPosition, DustID.Torch, -direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(1f, 4f) - Vector2.UnitY * Main.rand.NextFloat(3f), 0, default, Main.rand.NextFloat(1f, 2f));
			ParticleRenderers.OverPlayers.Add(new SmokeCloud(shellPosition, -direction.RotatedByRandom(0.2f) * Main.rand.NextFloat(1f, 4f) - Vector2.UnitY * Main.rand.NextFloat(2f), Color.DarkGray * 0.3f, 0.05f, EaseFunction.EaseQuadOut, 90)
			{
				Pixellate = true,
				PixelDivisor = 3,
			});

			ParticleRenderers.OverPlayers.Add(new SmokeCloud(muzzlePosition, direction.RotatedByRandom(0.1f) * Main.rand.NextFloat(2f), Color.DarkGray * 0.2f, 0.15f, EaseFunction.EaseQuadOut, 90)
			{
				Pixellate = true,
				PixelDivisor = 2,
			});

			ParticleRenderers.OverPlayers.Add(new SmokeCloud(muzzlePosition, direction.RotatedByRandom(0.1f) * Main.rand.NextFloat(5f), Color.Black * 0.3f, 0.1f, EaseFunction.EaseQuadOut, 60)
			{
				Pixellate = true,
				PixelDivisor = 2,
			});

			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(muzzlePosition + Main.rand.NextVector2Circular(5f, 5f), direction * Main.rand.NextFloat(2f), Color.Gray * 0.4f, Main.rand.Next(90), default, (particle) => particle.Velocity.Y -= 0.01f));
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(muzzlePosition + Main.rand.NextVector2Circular(5f, 5f), direction * Main.rand.NextFloat(2f), Color.LightYellow * 0.4f, Main.rand.Next(90), default, (particle) => particle.Velocity.Y -= 0.005f)
			{
				Variant = CompositeSmoke.SmallVariant
			});

			for (int x = 0; x < 3; x++)
			{
				ParticleRenderers.OverPlayers.Add(new GlowParticle(muzzlePosition, direction.RotatedByRandom(0.3f) * Main.rand.NextFloat(3f), Color.OrangeRed, 0.4f, 30, 2, p => p.Velocity *= 0.9f));
				Dust.NewDustPerfect(muzzlePosition, DustID.Torch, direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(2f, 9f), 0, default, Main.rand.NextFloat(1f, 4f)).noGravity = true;
			}
		}

		return false;
	}

	public override ModItem Clone(Item newEntity)
	{
		var newItem = newEntity.ModItem as Flakker;
		newItem._reloadEffects = _reloadEffects;

		return newEntity.ModItem;
	}

	public override void ItemStyle(Player player, Rectangle heldItemFrame, bool inUse)
	{
		if (ReloadInfo.IsReloading(player))
		{
			float animProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);
			float itemRotation = ReloadRotation(player, animProgress) + MathHelper.PiOver2 * player.gravDir;

			Vector2 itemPosition = player.MountedCenter;

			float back = -8f;
			float front = 4f;

			if (animProgress < 0.1f)
			{
				float lerper = animProgress / 0.1f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(0f, back, EaseFunction.EaseCircularOut.Ease(lerper));
			}
			else if (animProgress < 0.2f)
			{
				float lerper = (animProgress - 0.1f) / 0.1f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(back, front, EaseFunction.EaseCircularInOut.Ease(lerper));

			}
			else if (animProgress < 0.6f)
			{
				float lerper = (animProgress - 0.2f) / 0.4f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(front, 0, EaseFunction.EaseCircularInOut.Ease(lerper));
			}
			else
			{
				float lerper = (animProgress - 0.6f) / 0.4f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(0, back, EaseFunction.EaseCircularInOut.Ease(lerper));
			}

			if (animProgress > 0.15f && !_reloadEffects[0])
			{
				Vector2 pos = itemPosition + new Vector2(14f, -4f * player.direction).RotatedBy(itemRotation);

				Gore.NewGorePerfect(Item.GetSource_FromThis("Spirit Reforged: Flakker Reload"), pos, Vector2.UnitX.RotatedBy(itemRotation) * Main.rand.NextFloat(3f, 5f), Mod.Find<ModGore>("FlakkerMagazineGore").Type, 1f);

				SoundEngine.PlaySound(SoundID.DD2_MonkStaffSwing with { Volume = 0.33f }, pos);

				for (int i = 0; i < 3; i++)
					Dust.NewDustPerfect(pos, DustID.Smoke, Main.rand.NextVector2Circular(0.5f, 0.5f), 210, default, Main.rand.NextFloat(4f));

				_reloadEffects[0] = true;
			}

			if (animProgress > 0.6f && !_reloadEffects[1])
			{
				SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Eject") with { Volume = 0.5f }, itemPosition);

				_reloadEffects[1] = true;
			}

			if (animProgress > 0.7f && !_reloadEffects[2])
			{
				SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Shotguns/ShotgunPump") with { Volume = 0.65f }, itemPosition);

				_reloadEffects[2] = true;
			}

			if (animProgress > 0.8f && !_reloadEffects[3])
			{
				Vector2 dustPosition = itemPosition + new Vector2(10f, -12f * player.direction).RotatedBy(itemRotation);

				for (int i = 0; i < 5; i++)
				{
					Dust.NewDustPerfect(dustPosition, DustID.Smoke, -Vector2.UnitX.RotatedByRandom(0.3f).RotatedBy(itemRotation) * Main.rand.NextFloat(2f), 210, default, Main.rand.NextFloat(4f));

					Dust.NewDustPerfect(dustPosition, DustID.Torch, -Vector2.UnitX.RotatedByRandom(0.7f).RotatedBy(itemRotation) * Main.rand.NextFloat(5f), 0, default, Main.rand.NextFloat(4f)).noGravity = true;
				}

				_reloadEffects[3] = true;
			}

			ItemVisualHelpers.CleanHoldStyle(player, itemRotation, itemPosition, new(62, 26), new(-18, -2), true, false, true);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseStyle(player, Item, ReloadInfo.LastDirection, -18, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack(), new(62, 26), new(-18, -2), new(0.04f, 0.96f));

	}

	public override void ItemFrame(Player player, bool inUse)
	{
		if (ReloadInfo.IsReloading(player))
		{
			float animProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);

			float rotation = ReloadRotation(player, animProgress);
			float backArmRotation = (ReloadInfo.LastRotation + MathHelper.Pi) * player.gravDir + MathHelper.PiOver2;

			Player.CompositeArmStretchAmount frontStretch = Player.CompositeArmStretchAmount.Full;

			float backArmOffset = 0f;

			int direction = ReloadInfo.LastDirection;

			if (animProgress is >= 0.1f and < 0.3f)
			{
				float lerper = (animProgress - 0.1f) / 0.2f;
				backArmOffset += MathHelper.Lerp(0f, 0.65f, EaseFunction.EaseOutBack(2.2).Ease(lerper)) * direction;
			}
			else if (animProgress >= 0.8f)
			{
				if (animProgress < 0.85)
					frontStretch = Player.CompositeArmStretchAmount.ThreeQuarters;
				else if (animProgress < 0.9)
					frontStretch = Player.CompositeArmStretchAmount.Quarter;
				else
					frontStretch = Player.CompositeArmStretchAmount.None;
			}

			if (animProgress is > 0.3f and < 0.65f)
			{
				float lerper = (animProgress - 0.3f) / 0.35f;

				backArmOffset += 0.65f * EaseBuilder.EaseOutBack(3).Ease(1f - lerper) * direction;
			}

			player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, backArmRotation + backArmOffset);
			player.SetCompositeArmFront(true, frontStretch, rotation);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseItemFrame(player, ReloadInfo.LastDirection, ReloadInfo.LastRotation + MathHelper.Pi, -0.15f, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack(), animationRatio: new(0.04f, 0.96f));
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;

		if (ReloadInfo.IsReloading(drawInfo.drawPlayer))
		{
			int dir = ReloadInfo.LastDirection;
			float progress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);

			Rectangle handleSource = drawData.texture.Frame(1, 4, 0, 1);
			Rectangle barrelSource = drawData.texture.Frame(1, 4, 0, 2);
			Rectangle magSource = drawData.texture.Frame(1, 4, 0, 3);

			float barrelOffset;

			if (progress < 0.2f)
				barrelOffset = MathHelper.Lerp(0, 4, EaseFunction.EaseCircularOut.Ease(progress / 0.2f));
			else if (progress < 0.8f)
				barrelOffset = 4;
			else
				barrelOffset = MathHelper.Lerp(4, 0, EaseFunction.EaseOutBack(6).Ease((progress - 0.8f) / 0.2f));

			drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with { sourceRect = handleSource });
			drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with
			{
				sourceRect = barrelSource,
				position = drawData.position + new Vector2(barrelOffset * dir, 0f).RotatedBy(drawData.rotation)
			});

			if (progress is < 0.15f or > 0.65f)
			{
				drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with { sourceRect = magSource });
			}
			else if (progress > 0.3f)
			{
				float animationProgress = (progress - 0.3f) / 0.35f;
				float fadeIn = progress < 0.5f ? animationProgress / 0.5f : 1f;

				Vector2 offset = new Vector2(-3 * dir, 7).RotatedBy(drawData.rotation) * EaseBuilder.EaseOutBack(4).Ease(1f - animationProgress);
				float rotationOffset = 0.45f * EaseBuilder.EaseOutBack(5).Ease(1f - animationProgress) * dir;

				Vector2 hinge = new(34f, 16f);
				Vector2 magOrigin = drawData.effect == SpriteEffects.FlipHorizontally
					? new Vector2(magSource.Width - hinge.X, hinge.Y)
					: hinge;

				Vector2 magOffset = ((magOrigin - drawData.origin) * drawData.scale).RotatedBy(drawData.rotation);

				drawInfo.DrawDataCache.Add(GetHeldData(drawData, player) with
				{
					sourceRect = magSource,
					position = drawData.position + magOffset + offset,
					origin = magOrigin,
					color = drawData.color * fadeIn,
					rotation = drawData.rotation + rotationOffset
				});
			}
		}
		else if (player.ItemAnimationActive)
			return true;

		return false;
	}

	private float ReloadRotation(Player player, float animProgress)
	{
		float shootRotation = ReloadInfo.LastRotation + MathHelper.Pi;
		float rotation = shootRotation * player.gravDir + MathHelper.PiOver2;

		if (animProgress < 0.1f)
		{
			float lerper = animProgress / 0.1f;
			rotation += MathHelper.Lerp(0, 0.1f, EaseFunction.EaseQuadInOut.Ease(lerper)) * player.direction;
		}
		else if (animProgress < 0.3f)
		{
			float lerper = (animProgress - 0.1f) / 0.2f;
			rotation += MathHelper.Lerp(0.1f, -0.2f, EaseFunction.EaseOutBack(2.2).Ease(lerper)) * player.direction;
		}
		else if (animProgress < 0.45f)
		{
			float lerper = (animProgress - 0.3f) / 0.15f;
			rotation += MathHelper.Lerp(-0.2f, -0.1f, EaseFunction.EaseCircularInOut.Ease(lerper)) * player.direction;
		}
		else if (animProgress < 0.6f)
			rotation += -0.1f * player.direction;
		else if (animProgress < 0.8f)
		{
			float lerper = (animProgress - 0.6f) / 0.2f;
			rotation += MathHelper.Lerp(-0.1f, -0.3f, EaseFunction.EaseInOutBack(1.2f).Ease(lerper)) * player.direction;
		}
		else
		{
			float lerper = (animProgress - 0.8f) / 0.2f;
			rotation += MathHelper.Lerp(-0.3f, 0f, EaseFunction.EaseQuadInOut.Ease(lerper)) * player.direction;
		}

		return rotation;
	}
}