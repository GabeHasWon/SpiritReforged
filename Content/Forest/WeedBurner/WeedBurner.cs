using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ProjectileCommon;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Granite.TotalRecall;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using static SpiritReforged.Content.Glyphs.Void.SingularityRenderSystem;

namespace SpiritReforged.Content.Forest.WeedBurner;
public class WeedBurner : ModItem, IFlamethrowerWeapon
{
	public IFlamethrowerWeapon.FlamethrowerInfo Info => new(60, 0.05f);
	public override void SetDefaults()
	{
		Item.DefaultToFlamethrower(5, 15);
		Item.Size = new(60, 34);
		Item.rare = ItemRarityID.Blue;
		Item.damage = 9;
		Item.knockBack = 0.5f;
		Item.UseSound = null;
		Item.shoot = ModContent.ProjectileType<WeedBurnerHeld>();

		Item.channel = true;
		Item.noUseGraphic = true;
	}

	public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] <= 0;
	public override bool CanConsumeAmmo(Item ammo, Player player) => player.ownedProjectileCounts[Item.shoot] > 0;
}

public class WeedBurnerFlame : ModProjectile, IFlamethrowerProjectile
{
	const int MAX_TIMELEFT = 45;

	public int Timer
	{
		get => (int)Projectile.ai[0];
		set => Projectile.ai[0] = value;
	}

	public FlamethrowerHazeHandler.FlameHazeItem hazeItem;

	public override string Texture => AssetLoader.EmptyTexture;

	public Color DrawColor => Projectile.GetAlpha(Color.White);
	public int DustType => (int)Projectile.localAI[0];
	public float Progress => 1f - Projectile.timeLeft / (float)MAX_TIMELEFT;

	public override void SetDefaults()
	{
		Projectile.timeLeft = MAX_TIMELEFT;
		Projectile.tileCollide = true;
		Projectile.Size = new(16);
		Projectile.friendly = true;
		Projectile.penetrate = 5;
		Projectile.stopsDealingDamageAfterPenetrateHits = true;
		Projectile.usesIDStaticNPCImmunity = true;
		Projectile.idStaticNPCHitCooldown = 9;	
		Projectile.DamageType = ModContent.GetInstance<FlamethrowerClass>();
		Projectile.extraUpdates = 1;

		Projectile.scale = Main.rand.NextFloat(0.9f, 1.1f);
	}

	public override void AI()
	{
		if (++Timer < 5)
		{
			Projectile.timeLeft = MAX_TIMELEFT;
			return;
		}

		Projectile.TryGetOwner(out var player);

		if (Progress < 0.1f)
			Projectile.position += Main.player[Projectile.owner].velocity * (1 - Progress / 0.1f);

		float scale = Projectile.scale;
		Color color;

		if (Progress < 0.15f)
		{
			float interpolant = Progress / 0.15f;
			scale *= MathHelper.Lerp(0.75f, 1f, interpolant);
			color = Color.Lerp(Color.Blue, DrawColor, interpolant);
		}
		else if (Progress < 0.4f)
		{
			float interpolant = (Progress - 0.15f) / 0.25f;
			color = Color.Lerp(DrawColor, Color.Goldenrod, interpolant);
		}
		else
		{
			float interpolant = (Progress - 0.4f) / 0.6f;
			scale *= 1 - interpolant;
			color = Color.Lerp(Color.Goldenrod, Color.OrangeRed, EaseFunction.EaseQuinticOut.Ease(interpolant));
		}

		if (Projectile.timeLeft % 2 == 0)
		{
			for (int i = 0; i < 2; i++)
				ParticleRenderers.UnderSolids.Add(new FlamethrowerParticle(Projectile.Center, Projectile.velocity.RotatedByRandom(0.05f) * Main.rand.NextFloat(0.65f) + player.velocity * (1 - Progress), color, Main.rand.NextFloat(0.1f, 0.15f) * scale, 45, Projectile));

			if (Main.rand.NextBool(4))
			{
				Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(20, 20), DustType, Projectile.velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(1.5f), 150, default, Main.rand.NextFloat(0.75f, 1.5f));

				d.noGravity = true;
				d.noLight = true;
			}			
		}

		if (hazeItem is null)
		{
			hazeItem = new();
			hazeItem.timeActive = 2;
			FlamethrowerHazeHandler.AddItem(hazeItem);
		}
		else
		{
			hazeItem.Position = Projectile.Center;
			hazeItem.timeActive = 2;
			hazeItem.Scale = Projectile.scale * 2;
			hazeItem.Strength = (Progress < 0.5f ? Progress / 0.5f : 1 - (Progress - 0.5f) / 0.5f) * 0.15f;	
		}

