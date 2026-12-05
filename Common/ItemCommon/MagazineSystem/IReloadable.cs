using SpiritReforged.Common.Misc;
using SpiritReforged.Common.PlayerCommon;
using SpiritReforged.Common.Visuals;
using Terraria.Audio;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;

namespace SpiritReforged.Common.ItemCommon.MagazineSystem;

/// <summary> Denotes an item that has a magazine and can be reloaded. </summary>
public interface IReloadable
{
	public enum ReloadContext { Started, Ended, Running }

	public readonly record struct MagazineInfo(int FullCapacity, int ReloadDuration, bool ManualReload = true, int IdleReloadDelay = 360, float MinPitch = 0f, float MaxPitch = 1f)
	{
		/// <summary> Gets <see cref="FullCapacity"/> with respect to player buffs. </summary>
		public readonly int GetFullCapacity(Player player) => (int)player.GetModPlayer<MagazinePlayer>().magazineScale.ApplyTo(FullCapacity);

		/// <summary> Gets <see cref="ReloadDuration"/> with respect to player buffs. </summary>
		public readonly int GetReloadDuration(Player player) => (int)player.GetModPlayer<MagazinePlayer>().reloadLength.ApplyTo(ReloadDuration);
	}

	public MagazineInfo Magazine { get; }

	/// <summary>
	/// Optional hook for playing pitch-shifted or randomized shoot audio without conflicting with vanilla <see cref="Item.UseSound"/>.
	/// Leave <see cref="Item.UseSound"/> null if you play the gunshot here.
	/// <param name="item">The item being used.</param>
	/// <param name="player">The player using the item.</param>
	/// <param name="magazineProgress">The progress of the magazine (0-1), typically used for pitching up / down.</param>
	/// </summary>
	public void PlayShootSound(Item item, Player player, float magazineProgress) { }

	public void DrawInterface(Item item, SpriteBatch spriteBatch) { }

	/// <summary> Runs while this item is being reloaded. <paramref name="context"/> can be used to check whether the reload process has just started, ended, or otherwise. </summary>
	/// <param name="item"> The item being reloaded. </param>
	/// <param name="player"> The player reloading the item. </param>
	/// <param name="context"> The phase this reload process is currently in. </param>
	public void OnReload(Item item, Player player, ReloadContext context)
	{
		if (context == ReloadContext.Ended && item.TryGetGlobalItem(out ReloadableGlobalItem global))
			global.capacity = Magazine.GetFullCapacity(player);
	}
}

public class ReloadableGlobalItem : GlobalItem
{
	#region static
	private static readonly Dictionary<int, IReloadable> MagazineByType = [];

	public static readonly SoundStyle EmptyMagazineSound = new("SpiritReforged/Assets/SFX/Item/EmptyMagazine");

	public static bool HasMagazine(int itemType, out IReloadable iReloadable) => MagazineByType.TryGetValue(itemType, out iReloadable);
	#endregion

	public override bool InstancePerEntity => true;

	public int LastDirection => Math.Sign(LastRotation.ToRotationVector2().X);

	public float LastRotation { get; private set; }
	/// <summary> Whether ammo was consumed after a given use. </summary>
	public bool ConsumedAmmo { get; private set; }

	public bool IsReloading(Player player) => !player.ItemAnimationActive && reloadTime > 0;

	public int capacity;
	public int reloadTime;

	/// <summary> Background reload time used for inventory reloading. </summary>
	private int _hiddenReloadTime;
	private int _reloadIdleTimer;

	/*#region private
	private int _maxReloadTime;
	private int _oldAmmoUsed;
	private int _reloadCancelCooldown;
	private int _ammoIconFlashTimer;
	private int _oldHoldStyle;
	private bool _startedReloadEvent;
	#endregion*/

	public override bool AppliesToEntity(Item entity, bool lateInstantiation) => MagazineByType.ContainsKey(entity.type);

	/*public override GlobalItem Clone(Item from, Item to)
	{
		var clone = (ReloadableGlobalItem)base.Clone(from, to);

		clone.capacity = capacity;
		clone.reloadTime = reloadTime;
		clone._hiddenReloadTime = _hiddenReloadTime;
		clone._maxReloadTime = _maxReloadTime;
		clone._oldAmmoUsed = _oldAmmoUsed;
		clone._reloadCancelCooldown = _reloadCancelCooldown;
		clone._reloadIdleTimer = _reloadIdleTimer;
		clone._ammoIconFlashTimer = _ammoIconFlashTimer;
		clone._startedReloadEvent = _startedReloadEvent;

		return clone;
	}*/

