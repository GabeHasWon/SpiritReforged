using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Forest.Ammo;
using SpiritReforged.Content.Particles;
using SpiritReforged.Content.Underground.Tiles;
using Terraria.Audio;
using static tModPorter.ProgressUpdate;

namespace SpiritReforged.Content.Desert.Ammo;

public class Petroleum : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(255, 175, 62);
	public int DustType => DustID.Torch;

	public float FuelMultiplier => 2.25f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Blue;
		Item.damage = 2;
	}

	void IFlamethrowerAmmo.FlameUpdate(Projectile projectile)
	{
		if (Main.rand.NextBool(10))
			Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(projectile.width, projectile.height), DustID.Smoke, projectile.velocity.RotatedByRandom(0.33f) * Main.rand.NextFloat(0.5f), 240, default, Main.rand.NextFloat(2f, 4f) * projectile.scale);
	}

	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		target.AddBuff(BuffID.OnFire, 240);
		if (Main.rand.NextBool(5))
		{
			SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/PetroleumHit") with { Volume = 0.3f, PitchVariance = 0.2f }, projectile.Center);
			SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/PetroleumCrackle") with { Volume = 0.2f,}, projectile.Center);

			Vector2 pos = projectile.Center + Main.rand.NextVector2CircularEdge(20, 20);

			if (Main.myPlayer == projectile.owner)
				Projectile.NewProjectile(projectile.GetSource_FromThis(), pos, Vector2.Zero, ModContent.ProjectileType<PetroleumCrackle>(), 15, 0f, projectile.owner);

			ParticleRenderers.UnderProjectiles.Add(new TexturedPulseCircle(pos, Color.Orange.Additive(), Color.OrangeRed, 0.8f, 60, 30, "Smoke", Vector2.One, EaseFunction.EaseQuinticOut)
			{ Angle = Main.rand.NextFloat(MathHelper.TwoPi) });

			for (int i = 0; i < 12; i++)
			{
				Dust.NewDustPerfect(pos, DustID.Torch, Main.rand.NextVector2Circular(8f, 8f), 0, default, Main.rand.NextFloat(1f, 2f)).noGravity = true;

				Dust.NewDustPerfect(pos, DustID.Smoke, Main.rand.NextVector2Circular(8f, 8f), 200, default, Main.rand.NextFloat(1f, 2f)).noGravity = true;

				ParticleRenderers.OverSolids.Add(new CompositeSmoke(pos + Main.rand.NextVector2Circular(20f, 20f), -Vector2.UnitY * Main.rand.NextFloat(1.5f), Color.LightGray * 0.5f, Main.rand.Next(40, 100))
				{
					Variant = CompositeSmoke.SmallVariant
				});
			}
					
			for (int i = 0; i < 8; i++)
			{
				Vector2 velocity = Main.rand.NextVector2Circular(6f, 6f);

				ParticleRenderers.UnderProjectiles.Add(new SparkParticle(pos, velocity - Vector2.UnitY * 3, Color.Lerp(Color.DarkOrange, Color.Orange, Main.rand.NextFloat()), 0.75f, Main.rand.Next(40, 90), SparkUpdate, false, false));

				ParticleRenderers.UnderProjectiles.Add(new SparkParticle(pos, velocity, Color.Lerp(Color.Red, Color.Orange, Main.rand.NextFloat()), 0.65f, Main.rand.Next(20, 50), AltSparkUpdate, false, false));
			}

			static void SparkUpdate(Particle p)
			{
				p.Velocity *= 0.975f;
				p.Velocity.Y += 0.3f;
			}

			static void AltSparkUpdate(Particle p)
			{
				p.Velocity *= 0.925f;
			}
		}
	}

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.FossilOre, 5).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}

class PetroleumCrackle : ModProjectile
{
	public override string Texture => AssetLoader.EmptyTexture;

	public override void SetDefaults()
	{
		Projectile.Size = new(40);
		Projectile.tileCollide = false;
		Projectile.friendly = true;
		Projectile.DamageType = ModContent.GetInstance<FlamethrowerClass>();
		Projectile.penetrate = -1;
		Projectile.usesLocalNPCImmunity = true;
		Projectile.localNPCHitCooldown = -1;
		Projectile.timeLeft = 10;
	}

	public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
	{
		for (int i = 0; i < 5; i++)
		{
			Dust.NewDustPerfect(target.Center + Main.rand.NextVector2Circular(target.width, target.height), DustID.Torch, -Vector2.UnitY * Main.rand.NextFloat(5f), 0, default, Main.rand.NextFloat(1f, 2f)).noGravity = true;
			
			Dust.NewDustPerfect(target.Center + Main.rand.NextVector2Circular(target.width, target.height), DustID.Smoke, -Vector2.UnitY * Main.rand.NextFloat(5f), 150, default, Main.rand.NextFloat(1f, 2f)).noGravity = true;
		}
	}
}