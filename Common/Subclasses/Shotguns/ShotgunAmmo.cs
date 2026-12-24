using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Forest.Ammo;
using SpiritReforged.Content.Particles;
using Terraria.DataStructures;

namespace SpiritReforged.Common.Subclasses.Shotguns;

public readonly record struct StatModifiers
{
	public readonly StatModifier ShotCount;
	public readonly StatModifier ShotSpread;

	/// <summary> Creates a new instance designed for modifying existing stats. </summary>
	public StatModifiers(StatModifier ShotCount, StatModifier ShotSpread)
	{
		this.ShotCount = ShotCount;
		this.ShotSpread = ShotSpread;
	}

	/// <summary> Creates a new instance designed for initializing base stats. </summary>
	public StatModifiers(int ShotCount, float ShotSpread)
	{
		this.ShotCount = new StatModifier(ShotCount, 1);
		this.ShotSpread = new StatModifier(ShotSpread, 1);
	}

	public readonly int GetShotCount(Player player, params StatModifiers[] additionalModifiers)
	{
		StatModifier initial = ShotCount;

		for (int i = 0; i < additionalModifiers.Length; i++)
			initial = initial.CombineWith(additionalModifiers[i].ShotCount);

		return (int)player.GetModPlayer<StatsPlayer>().ShotCount.CombineWith(initial).ApplyTo(1);
	}

	public readonly float GetShotSpread(Player player, params StatModifiers[] additionalModifiers)
	{
		StatModifier initial = ShotSpread;

		for (int i = 0; i < additionalModifiers.Length; i++)
			initial = initial.CombineWith(additionalModifiers[i].ShotSpread);

		return player.GetModPlayer<StatsPlayer>().Inaccuracy.CombineWith(initial).ApplyTo(1);
	}
}

public interface IShotgunAmmo
{
	public string Texture { get; } //Shortcut for ModItem.Texture

	public StatModifiers Modifiers { get; }

	/// <summary> Called for <b>EVERY</b> shot according to <see cref="Modifiers"/> when <paramref name="item"/> is fired.<para/>
	/// Can be used to create shoot effects unique to this ammo item. <see cref="Modifiers"/> should be used to retrieve shot counts and spread if needed. </summary>
	/// <param name="item"> The item that created the projectile. </param>
	/// <param name="player"> The player who created the projectile. </param>
	/// <param name="source"> The entity source. </param>
	/// <param name="position"> The spawn position. </param>
	/// <param name="velocity"> The velocity of the projectile, automatically adjusted by spread. </param>
	/// <param name="type"> The type of projectile. </param>
	/// <param name="damage"> The projectile damage. </param>
	/// <param name="knockback"> The projectile knockback. </param>
	/// <param name="index"> The index of projectile created (by zero) relative to <see cref="StatModifiers.GetShotCount"/>. </param>
	public Projectile OnShoot(Item item, Player player, IEntitySource source, Vector2 position, Vector2 velocity, int type, int damage, float knockback, int index);
}

/// <summary> See <see cref="Shotgun"/>. </summary>
[ReinitializeDuringResizeArrays]
public class ShotgunGlobalItem : GlobalItem
{
	/// <summary> The shotgun stats of this item. <para/>Only necessary for vanilla or other modded types to exhibit shotgun behaviour.<br/>Modded items may dynamically call <see cref="ShotgunShoot"/> instead.</summary>
	public static readonly (float countStat, float spreadStat)?[] Shotgun = ItemID.Sets.Factory.CreateNamedSet(nameof(Shotgun)).Description("Whether this item will be considered a shotgun and uses shotgun stats").RegisterCustomSet<(float countStat, float spreadStat)?>(null);

	public override bool AppliesToEntity(Item entity, bool lateInstantiation) => Shotgun[entity.type] != null;

	public override void SetStaticDefaults() //Set vanilla shotgun defaults
	{
		Shotgun[ItemID.Boomstick] = (1f, 1f);
		Shotgun[ItemID.QuadBarrelShotgun] = (1.5f, 1.5f);
		Shotgun[ItemID.OnyxBlaster] = (1f, 0.8f);
		Shotgun[ItemID.Shotgun] = (1f, 1f);
		Shotgun[ItemID.TacticalShotgun] = (1f, 0.65f);
	}

