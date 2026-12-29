using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PrimitiveRendering;
using SpiritReforged.Common.PrimitiveRendering.Trail_Components;
using SpiritReforged.Common.PrimitiveRendering.Trails;
using SpiritReforged.Common.Subclasses.Flamethrowers;
using SpiritReforged.Common.Subclasses.Shotguns;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using SpiritReforged.Content.Underground.Tiles;
using Terraria.Audio;
using static tModPorter.ProgressUpdate;

namespace SpiritReforged.Content.Forest.Ammo;

public class Napalm : ModItem, IFlamethrowerAmmo
{
	public Color TintColor => new(255, 207, 0);
	public int DustType => DustID.YellowTorch;

	public float FuelMultiplier => 1.75f;

	public override void SetDefaults()
	{
		Item.DefaultToFlamethrowerAmmo();
		Item.rare = ItemRarityID.Blue;
		Item.damage = 5;
	}

	void IFlamethrowerAmmo.FlameUpdate(Projectile projectile)
	{
		Tile tile = Framing.GetTileSafely((int)projectile.Center.X / 16, (int)projectile.Center.Y / 16);

		// platform check
		if (tile.HasTile && tile.BlockType == BlockType.Solid && Main.tileSolidTop[tile.TileType])
			SpawnNapalm(projectile);
	}

	void IFlamethrowerAmmo.OnFlameTileCollide(Projectile projectile, Vector2 oldVelocity) => SpawnNapalm(projectile);

	static void SpawnNapalm(Projectile projectile)
	{
		if (Main.player[projectile.owner].GetModPlayer<NapalmPlayer>().cooldown > 0)
			return;

		SoundEngine.PlaySound(new SoundStyle("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/FlamethrowerFire_01") with { Volume = 1f, PitchVariance = 0.2f }, projectile.Center);

		Main.player[projectile.owner].GetModPlayer<NapalmPlayer>().cooldown = NapalmPlayer.MAX_COOLDOWN;

		if (Main.myPlayer == projectile.owner)
			Projectile.NewProjectile(projectile.GetSource_FromThis(), projectile.Center, Main.rand.NextVector2Circular(0.25f, 0.25f), ModContent.ProjectileType<NapalmProjectile>(), 20, 0f, projectile.owner);

		for (int i = 0; i < 12; i++)
		{
			Dust.NewDustPerfect(projectile.Center, DustID.Torch, Main.rand.NextVector2Circular(7f, 7f), 0, default, Main.rand.NextFloat(2f, 3f)).noGravity = true;
		}
	}

	void IFlamethrowerAmmo.OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone) => target.AddBuff(BuffID.OnFire, 180);

	public override void AddRecipes() => CreateRecipe(50).AddIngredient(ItemID.PinkGel, 50).AddIngredient<Gasoline>(5).AddTile(TileID.Bottles).Register();
}

class NapalmPlayer : ModPlayer
{
	public const int MAX_COOLDOWN = 180;

	public int cooldown;

	public override void ResetEffects()
	{
		if (cooldown > 0)
			cooldown--;
	}
}

class NapalmProjectile : ModProjectile
{
	private const int MAX_TIMELEFT = 750;

	public bool HitTile
	{
		get => Projectile.ai[1] == 1;
		set => Projectile.ai[1] = value ? 1 : 0;
	}

	public override string Texture => AssetLoader.EmptyTexture;

	public override void SetDefaults()
	{
		Projectile.Size = new(4);
		Projectile.tileCollide = true;
		Projectile.friendly = true;
		Projectile.DamageType = ModContent.GetInstance<FlamethrowerClass>();
		Projectile.penetrate = 10;
		Projectile.usesLocalNPCImmunity = true;
		Projectile.localNPCHitCooldown = 10;
		Projectile.timeLeft = MAX_TIMELEFT;
		Projectile.extraUpdates = 1;

		Projectile.scale = Main.rand.NextFloat(1.5f, 2f);
	}

	public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
	{
		fallThrough = false;
		return true;
	}

	public override bool PreAI()
	{
		if (HitTile)
		{
			if (Projectile.ai[2] < 10)
				Projectile.ai[2]++;

			Projectile.timeLeft--;

			float progress = Projectile.timeLeft / (float)MAX_TIMELEFT;

			Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
				DustID.Torch, Main.rand.NextVector2Circular(1.5f, 1.5f) * progress, 0, default, Main.rand.NextFloat(2.85f) * progress * Projectile.scale).noGravity = true;

			if (Main.rand.NextBool(20))
				Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
					DustID.Torch, Main.rand.NextVector2Circular(2.5f, 2.5f) * progress, 0, default, Main.rand.NextFloat(1.45f) * progress * Projectile.scale).noGravity = false;

			if (Main.rand.NextBool(3))
				ParticleRenderers.UnderSolids.Add(new FlamethrowerParticle(Projectile.Center + Main.rand.NextVector2Circular(5f, 1f), -Vector2.UnitY * Main.rand.NextFloat(3f) * progress, Color.Lerp(Color.Red, Color.Orange, progress), Main.rand.NextFloat(0.04f, 0.07f) * Projectile.scale * progress, 45));

			return false;
		}

		return true;
	}

	public override void AI()
	{
		Projectile.ai[0]++;

		if (Projectile.ai[0] > 20)
		{
			Projectile.velocity.Y += 0.04f;
			Projectile.velocity.X *= 0.99f;
		}

		if (Projectile.ai[0] < 40)
		{
			float progress = 1 - Projectile.ai[0] / 40f;

			ParticleRenderers.OverSolids.Add(new CompositeSmoke(Projectile.Center, -Vector2.UnitY * Main.rand.NextFloat(2f), Color.Lerp(Color.Black, Color.DarkGray, progress) * progress, 35)
			{
				Variant = CompositeSmoke.SmallVariant
			});
		}

		if (Projectile.ai[0] < 80)
		{
			float progress = 1 - Projectile.ai[0] / 80f;

			Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(25f, 25f), DustID.Smoke, -Projectile.velocity * Main.rand.NextFloat(), 240, default, Main.rand.NextFloat(3f) * Projectile.scale * progress);
		}

		ParticleRenderers.UnderSolids.Add(new FlamethrowerParticle(Projectile.Center + Main.rand.NextVector2Circular(5f, 5f) + Projectile.velocity, -Projectile.velocity * Main.rand.NextFloat(0.33f), Color.Orange, Main.rand.NextFloat(0.04f, 0.07f) * Projectile.scale, 45));

		Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(4f, 4f), DustID.Torch, Main.rand.NextVector2Circular(0.5f, 0.5f), 0, default, Main.rand.NextFloat(0.5f, 2f) * Projectile.scale).noGravity = true;
	}

	public override bool OnTileCollide(Vector2 oldVelocity)
	{
		if (!HitTile)
		{
			HitTile = true;
			Projectile.position += oldVelocity;
			Projectile.velocity *= 0;

			Projectile.Resize(40, 40);
		}

		return false;
	}

	public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => target.AddBuff(BuffID.OnFire, 240);

	public override bool PreDraw(ref Color lightColor) => false;
}