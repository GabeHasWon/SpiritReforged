using Terraria.DataStructures;

namespace SpiritReforged.Content.Asteroids;

/// <summary> Represents a modifier for an item. </summary>
public abstract class Modifier(string identifier = null)
{
	public readonly string Identifier = identifier;

	public int Type { get; internal set; }

	public virtual void OnApply(Item item) { }
	public virtual void OnShoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) { }
}