		Projectile.velocity *= 0.945f;
	}

	public override bool OnTileCollide(Vector2 oldVelocity)
	{
		Projectile.velocity = new Vector2(oldVelocity.X * 0.99f, 0f);
		return false;
	}

	public override bool PreDraw(ref Color lightColor)
	{
		return false;
	}

	public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
	{
		Projectile.damage = (int)(Projectile.damage * 0.9f);
	}
}

class WeedBurnerHeld : ModProjectile
{
	const int WIND_UP_TIME = 45;

	public bool _dying;

	public int Timer
	{
		get => (int)Projectile.ai[0];
		set => Projectile.ai[0] = value;
	}

	public int UseTime
	{
		get => (int)Projectile.ai[1];
		set => Projectile.ai[1] = value;
	}

	public int AttackTimer
	{
		get => (int)Projectile.ai[2];
		set => Projectile.ai[2] = value;
	}
	public float WindUpProgress => Timer < WIND_UP_TIME ? Timer / (float)WIND_UP_TIME : 1f;
	public WeedBurner Held => Owner.HeldItem.ModItem as WeedBurner;
	public bool CanHold => Held != null && Owner.channel && !Owner.CCed && !Owner.noItems;

	public Vector2 ArmPosition => Owner.RotatedRelativePoint(Owner.MountedCenter, true) + new Vector2(MathHelper.Lerp(24f, 20f, EaseBuilder.EaseCubicOut.Ease(WindUpProgress)), 0f).RotatedBy(Projectile.rotation) + ArmOffset;
	public Vector2 ArmOffset;
	public Vector2 MuzzlePosition => ArmPosition + new Vector2(26f, 6f * Owner.direction).RotatedBy(Projectile.rotation);
	public Player Owner => Main.player[Projectile.owner];

	public override bool? CanDamage() => false;

	public override void SetStaticDefaults()
	{
		Main.projFrames[Type] = 2;
		HeldProjectileSet.HeldProjectile[Type] = true;
	}

	public override void SetDefaults()
	{
		Projectile.width = 60;
		Projectile.height = 34;
		Projectile.friendly = true;
		Projectile.tileCollide = false;
		Projectile.ignoreWater = true;
	}

	public override void AI()
	{
		if (!CanHold && !_dying && Timer > 10f)
		{
			_dying = true;
			Projectile.timeLeft = 10;
		}

		if (AttackTimer > 0)
			AttackTimer--;

		if (Timer == 0f)
		{
			SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/FlamethrowerIgnite") with { Volume = 0.15f, Pitch = 0.1f }, Owner.Center);

			// we would like to run code that deals with the players mouse only on the players client (for multiplayer purposes)
			if (Main.myPlayer == Projectile.owner)
				Projectile.velocity = Owner.DirectionTo(Main.MouseWorld);

			Projectile.rotation = Projectile.velocity.ToRotation();
			Projectile.netUpdate = true;
			UseTime = CombinedHooks.TotalUseTime(Owner.itemTime, Owner, Owner.HeldItem);
		}

		if (!_dying)
		{
			if (WindUpProgress < 1f)
				Dust.NewDustPerfect(MuzzlePosition, DustID.Torch, Main.rand.NextVector2Circular(0.5f, 0.5f), 50, default, Main.rand.NextFloat(2.5f) * WindUpProgress).noGravity = !Main.rand.NextBool(20);
			else
			{
				if (Main.rand.NextBool(3))
				{
					Dust.NewDustPerfect(MuzzlePosition + Main.rand.NextVector2Circular(5f, 5f), DustID.Smoke, -Vector2.UnitY.RotatedByRandom(0.2f) * Main.rand.NextFloat(1.5f),
						240, default, Main.rand.NextFloat(1f, 3f)).noGravity = false;
				}
			}

			if (Timer == WIND_UP_TIME - 1)
			{
				for (int i = 0; i < 10; i++)
				{
					Dust.NewDustPerfect(MuzzlePosition, DustID.Torch, Projectile.velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(2f, 10f),
						50, default, Main.rand.NextFloat(1.5f, 3f)).noGravity = !Main.rand.NextBool(5);

					Dust.NewDustPerfect(MuzzlePosition, DustID.Smoke, Projectile.velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(2.5f),
						240, default, 2.5f).noGravity = false;	
				}

				for (int i = 0; i < 5; i++)
				{
					ParticleRenderers.UnderSolids.Add(new FlamethrowerParticle(MuzzlePosition, Projectile.velocity.RotatedByRandom(0.15f) * Main.rand.NextFloat(6f),
									Color.Blue, Main.rand.NextFloat(0.05f, 0.15f), 45));

				}
			}

			UpdateHeldProjectile();

			Timer++;
			
			if (Timer > 45)
			{
				if (Timer < 75)
					ArmOffset = new Vector2(MathHelper.Lerp(0, -8, EaseBuilder.EaseOutBack().Ease((Timer - 45) / 30f)), 0f).RotatedBy(Projectile.rotation);
				else
					ArmOffset = new Vector2(-8f, 0f).RotatedBy(Projectile.rotation);

				if (Timer % 10 == 0)
					SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/FlamethrowerFire_01") with { MaxInstances = 0, Volume = 0.1f }, Owner.Center);

				if (Timer % UseTime == 0)
				{
					if (!Owner.HasAmmo(Held.Item))
					{
						_dying = true;
						Projectile.timeLeft = 10;
					}
					else
					{
						Owner.PickAmmo(Held.Item, out var projType, out float shootSpeed, out int damage, out float knockBack, out int usedAmmoItemID);

						SoundEngine.PlaySound(SoundID.Item34 with { Volume = 0.5f }, Projectile.Center);
						Projectile.NewProjectile(Owner.GetSource_ItemUse_WithPotentialAmmo(Held.Item, usedAmmoItemID), Owner.Center + new Vector2(0, 8 * Owner.direction).RotatedBy(Projectile.rotation), Projectile.velocity.RotatedByRandom(Held.Info.GetSpread(Owner)) * Main.rand.NextFloat(shootSpeed * 0.75f, shootSpeed), ModContent.ProjectileType<WeedBurnerFlame>(), damage, knockBack);
						AttackTimer = 15;

						for (int i = 0; i < 3; i++)
						{
							Dust.NewDustPerfect(MuzzlePosition, DustID.Smoke, Projectile.velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(1f, 3.5f),
								240, default, 2.5f).noGravity = false;	
						}
					}
				}			
			}
			else if (Timer == 45)
				SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/FlamethrowerFire_02") with { Volume = 0.5f, Pitch = 0.1f }, Owner.Center);
		}
		else
		{
			UpdateHeldProjectile(false, false);
		}
	}

