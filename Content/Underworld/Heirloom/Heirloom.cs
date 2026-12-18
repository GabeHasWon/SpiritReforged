using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Forest.Survivalist;
using SpiritReforged.Content.Ocean.Items.Blunderbuss;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Underworld.Heirloom;

public class Heirloom : ReloadableItem
{
	// Gives projectiles spawned from the Heirloom one pierce
	public class HeirloomGlobalProjectile : GlobalProjectile
	{
		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_ItemUse_WithAmmo ammoSource && ammoSource.Item.ModItem is not null and Heirloom)
			{
				projectile.penetrate += 1;
				projectile.usesLocalNPCImmunity = true;
				projectile.localNPCHitCooldown = 20;
			}
		}
	}

	private const int MAX_ARM_PULLBACK_TIMER = 15;

	// For reload animation
	// Each reload animation has 4 "keyframes" in which dust, sound effects, etc are played / spawned
	// This array keeps track of them and is reset upon firing
	private bool[] _reloadEffects = new bool[4];

	/// <summary> When greater than zero, it will interpolate from a fully extended arm to a non extended arm, <see cref="MAX_ARM_PULLBACK_TIMER"/> </summary>
	public int armPullbackTimer;
	public IShotgunAmmo lastUsedAmmo;

	public override IReloadable.MagazineInfo Magazine => new(2, 120, false);

	public override InterfaceProfile? Profile => new(MagazinePlayer.StyleID.Shell);

	public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2, 3) { NotActuallyAnimating = true });

	public override void SetDefaults()
	{
		Item.DefaultToShotgun(55, 10);
		Item.damage = 23;
		Item.knockBack = 10f;
		Item.width = 62;
		Item.height = 22;
		Item.value = Item.buyPrice(0, 3, 50, 0);
		Item.rare = ItemRarityID.Orange;
		Item.UseSound = SoundID.Item36;
	}

	public override bool AltFunctionUse(Player player) => ReloadInfo.capacity == Magazine.GetFullCapacity(player); //Only let the player use the alternate use when at full magazine

	public override void OnReload(Item item, Player player, IReloadable.ReloadContext context)
	{
		if (context == IReloadable.ReloadContext.Ended) //Reset effects
			_reloadEffects = new bool[4];

		base.OnReload(item, player, context);
	}

	public override bool? UseItem(Player player)
	{
		_reloadEffects = new bool[4];
		return null;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		var direction = Vector2.Normalize(velocity);

		if (ContentSamples.ItemsByType[source.AmmoItemIdUsed].ModItem is IShotgunAmmo shotgunAmmo)
			lastUsedAmmo = shotgunAmmo;

		if (player.altFunctionUse == 2) //Double shot
		{
			int fullCapacity = Magazine.GetFullCapacity(player);
			StatModifiers modifiers = new(
				new StatModifier(1.5f, 1),
				StatModifier.Default);

			damage = (int)(damage * 0.94f); // 6% decrease in damage
			player.velocity -= direction * 5f;

			ScreenshakeHelper.Shake(player.Center, -direction * 2, 8, 2, 10);
			SoundEngine.PlaySound(Blunderbuss.Fire2, position);

			for (int i = 0; i < fullCapacity; i++)
			{
				float strength = Math.Max(1f, 1f + (fullCapacity - 2) * 0.2f); //If the player has more than two shots, add 20% strength per
				ShotgunGlobalItem.ShotgunShoot(modifiers, source, position, velocity, type, (int)(damage * strength), knockback * strength);
				
				if (i > 0)
					player.PickAmmo(Item, out type, out float speed, out damage, out knockback, out _); //Only consume ammo after first shot
			}
		}
		else //Single shot
		{
			StatModifiers modifiers = new(
				StatModifier.Default,
				StatModifier.Default);

			ShotgunGlobalItem.ShotgunShoot(modifiers, source, position, velocity, type, damage, knockback);
		}

		Vector2 barrelPosition = position + new Vector2(42, -8 * player.direction).RotatedBy(velocity.ToRotation());
		if (player.altFunctionUse == 2)
		{
			ParticleRenderers.UnderProjectiles.Add(new TexturedPulseCircle(
				barrelPosition,
				Color.OrangeRed.Additive(),
				Color.Yellow.Additive(),
				0.35f,
				150,
				35,
				"swirlNoise",
				new Vector2(2, 3),
				EaseFunction.EaseCubicOut).WithSkew(0.9f, velocity.ToRotation()).UsesLightColor());

			for (int i = 0; i < 3; i++)
			{
				Vector2 vel = velocity.RotateRandom(0.6f) * Main.rand.NextFloat(4f);
				Vector2 pos = barrelPosition + Main.rand.NextVector2Circular(6, 6);

				ParticleRenderers.UnderProjectiles.Add(new BloomParticle(pos, vel, Color.DarkOrange.Additive() * 0.75f, 0.3f, 45, extraUpdateAction: p => p.Velocity *= 0.95f));
				ParticleRenderers.UnderProjectiles.Add(new GlowParticle(pos, vel, Color.LightYellow.Additive(), 0.25f, 45, extraUpdateAction: p => p.Velocity *= 0.95f));

				Dust.NewDustPerfect(barrelPosition + Main.rand.NextVector2Circular(4, 4), DustID.Torch, direction.RotatedByRandom(0.6f) * Main.rand.NextFloat(1f, 6f), 0, default, Main.rand.NextFloat(1f, 3.5f)).noGravity = true;
			}
		}

		for (int i = 0; i < 6; i++)
			Dust.NewDustPerfect(barrelPosition + Main.rand.NextVector2Circular(3, 3), DustID.Torch, direction.RotatedByRandom(0.3f) * Main.rand.NextFloat(1f, 5f), 0, default, Main.rand.NextFloat(1f, 2.5f)).noGravity = true;

		for (int i = 0; i < 4; i++)
		{
			ParticleRenderers.UnderProjectiles.Add(new SmokeCloud(barrelPosition + Main.rand.NextVector2Circular(8, 8), direction.RotatedByRandom(0.3f) * Main.rand.NextFloat(3f), Color.Black * 0.4f, Main.rand.NextFloat(0.07f, 0.15f), EaseFunction.EaseQuadOut, 30 + Main.rand.Next(60), true)
			{
				Pixellate = true,
				PixelDivisor = 3
			});

			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(barrelPosition + Main.rand.NextVector2Circular(5, 5), direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(0.2f, 1f), Color.Black * 0.4f, 50 + Main.rand.Next(30)));
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(barrelPosition + Main.rand.NextVector2Circular(5, 5), direction.RotatedByRandom(0.4f) * Main.rand.NextFloat(2f, 5f), new Color(20, 20, 20) * 0.3f, 35 + Main.rand.Next(30), default, SmokeAction)
			{
				Variant = CompositeSmoke.SmallVariant
			});
		}

		return false;

		static void SmokeAction(Particle p)
		{
			p.Velocity *= 0.97f;
			p.Velocity.Y -= 0.02f;
		}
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

			if (animProgress < 0.15f)
			{
				float lerper = animProgress / 0.15f;
				itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(0f, -2f, EaseFunction.EaseCircularInOut.Ease(lerper));
			}
			else
			{
				if (animProgress < 0.75f)
				{
					itemPosition += itemRotation.ToRotationVector2() * -2f;
				}
				else
				{
					float lerper = (animProgress - 0.75f) / 0.25f;
					itemPosition += itemRotation.ToRotationVector2() * MathHelper.Lerp(-2f, 0f, EaseFunction.EaseCircularInOut.Ease(lerper));
				}
			}

			if (animProgress < 0.3f)
				Dust.NewDustPerfect(itemPosition + new Vector2(42, -8 * player.direction).RotatedBy(itemRotation), DustID.Smoke, -Vector2.UnitY + Main.rand.NextVector2Circular(0.3f, 0.3f), 250, default, 3f);

			if (animProgress > 0.2f && !_reloadEffects[0])
			{
				Vector2 breakPosition = itemPosition + new Vector2(12f, 2f).RotatedBy(itemRotation);
				Vector2 breakVelocity = -Vector2.UnitY - Vector2.UnitX * player.direction;

				for (int i = 0; i < 3; i++)
				{
					Dust.NewDustPerfect(breakPosition + Main.rand.NextVector2Circular(15, 15), DustID.Torch, breakVelocity * Main.rand.NextFloat(2f) + Main.rand.NextVector2Circular(0.5f, 0.5f), 0, default, Main.rand.NextFloat(3f)).noGravity = true;
					Dust.NewDustPerfect(breakPosition + Main.rand.NextVector2Circular(15, 15), DustID.Torch, breakVelocity * Main.rand.NextFloat(2f) + Main.rand.NextVector2Circular(0.5f, 0.5f), 0, default, Main.rand.NextFloat(2f));

					ParticleRenderers.OverPlayers.Add(new CompositeSmoke(breakPosition + Main.rand.NextVector2Circular(5, 5), breakVelocity + Main.rand.NextVector2Circular(0.25f, 0.25f), Color.Black * 0.5f, 65)
					{
						Variant = CompositeSmoke.SmallVariant
					});

					ParticleRenderers.OverPlayers.Add(new CompositeSmoke(breakPosition + Main.rand.NextVector2Circular(5, 5), breakVelocity + Main.rand.NextVector2Circular(0.25f, 0.25f), Color.DarkGray * 0.5f, 45));
				}

				for (int i = 0; i < 2; i++)
					ParticleRenderers.OverPlayers.Add(new ShotgunShellParticle(breakPosition, -Vector2.UnitY * Main.rand.NextFloat(3f, 6f) - Vector2.UnitX * player.direction * Main.rand.NextFloat(1.5f, 3f), 1f, 120, lastUsedAmmo));

				SoundEngine.PlaySound(Survivalist.BreakOpen, breakPosition);

				_reloadEffects[0] = true;
			}

			if (animProgress > 0.55f && !_reloadEffects[1])
			{
				SoundEngine.PlaySound(ShellLoadSound);

				armPullbackTimer = MAX_ARM_PULLBACK_TIMER;
				_reloadEffects[1] = true;
			}

			if (animProgress > 0.7f && !_reloadEffects[2])
			{
				SoundEngine.PlaySound(ShellLoadSound);

				armPullbackTimer = MAX_ARM_PULLBACK_TIMER;
				_reloadEffects[2] = true;
			}

			if (animProgress > 0.9f && !_reloadEffects[3])
			{
				SoundEngine.PlaySound(EmptyMagazineSound, player.Center);
				_reloadEffects[3] = true;
			}

			player.direction = ReloadInfo.LastDirection;

			ItemVisualHelpers.CleanHoldStyle(player, itemRotation, itemPosition, new(62, 22), new(-24, -2), true, false, true);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseStyle(player, Item, ReloadInfo.LastDirection, -12, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack(), new(62, 22), new(-24, -2));

	}

	public override void ItemFrame(Player player, bool inUse)
	{
		if (ReloadInfo.IsReloading(player))
		{
			float animProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);

			float rotation = ReloadRotation(player, animProgress);
			float frontArmRotation = (ReloadInfo.LastRotation + MathHelper.Pi) * player.gravDir + MathHelper.PiOver2;

			Player.CompositeArmStretchAmount frontStretch = Player.CompositeArmStretchAmount.ThreeQuarters;

			const float kickback = -0.35f;

			int direction = ReloadInfo.LastDirection;

			if (animProgress < 0.35f)
			{
				if (animProgress < 0.1f)
				{
					float lerper = animProgress / 0.1f;
					frontArmRotation += MathHelper.Lerp(0f, kickback, EaseFunction.EaseCircularOut.Ease(lerper)) * direction;
				}
				else
					frontArmRotation -= 0.15f * direction;
			}
			else
			{
				if (animProgress > 0.75f)
				{
					frontStretch = Player.CompositeArmStretchAmount.None;
					if (animProgress > 0.85f)
						frontStretch = Player.CompositeArmStretchAmount.Full;
				}
				else
				{
					frontStretch = Player.CompositeArmStretchAmount.Quarter;
					frontArmRotation -= 0.15f * direction;
				}
			}

			if (armPullbackTimer > 0)
			{
				float interpolant = 1f - armPullbackTimer / (float)MAX_ARM_PULLBACK_TIMER;
				int armType = (int)MathHelper.Lerp(0, 3, interpolant);

				// Because why would Player.CompositeArmStretchAmount be in order?
				switch (armType)
				{
					case 0:
						frontStretch = Player.CompositeArmStretchAmount.Full; break;
					case 1:
						frontStretch = Player.CompositeArmStretchAmount.ThreeQuarters; break;
					case 2:
						frontStretch = Player.CompositeArmStretchAmount.Quarter; break;
					case 3:
						frontStretch = Player.CompositeArmStretchAmount.None; break;
				}

				armPullbackTimer--;
			}

			player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, rotation);
			player.SetCompositeArmFront(true, frontStretch, frontArmRotation);
		}
		else if (player.ItemAnimationActive)
			ItemVisualHelpers.SetGunUseItemFrame(player, ReloadInfo.LastDirection, ReloadInfo.LastRotation + MathHelper.Pi, -0.25f, EaseFunction.EaseQuinticIn, EaseFunction.EaseOutBack());
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;

		if (ReloadInfo.IsReloading(player))
		{
			Rectangle handleSource = drawData.texture.Frame(1, 3, 0, 1);
			Rectangle barrelSource = drawData.texture.Frame(1, 3, 0, 2);

			float animationProgress = 1f - ReloadInfo.reloadTime / (float)Magazine.GetReloadDuration(player);
			float maxRotation = 1.1f * drawInfo.drawPlayer.direction;
			float barrelRot = drawData.rotation;

			if (animationProgress is > 0.25f and < 0.35f)
			{
				float lerp = EaseFunction.EaseCircularOut.Ease((animationProgress - 0.25f) / 0.1f);
				barrelRot += MathHelper.Lerp(0, maxRotation, lerp);
			}
			else if (animationProgress is >= 0.35f and < 0.75f)
			{
				barrelRot += maxRotation;
			}
			else if (animationProgress >= 0.75f)
			{
				float lerp = EaseFunction.EaseInOutBack().Ease((animationProgress - 0.75f) / 0.25f);
				barrelRot += MathHelper.Lerp(maxRotation, 0, lerp);
			}

			Vector2 hinge = new(26f, 10f); // hinge point on the item sprite for the barrels rotation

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
			drawInfo.DrawDataCache.Add(GetHeldData(drawData, player));

		return false;
	}

	private float ReloadRotation(Player player, float animProgress)
	{
		float shootRotation = ReloadInfo.LastRotation + MathHelper.Pi;
		float rotation = shootRotation * player.gravDir + MathHelper.PiOver2;

		const float kickback = -0.35f;
		const float lowerRotation = 0.6f;
		const float endRotation = -0.05f;

		if (animProgress < 0.35f)
		{
			if (animProgress < 0.1f)
			{
				float lerper = animProgress / 0.1f;
				rotation += MathHelper.Lerp(0f, kickback, EaseFunction.EaseCircularOut.Ease(lerper)) * ReloadInfo.LastDirection;
			}
			else
			{
				float lerper = (animProgress - 0.1f) / 0.25f;
				rotation += MathHelper.Lerp(kickback, lowerRotation, EaseFunction.EaseCircularInOut.Ease(lerper)) * ReloadInfo.LastDirection;
			}
		}
		else if (animProgress > 0.75f)
		{
			float lerper = (animProgress - 0.75f) / 0.25f;
			rotation += MathHelper.Lerp(lowerRotation, endRotation, EaseFunction.EaseInOutBack(3f).Ease(lerper)) * ReloadInfo.LastDirection;
		}
		else
		{
			rotation += lowerRotation * ReloadInfo.LastDirection;
		}

		return rotation;
	}
}