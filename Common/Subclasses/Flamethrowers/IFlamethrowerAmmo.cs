using Terraria.DataStructures;

namespace SpiritReforged.Common.Subclasses.Flamethrowers;
public interface IFlamethrowerAmmo
{
	/// <summary>
	/// Used to tint the color of projectiles when used with this ammo
	/// </summary>
	public Color TintColor { get; }

	/// <summary>
	/// Dust ID used for particle emission
	/// </summary>
	public int DustType { get;  }

	/// <summary>
	/// Fuel Time multiplier
	/// </summary>
	public float FuelMultiplier { get; }

	public virtual void OnFlameHit(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone) { }
	public virtual void OnFlameTileCollide(Projectile projectile, Vector2 oldVelocity) { }
	public virtual void OnFlameDeath(Projectile projectile, int timeLeft) { }
	public virtual void FlameUpdate(Projectile projectile) { }
}

/// <summary>
/// Denotes a projectile as a flamethrower projectile.
/// </summary>
public interface IFlamethrowerProjectile { }

public class FlamethrowerAmmoGlobalProjectile : GlobalProjectile
{
	#region static
	private static readonly Dictionary<int, IFlamethrowerProjectile> ProjectilesByType = [];
	private static readonly Dictionary<int, IFlamethrowerAmmo> AmmosByType = []; // this should be fine to store here
	public static bool IsFlameProjectile(int projectileType, out IFlamethrowerProjectile p) => ProjectilesByType.TryGetValue(projectileType, out p);
	public static bool HasFlameAmmo(int itemType, out IFlamethrowerAmmo a) => AmmosByType.TryGetValue(itemType, out a);
	#endregion

	internal int ammoType = -1;

	public override bool InstancePerEntity => true;

	public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => ProjectilesByType.ContainsKey(entity.type);

	public override void SetStaticDefaults() //Register all interface types during content loading
	{
		foreach (ModProjectile modProjectile in ModContent.GetContent<ModProjectile>())
		{
			if (modProjectile is IFlamethrowerProjectile p)
				ProjectilesByType.Add(modProjectile.Type, p);
		}

		foreach (ModItem modItem in ModContent.GetContent<ModItem>())
		{
			if (modItem is IFlamethrowerAmmo ammo)
				AmmosByType.Add(modItem.Type, ammo);
		}
	}

	public override Color? GetAlpha(Projectile projectile, Color lightColor)
	{
		if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
			return flameAmmo.TintColor;

		return Color.Orange; // Orange is the default (Used for Gel)
	}

	public override void OnSpawn(Projectile projectile, IEntitySource source)
	{
		if (source is EntitySource_ItemUse_WithAmmo ammoSource) // store ammo type
		{
			ammoType = ammoSource.AmmoItemIdUsed;
			if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
				projectile.localAI[0] = flameAmmo.DustType; // Can be used by IFlamethrowerProjectiles to spawn dusts
			else
				projectile.localAI[0] = DustID.Torch; // Torch by default (Gel)
		}
	}

	public override void AI(Projectile projectile)
	{
		if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
			flameAmmo.FlameUpdate(projectile);
	}

	public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
			flameAmmo.OnFlameHit(projectile, target, hit, damageDone);
		else if (ammoType == ItemID.Gel) // Gel ammo inflicts On Fire!
			target.AddBuff(BuffID.OnFire, 60);
	}

	public override bool OnTileCollide(Projectile projectile, Vector2 oldVelocity)
	{
		if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
			flameAmmo.OnFlameTileCollide(projectile, oldVelocity);

		return base.OnTileCollide(projectile, oldVelocity);
	}

	public override void OnKill(Projectile projectile, int timeLeft)
	{
		if (HasFlameAmmo(ammoType, out IFlamethrowerAmmo flameAmmo))
			flameAmmo.OnFlameDeath(projectile, timeLeft);
	}
}