	public override GlobalItem Clone(Item from, Item to)
	{
		var clone = (ReloadableGlobalItem)base.Clone(from, to);

		clone.capacity = capacity;
		clone.reloadTime = reloadTime;

		clone._hiddenReloadTime = _hiddenReloadTime;
		clone._reloadIdleTimer = _reloadIdleTimer;

		return clone;
	}

	public override void SetStaticDefaults() //Register all interface types during content loading
	{
		foreach (ModItem modItem in ModContent.GetContent<ModItem>())
		{
			if (modItem is IReloadable iMagazine)
				MagazineByType.Add(modItem.Type, iMagazine);
		}
	}

	public override void SetDefaults(Item entity)
	{
		if (HasMagazine(entity.type, out IReloadable iReloadable))
			capacity = iReloadable.Magazine.FullCapacity;	
	}

	public override bool AltFunctionUse(Item item, Player player)
	{
		if (HasMagazine(item.type, out IReloadable iReloadable) && iReloadable.Magazine.ManualReload)
			return capacity < iReloadable.Magazine.GetFullCapacity(player) && reloadTime <= 0;

		return base.AltFunctionUse(item, player);
	}

	/*public override bool CanUseItem(Item item, Player player)
	{
		if (!HasMagazine(item.type, out IReloadable iReloadable))
			return true;

		if (player.altFunctionUse == 2 && reloadTime <= 0 && iReloadable.Magazine.ManualReload && capacity < iReloadable.Magazine.GetFullCapacity(player))
		{
			StartReload(player, item);
			return false;
		}

		if (reloadTime > 0)
		{
			if (iReloadable.Magazine.Type == IReloadable.ReloadType.OneAtATime && capacity > 0 && _reloadCancelCooldown <= 0)
			{
				CancelReload(item, iReloadable.Magazine.GetReloadDuration(player));
				ConsumedAmmo = false;
				return true;
			}

			return false;
		}

		ConsumedAmmo = false;
		return capacity > 0;
	}*/

	public override bool CanUseItem(Item item, Player player)
	{
		if (player.altFunctionUse == 2 && reloadTime <= 0 && HasMagazine(item.type, out IReloadable iReloadable) && iReloadable.Magazine.ManualReload) //Manually prompted a reload
		{
			StartReload(player, item);
			return false;
		}

		ConsumedAmmo = false;
		return capacity > 0;
	}

	public override bool? UseItem(Item item, Player player)
	{
		_reloadIdleTimer = 0;

		Vector2 mouse = PlayerMouseHandler.GetMouse(player.whoAmI);
		LastRotation = player.AngleTo(mouse);

		if (item is IReloadable iReloadable)
			iReloadable.PlayShootSound(item, player, 1f - capacity / (float)iReloadable.Magazine.GetFullCapacity(player));

		return null;
	}

	public override void OnConsumeAmmo(Item weapon, Item ammo, Player player)
	{
		if (!HasMagazine(weapon.type, out IReloadable iReloadable))
			return;

		capacity = Math.Max(0, capacity - 1);
		ConsumedAmmo = true;

		if (capacity <= 0 && reloadTime <= 0)
		{
			SoundEngine.PlaySound(EmptyMagazineSound, player.Center);
			StartReload(player, weapon);
		}
	}

	public override void HoldStyle(Item item, Player player, Rectangle heldItemFrame)
	{
		if (IsReloading(player))
		{
			float rotation = LastRotation;
			int direction = LastDirection;

			if (direction == -1)
				rotation -= MathHelper.Pi;

			player.itemRotation = rotation;
			player.direction = direction;
		}
	}

	/*public override void HoldItem(Item item, Player player)
	{
		if (!HasMagazine(item.type, out IReloadable iReloadable))
			return;

		if (IsReloading(player))
		{
			item.holdStyle = ItemHoldStyleID.HoldFront;

			IReloadable.ReloadContext context = !_startedReloadEvent
				? IReloadable.ReloadContext.Started
				: IReloadable.ReloadContext.Running;

			_startedReloadEvent = true;

			reloadTime--;

			if (iReloadable.Magazine.Type == IReloadable.ReloadType.OneAtATime && _oldAmmoUsed > 0 && _maxReloadTime > 0)
			{
				const float padding = 0.25f;
				float remainingRatio = reloadTime / (float)_maxReloadTime;

				if (remainingRatio is > padding and < (1f - padding))
				{
					float lerp = 1f - (remainingRatio - padding) / (1f - padding * 2f);
					int fullCap = iReloadable.Magazine.GetFullCapacity(player);
					int targetAmmoUsed = (int)MathHelper.Lerp(_oldAmmoUsed, 0, lerp);
					int newCapacity = fullCap - targetAmmoUsed;

					if (newCapacity > capacity)
					{
						capacity = newCapacity;
						_ammoIconFlashTimer = 20;

						float pitch = MathHelper.Lerp(-0.25f, 0.25f, 1f - MagazineProgress(player, item));
						SoundEngine.PlaySound(ShellLoadSound with { Volume = 1.5f, Pitch = pitch }, player.Center);
						iReloadable.OnReload(item, player, IReloadable.ReloadContext.SingleLoad);
					}
				}
			}

			if (reloadTime <= 0)
			{
				context = IReloadable.ReloadContext.Ended;
				_maxReloadTime = 0;
				_oldAmmoUsed = 0;
				_startedReloadEvent = false;
				_ammoIconFlashTimer = 20;
				item.holdStyle = _oldHoldStyle;
			}

			iReloadable.OnReload(item, player, context);
		}
		else if (reloadTime <= 0)
		{
			item.holdStyle = _oldHoldStyle;
		}
	}*/

