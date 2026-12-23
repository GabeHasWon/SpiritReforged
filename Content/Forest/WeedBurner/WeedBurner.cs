using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace SpiritReforged.Content.Forest.WeedBurner;
public class WeedBurner : ModItem, IFlamethrowerWeapon
{
	const int MAX_WINDUP_TIME = 30;

	public IFlamethrowerWeapon.FlamethrowerInfo Info => new(60, 0.05f);

	private int _windUpTime;
	private float _lastRotation;
	private float WindUpProgress => _windUpTime / (float)MAX_WINDUP_TIME;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrower(5, 12);
		Item.Size = new(60, 34);
		Item.rare = ItemRarityID.Blue;
		Item.damage = 9;
		Item.knockBack = 0.5f;
		Item.UseSound = null;
	}

	public override void UseStyle(Player player, Rectangle heldItemFrame)
	{
		float rot = 0;
		if (player.whoAmI == Main.myPlayer)
			rot = player.AngleTo(Main.MouseWorld);

		if (WindUpProgress < 1f)
			Dust.NewDustPerfect(player.Center + new Vector2(MathHelper.Lerp(44, 40, WindUpProgress), 6 * player.direction).RotatedBy(rot), DustID.Torch, Main.rand.NextVector2Circular(0.5f, 0.5f), 50, default, Main.rand.NextFloat(2.5f) * WindUpProgress).noGravity = !Main.rand.NextBool(20);
		else
		{
			if (Main.rand.NextBool(3))
			{
				Dust.NewDustPerfect(player.Center + new Vector2(40, 6 * player.direction).RotatedBy(rot) + Main.rand.NextVector2Circular(5f, 5f), DustID.Smoke, -Vector2.UnitY.RotatedByRandom(0.2f) * Main.rand.NextFloat(1.5f),
					240, default, Main.rand.NextFloat(1f, 3f)).noGravity = false;
			}		
		}

		if (_windUpTime == MAX_WINDUP_TIME - 1)
		{
			for (int i = 0; i < 10; i++)
			{
				Dust.NewDustPerfect(player.Center + new Vector2(40, 6 * player.direction).RotatedBy(rot), DustID.Torch, rot.ToRotationVector2().RotatedByRandom(0.5f) * Main.rand.NextFloat(2f, 10f),
					50, default, Main.rand.NextFloat(1.5f, 3f)).noGravity = !Main.rand.NextBool(5);

				Dust.NewDustPerfect(player.Center + new Vector2(40, 6 * player.direction).RotatedBy(rot), DustID.Smoke, rot.ToRotationVector2().RotatedByRandom(0.5f) * Main.rand.NextFloat(2.5f),
					240, default, 2.5f).noGravity = false;
			}
		}
	}

	public override void HoldItem(Player player)
	{
		if (player.ItemAnimationActive)
		{
			if (_windUpTime < MAX_WINDUP_TIME)
				_windUpTime++;
		}
		else if (_windUpTime > 0)
			_windUpTime = 0;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		drawData.position += new Vector2(MathHelper.Lerp(-20f, -24, EaseBuilder.EaseCircularInOut.Ease(WindUpProgress)) * drawInfo.drawPlayer.direction, 0f).RotatedBy(drawData.rotation);

		return true;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		if (_windUpTime >= MAX_WINDUP_TIME)
		{
			Projectile.NewProjectile(source, player.Center + new Vector2(8, 8 * player.direction).RotatedBy(velocity.ToRotation()), velocity.RotatedByRandom(Info.GetSpread(player)), ModContent.ProjectileType<WeedBurnerFlame>(), damage, knockback);
			SoundEngine.PlaySound(SoundID.Item34, position);
		}

		return false;
	}

	public override ModItem Clone(Item newEntity)
	{
		(newEntity.ModItem as WeedBurner)._windUpTime = _windUpTime;

		return newEntity.ModItem;
	}
}

public class WeedBurnerFlame : ModProjectile, IFlamethrowerProjectile
{
	public override string Texture => AssetLoader.EmptyTexture;

	public Color DrawColor => Projectile.GetAlpha(Color.White);

	public float Progress => 1f - Projectile.timeLeft / 45f;

	public override void SetDefaults()
	{
		Projectile.timeLeft = 45;
		Projectile.tileCollide = true;
		Projectile.Size = new(30);
		Projectile.friendly = true;
		Projectile.penetrate = 5;
		Projectile.stopsDealingDamageAfterPenetrateHits = true;
		Projectile.usesIDStaticNPCImmunity = true;
		Projectile.idStaticNPCHitCooldown = 9;
		Projectile.DamageType = ModContent.GetInstance<FlamethrowerClass>();

		Projectile.scale = Main.rand.NextFloat(0.9f, 1.1f);
	}

	public override void AI()
	{
		Projectile.TryGetOwner(out var player);

		if (Progress < 0.5f)
			Projectile.position += Main.player[Projectile.owner].velocity * (1 - Progress / 0.5f);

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
			for (int i = 0; i < 2; i++)
				ParticleRenderers.UnderSolids.Add(new FlamethrowerParticle(Projectile.Center, Projectile.velocity.RotatedByRandom(0.05f) * Main.rand.NextFloat(0.85f) + player.velocity * (1 - Progress), color, Main.rand.NextFloat(0.1f, 0.15f) * scale, 45, Projectile));

		Projectile.velocity *= 0.95f;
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

	}
}