	/// <summary>
	/// Updates the basic variables needed for a held projectile
	/// </summary>
	protected void UpdateHeldProjectile(bool updateTimeleft = true, bool updateVelocity = true)
	{
		Owner.ChangeDir(Projectile.direction);
		Owner.heldProj = Projectile.whoAmI;

		Owner.itemTime = 2;
		Owner.itemAnimation = 2;

		if (updateTimeleft)
			Projectile.timeLeft = 2;

		Projectile.rotation = Projectile.velocity.ToRotation();
		Owner.itemRotation = Utils.ToRotation(Projectile.velocity * Projectile.direction);

		Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.ToRadians(90f));

		Projectile.position = ArmPosition - Projectile.Size * 0.5f;

		if (Main.myPlayer == Projectile.owner && updateVelocity)
		{
			Vector2 oldVelocity = Projectile.velocity;

			Projectile.velocity = Vector2.Lerp(Projectile.velocity, Owner.DirectionTo(Main.MouseWorld), 0.085f);

			if (Projectile.velocity != oldVelocity)
			{
				Projectile.netSpam = 0;
				Projectile.netUpdate = true;
			}
		}

		Projectile.spriteDirection = Projectile.direction;
	}

	public override bool PreDraw(ref Color lightColor)
	{
		var tex = TextureAssets.Projectile[Type].Value;

		var barrelFrame = tex.Frame(1, 2, 0, 0);
		var fuelFrame = tex.Frame(1, 2, 0, 1);

		SpriteEffects spriteEffects = Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

		Vector2 position = ArmPosition - Main.screenPosition;

		float rotation = Projectile.rotation + (spriteEffects == SpriteEffects.FlipHorizontally ? MathHelper.Pi : 0f) * Projectile.spriteDirection;

		float fadeIn = 1f;

		if (Timer < 10f)
			fadeIn = Timer / 10f;
		else if (_dying)
			fadeIn = Projectile.timeLeft / 10f;

		Vector2 barrelShake = Timer > 45 ? Main.rand.NextVector2Circular(0.5f, 0.5f) : Vector2.Zero;
		Vector2 fuelShake = barrelShake;
		
		if (Held.Item.TryGetGlobalItem<FlamethrowerGlobalItem>(out var global))
			if (global.fuelTime > 0)
			{
				float progress = 1 - global.fuelTime / (float)global.maxFuelTime;
				if (progress < 0.33f)
					fuelShake += Main.rand.NextVector2CircularEdge(1f, 1f) * (1 - progress / 0.33f);
			}

		Main.spriteBatch.Draw(tex, position + fuelShake, fuelFrame, lightColor * fadeIn, rotation, fuelFrame.Size() / 2f, Projectile.scale, spriteEffects, 0f);

		Main.spriteBatch.Draw(tex, position + barrelShake, barrelFrame, lightColor * fadeIn, rotation, barrelFrame.Size() / 2f, Projectile.scale, spriteEffects, 0f);
		
		return false;
	}
}