	public override void HoldItem(Item item, Player player) //Update reload
	{
		if (IsReloading(player))
		{
			item.holdStyle = ItemHoldStyleID.HoldFront;

			if (item.ModItem is IReloadable iReloadable)
			{
				IReloadable.ReloadContext context = (reloadTime >= iReloadable.Magazine.GetReloadDuration(player)) ? IReloadable.ReloadContext.Started : IReloadable.ReloadContext.Running;

				if (--reloadTime <= 0) //Just ending
					context = IReloadable.ReloadContext.Ended;

				iReloadable.OnReload(item, player, context);
			}
		}
		else
		{
			item.holdStyle = ItemHoldStyleID.None;

			if (item.ModItem is IReloadable iReloadable && ++_reloadIdleTimer >= iReloadable.Magazine.IdleReloadDelay)
			{
				_reloadIdleTimer = 0;
				StartReload(player, item);
			}
		}
	}

	/*public override void UpdateInventory(Item item, Player player)
	{
		if (!HasMagazine(item.type, out IReloadable iReloadable))
			return;

		if (_ammoIconFlashTimer > 0)
			_ammoIconFlashTimer--;

		if (_reloadCancelCooldown > 0)
			_reloadCancelCooldown--;

		int fullCap = iReloadable.Magazine.GetFullCapacity(player);
		bool isHeld = player.HeldItem == item;

		if (isHeld && !player.ItemAnimationActive && reloadTime <= 0 && capacity < fullCap && iReloadable.Magazine.IdleReloadDelay > 0)
		{
			if (++_reloadIdleTimer >= iReloadable.Magazine.IdleReloadDelay)
			{
				_reloadIdleTimer = 0;
				StartReload(player, item);
			}
		}
		else if (capacity >= fullCap || player.ItemAnimationActive)
			_reloadIdleTimer = 0;

		MagazinePlayer mPlayer = player.GetModPlayer<MagazinePlayer>();
		if (!isHeld && mPlayer.ReloadingInInventory && capacity < fullCap)
		{
			if (_hiddenReloadTime <= 0)
				_hiddenReloadTime = Math.Max(1, (int)(iReloadable.Magazine.GetReloadDuration(player) * mPlayer.inventoryReloadMultiplier));
			else if (--_hiddenReloadTime <= 0)
			{
				capacity = fullCap;
				reloadTime = 0;
				_maxReloadTime = 0;
				_oldAmmoUsed = 0;
				_startedReloadEvent = false;
				_ammoIconFlashTimer = 20;
				item.holdStyle = _oldHoldStyle;
			}
		}
		else
			_hiddenReloadTime = 0;
	}*/

	public override void UpdateInventory(Item item, Player player)
	{
		MagazinePlayer mPlayer = player.GetModPlayer<MagazinePlayer>();
		if (!player.ItemAnimationActive && reloadTime == 0 && mPlayer.ReloadingInInventory && player.HeldItem != item && item.ModItem is IReloadable iReloadable && capacity < iReloadable.Magazine.GetFullCapacity(player))
		{
			if (_hiddenReloadTime == 0) //Start the reload sequence
			{
				_hiddenReloadTime = (int)(iReloadable.Magazine.ReloadDuration * mPlayer.inventoryReloadMultiplier / iReloadable.Magazine.GetFullCapacity(player));
			}
			else if (_hiddenReloadTime-- == 1) //End the reload sequence
			{
				capacity++;
			}
		}
		else
		{
			_hiddenReloadTime = 0;
		}
	}