	public override void SetDefaults(Item entity)
	{
		if (entity.type < ItemID.Count && Shotgun[entity.type] != null) //Force all vanilla shotguns to use the appropriate ammo type
		{
			entity.DamageType = ModContent.GetInstance<ShotgunClass>();
			entity.useAmmo = ModContent.ItemType<Shot>();
			entity.shoot = ModContent.ProjectileType<ShotProjectile>();
		}
	}

	public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		if (item.type < ItemID.Count && Shotgun[item.type] != null)
		{
			StatModifiers modifiers = ConvertToModifiers(Shotgun[item.type].Value);
			Projectile[] projectiles = ShotgunShoot(modifiers, source, position, velocity, type, damage, knockback);

			if (projectiles.Length > 0 && ContentSamples.ItemsByType[source.AmmoItemIdUsed].ModItem is IShotgunAmmo ammo)
			{
				Vector2 normalized = velocity.SafeNormalize(Vector2.UnitX);
				Vector2 shellPos = position + new Vector2(item.width / 2, -8 * player.direction).RotatedBy(velocity.ToRotation());

				ParticleRenderers.OverPlayers.Add(new ShotgunShellParticle(shellPos, -normalized * Main.rand.NextFloat(3f, 5f) - Vector2.UnitY * Main.rand.NextFloat(2f), 1f, 60, ammo));

				for (int i = 0; i < 4; i++)
					Dust.NewDustPerfect(shellPos, DustID.Torch, -normalized * Main.rand.NextFloat(3f, 5f) - Vector2.UnitY * Main.rand.NextFloat(2f), 0, default, Main.rand.NextFloat(2f));
			}

			return false;
		}

		return true;
	}

	/// <summary> Converts a tuple value used by <see cref="Shotgun"/> to <see cref="StatModifiers"/>. </summary>
	public static StatModifiers ConvertToModifiers((float, float) tupleValue) => new(new StatModifier(tupleValue.Item1, 1), new StatModifier(tupleValue.Item2, 1));

	/// <summary> Shoots a spread of projectile indicated by the provided <paramref name="itemStats"/>. </summary>
	/// <param name="itemStats"></param>
	/// <param name="source"></param>
	/// <param name="position"></param>
	/// <param name="velocity"></param>
	/// <param name="type"></param>
	/// <param name="damage"></param>
	/// <param name="knockback"></param>
	/// <returns></returns>
	public static Projectile[] ShotgunShoot(StatModifiers itemStats, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		Player player = source.Player;
		Item item = source.Item;
		List<Projectile> projectiles = [];

		if (ContentSamples.ItemsByType[source.AmmoItemIdUsed].ModItem is IShotgunAmmo ammo)
		{
			StatModifiers ammoStats = ammo.Modifiers;
			//Vector2 shellPos = position + new Vector2(item.width / 2, -8 * player.direction).RotatedBy(velocity.ToRotation());

			for (int i = 0; i < Math.Max(ammoStats.GetShotCount(player, itemStats), 1); i++)
				projectiles.Add(ammo.OnShoot(item, player, source, position, velocity, type, damage, knockback, i));

			//ParticleRenderers.OverPlayers.Add(new ShotgunShellParticle(shellPos,
			//	-Vector2.Normalize(velocity) * Main.rand.NextFloat(3f, 5f) - Vector2.UnitY * Main.rand.NextFloat(2f), 1f, 60, ammo));
		}

		return projectiles.ToArray();
	}
}

public class ShotgunProjectileLoader : ModSystem
{
	public static readonly Dictionary<int, IShotgunAmmo> AmmoByProjectileType = [];

	public override void PostSetupContent()
	{
		foreach (ModItem modItem in Mod.GetContent<ModItem>())
		{
			if (modItem is IShotgunAmmo iShotgunAmmo)
				AmmoByProjectileType.TryAdd(modItem.Item.shoot, iShotgunAmmo);
		}
	}
}