using Mono.Cecil.Cil;
using MonoMod.Cil;
using ReLogic.Graphics;
using SpiritReforged.Common.ItemCommon.MagazineSystem;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Subclasses.Shotguns;
using System.Reflection.Emit;
using Terraria;
using Terraria.Audio;
using Terraria.UI;
using Terraria.UI.Chat;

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
	public static readonly SoundStyle FuelUseSound = new("SpiritReforged/Assets/SFX/Item/Subclasses/Flamethrowers/FlamethrowerFuelUse");
	private static readonly Dictionary<int, IFlamethrowerWeapon> FlamethrowerByType = [];
	public static bool IsFlamethrower(int itemType, out IFlamethrowerWeapon flameThrower) => FlamethrowerByType.TryGetValue(itemType, out flameThrower);
	public static int MaxFuelTime(Item item) => IsFlamethrower(item.type, out var f) ? f.Info.MaxFuelTime : -1;
	#endregion

	public override bool InstancePerEntity => true;

	public override bool AppliesToEntity(Item entity, bool lateInstantiation) => FlamethrowerByType.ContainsKey(entity.type);

	#region IL
	public override void Load() => IL_ItemSlot.Draw_SpriteBatch_ItemArray_int_int_Vector2_Color += DrawAmmoNumber;
	private void DrawAmmoNumber(ILContext il)
	{
		ILCursor cursor = new(il);

		// this matches a new Vector2(8f, 30f) call in the Utils.DrawColorCodedStringWithShadow() call, and is the only time its used in the function
		if (!cursor.TryGotoNext(MoveType.After, 
			i => i.MatchLdcR4(8f),
			i => i.MatchLdcR4(30f),
			i => i.MatchNewobj(typeof(Vector2))))
		{
			return;
		}

		// This places us right before the call to draw the ammo number, so we can replace it with our own.
		if (!cursor.TryGotoNext(MoveType.Before,
		i => i.MatchCall(typeof(ChatManager), nameof(ChatManager.DrawColorCodedStringWithShadow))))
		{
			return;
		}

		cursor.EmitLdarg1(); // Inventory array from original method call
		cursor.EmitLdarg3(); // Slot from original method call

		cursor.Remove();
		cursor.EmitDelegate(DrawFlamethrowerAmmoNumber);
	}

	/// This method signature matches exactly to <see cref="ChatManager.DrawColorCodedStringWithShadow(SpriteBatch, DynamicSpriteFont, string, Vector2, Color, Color, float, Vector2, Vector2, float, float)"/>
	/// However, we push two additional variables in the IL editing above to obtain the item instance
	/// <param name="inventory">the inventory array, </param>, and <param name="index">and the index</param>
	private static Vector2 DrawFlamethrowerAmmoNumber(SpriteBatch spriteBatch, DynamicSpriteFont font, string text, Vector2 position, Color baseColor, float rotation, Vector2 origin, Vector2 baseScale, float maxWidth, float spread, Item[] inventory, int index)
	{
		Item item = inventory[index];

		if (item.ModItem is IFlamethrowerWeapon weapon)
		{
			if (item.TryGetGlobalItem<FlamethrowerGlobalItem>(out var global))
			{
				if (global.fuelTime > 0 && global.maxFuelTime > 0)
				{
					Texture2D bloom = AssetLoader.LoadedTextures["Bloom"].Value;

					Vector2 textSize = font.MeasureString(text) * baseScale;
					Vector2 center = position + textSize * 0.5f;

					float progress = 1 - global.fuelTime / (float)global.maxFuelTime;
					 
					spriteBatch.Draw(bloom, center, null, Color.Red.Additive() * (1 - progress) * 0.5f, 0f, bloom.Size() / 2, new Vector2(baseScale.X * 2, baseScale.Y) * 0.3f, SpriteEffects.None, 0f);
					spriteBatch.Draw(bloom, center, null, Color.Yellow.Additive() * (1 - progress) * 0.35f, 0f, bloom.Size() / 2, new Vector2(baseScale.X * 2, baseScale.Y) * 0.2f, SpriteEffects.None, 0f);

					Color c = Color.Lerp(Color.OrangeRed, baseColor, progress);

					if (progress < 0.33f)
						position += Main.rand.NextVector2Circular(1.5f, 1.5f) * (1 - progress / 0.33f);

					return ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, position, c, rotation, origin, baseScale, maxWidth, spread);
				}
			}
		}

		// vanilla drawing
		return ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, position, baseColor, rotation, origin, baseScale, maxWidth, spread);
	}

	#endregion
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
				SoundEngine.PlaySound(FuelUseSound with { Volume = 0.75f }, player.Center);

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