	public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
	{
		int index = tooltips.FindIndex(line => line.Mod.Equals("Terraria") && line.Name.Equals("Damage"));
		if (index != -1 && item.ModItem is IReloadable iReloadable)
			tooltips.Insert(index + 1, new(Mod, "Magazine", Language.GetText("Mods.SpiritReforged.Items.CommonTooltips.Magazine").WithFormatArgs(iReloadable.Magazine.GetFullCapacity(Main.LocalPlayer)).Value));
	}

	/*public void StartReload(Player player, Item item)
	{
		if (!HasMagazine(item.type, out IReloadable iReloadable))
			return;

		if (player.HeldItem == item)
		{
			Vector2 mouse = PlayerMouseHandler.GetMouse(player.whoAmI);
			LastRotation = player.AngleTo(mouse);
			if (Main.myPlayer == player.whoAmI)
				player.direction = LastDirection;
		}

		int baseDuration = iReloadable.Magazine.GetReloadDuration(player);

		if (iReloadable.Magazine.Type == IReloadable.ReloadType.OneAtATime)
		{
			int maxAmmo = iReloadable.Magazine.GetFullCapacity(player);
			int ammoUsed = Math.Max(1, maxAmmo - capacity);

			float lerp = ammoUsed / (float)maxAmmo;
			int maxReloadTime = (int)MathHelper.Lerp(baseDuration * 0.5f, baseDuration, lerp);

			_oldAmmoUsed = ammoUsed;
			_maxReloadTime = maxReloadTime;
			reloadTime = maxReloadTime;
			_reloadCancelCooldown = (int)(baseDuration * 0.5f);
		}
		else
		{
			_oldAmmoUsed = 0;
			_maxReloadTime = baseDuration;
			reloadTime = baseDuration;
		}

		_startedReloadEvent = false;
		item.holdStyle = ItemHoldStyleID.HoldFront;
	}*/

	public void StartReload(Player player, Item item)
	{
		if (item.ModItem is IReloadable iReloadable)
		{
			reloadTime = iReloadable.Magazine.GetReloadDuration(player);
			//iReloadable.OnReload(item, player, IReloadable.ReloadContext.Started);
		}
	}
}

public class MagazinePlayer : ModPlayer
{
	public enum StyleID { Arrow, Bullet, Dart, Rocket, Shell }

	public class InterfaceAmmo : Particle
	{
		public readonly StyleID Style;

		public InterfaceAmmo(Vector2 position, Vector2 velocity, StyleID style, int timeActive)
		{
			Position = position;
			Velocity = velocity;
			MaxTime = timeActive;
			Style = style;
		}

		public override void Update(ref ParticleRendererSettings settings)
		{
			Velocity.Y += 0.2f;
			Velocity *= 0.98f;

			base.Update(ref settings);

			Rotation += Velocity.Length() * 0.05f;
		}

		public override void Draw(ref ParticleRendererSettings settings, SpriteBatch spritebatch)
		{
			Scale = 1f / Main.GameViewMatrix.Zoom.X; //Cursor scale

			Texture2D texture = Texture;
			Vector2 anchor = settings.AnchorPosition;
			Rectangle source = texture.Frame(1, Enum.GetValues<StyleID>().Length, 0, (int)Style, 0, -2);

			if (Progress <= 0.5f)
			{
				float lerp = (1f - Progress - 0.5f) / 0.5f;

				DrawHelpers.DrawOutline((offset) =>
				spritebatch.Draw(texture, Position + anchor + offset * Scale, source, Color.Lerp(Color.Orange, Main.MouseBorderColor, 1 - lerp) * lerp, Rotation, source.Size() / 2f, Scale, 0, 0));
			}

			spritebatch.Draw(texture, Position + anchor, source, Main.mouseColor * (1f - Progress), Rotation, source.Size() / 2f, Scale, 0, 0);
		}
	}

	public static bool UIActive => !Main.gameMenu && !Main.LocalPlayer.mouseInterface; //TODO: add config

	public bool ReloadingInInventory => inventoryReloadMultiplier > 0;

	public float inventoryReloadMultiplier;

	public StatModifier magazineScale = StatModifier.Default;
	public StatModifier reloadLength = StatModifier.Default;

	public override void Load() => CustomCursor.DrawCustomCursor += DrawAmmo;

	private static void DrawAmmo(bool thick)
	{
		if (!thick && UIActive)
		{
			Item item = Main.LocalPlayer.HeldItem;

			if (ReloadableGlobalItem.HasMagazine(item.type, out IReloadable iReloadable))
				iReloadable.DrawInterface(item, Main.spriteBatch);
		}
	}

	public override void ResetEffects()
	{
		//inventoryReloadMultiplier = 0;
		magazineScale = StatModifier.Default;
		reloadLength = StatModifier.Default;
	}
}