using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Subclasses.Shotguns;
using Terraria;

namespace SpiritReforged.Common.Subclasses.Flamethrowers;

/// <summary>
/// Denotes a weapon as a flamethrower
/// </summary>
public interface IFlamethrowerWeapon
{
	/// <summary>
	/// Info related to the Flamethrower Weapon
	/// </summary>
	/// <param name="MaxFuelTime">How long (in ticks) the Flamethrower has fuel before needing to consume ammo again. Effected by ammo</param>
	/// <param name="Spread">The maximum spread of flames fired by the flamethrower. Needs to be accounted for in <see cref="ModItem.Shoot(Player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo, Vector2, Vector2, int, int, float)"/></param>
	public readonly record struct FlamethrowerInfo(int MaxFuelTime, float Spread) 
	{
		/// <summary> Gets <see cref="Spread"/> with respect to player buffs. </summary>
		public readonly float GetSpread(Player player) => player.GetModPlayer<StatsPlayer>().Inaccuracy.ApplyTo(Spread);
	}

	public FlamethrowerInfo Info { get; }
}

public class FlamethrowerGlobalItem : GlobalItem
{
	#region static
	private static readonly Dictionary<int, IFlamethrowerWeapon> FlamethrowerByType = [];
	public static bool IsFlamethrower(int itemType, out IFlamethrowerWeapon flameThrower) => FlamethrowerByType.TryGetValue(itemType, out flameThrower);
	public static int MaxFuelTime(Item item) => IsFlamethrower(item.type, out var f) ? f.Info.MaxFuelTime : -1;
	#endregion

	public override bool InstancePerEntity => true;

	public override bool AppliesToEntity(Item entity, bool lateInstantiation) => FlamethrowerByType.ContainsKey(entity.type);

	public int fuelTime;
	public int maxFuelTime;

	public override void SetStaticDefaults() //Register all interface types during content loading
	{
		foreach (ModItem modItem in ModContent.GetContent<ModItem>())
		{
			if (modItem is IFlamethrowerWeapon iFlamethrower)
				FlamethrowerByType.Add(modItem.Type, iFlamethrower);
		}
	}

	public override void OnConsumeAmmo(Item weapon, Item ammo, Player player)
	{
		if (IsFlamethrower(weapon.type, out var f))
		{
			float multiplier = 1f;

			if (ammo.ModItem is IFlamethrowerAmmo flameAmmo)
				multiplier = flameAmmo.FuelMultiplier;

			if (fuelTime <= 0)
			{
				fuelTime = (int)(f.Info.MaxFuelTime * multiplier);
				maxFuelTime = fuelTime;
			}		
		}
	}

	// Only consume ammo when we don't have any fuel time
	public override bool CanConsumeAmmo(Item weapon, Item ammo, Player player) => fuelTime <= 0;

	public override void UpdateInventory(Item item, Player player)
	{
		if (fuelTime > 0)
			fuelTime--;
	}
}