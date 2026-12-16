using Mono.Cecil;
using SpiritReforged.Common.Easing;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ProjectileCommon.Abstract;
using SpiritReforged.Common.Visuals;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;
using Terraria.UI;
using Terraria.Utilities;

namespace SpiritReforged.Content.Asteroid;

public partial class ModularGun : ModItem
{
	public class ModularGunHeld : SwungProjectile
	{
		public static readonly PolynomialEase Easing = new(x => (float)(1 + (1.7 + 1) * Math.Pow(x - 1, 3) + 1.7 * Math.Pow(x - 1, 2)));

		public override LocalizedText DisplayName => ModContent.GetInstance<ModularGun>().DisplayName;

		public override string Texture => ModContent.GetInstance<ModularGun>().Texture;

		public override bool? CanDamage() => false;

		public override IConfiguration SetConfiguration()
		{
			PauseUseAnimation = false;
			return new BasicConfiguration(Easing, 50, 10);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Main.player[Projectile.owner].HeldItem.ModItem is ModularGun modularGun)
			{
				Texture2D texture = TextureByName[modularGun.Properties.Texture];
				SpriteEffects effects = (Projectile.spriteDirection == -1) ? SpriteEffects.FlipVertically : SpriteEffects.None;
				Rectangle source = texture.Frame();

				Vector2 origin = new(12, (effects == SpriteEffects.FlipVertically) ? 6 : source.Height - 6); //The handle
				Vector2 position = Projectile.Center - Main.screenPosition + new Vector2(0, Projectile.gfxOffY);
				Color color = Projectile.GetAlpha(lightColor);

				Main.EntitySpriteDraw(texture, position, source, color, Projectile.rotation, origin, Projectile.scale, effects);

				Effect recolorShader = AssetLoader.LoadedShaders["ApplyPalette"].Value;

				recolorShader.Parameters["recolorRamp"].SetValue(ColorPalette.Value);
				recolorShader.Parameters["smoothRamp"].SetValue(modularGun.Properties.RampValue);

				Main.spriteBatch.End(); //BATCH ME
				Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, recolorShader, Main.GameViewMatrix.TransformationMatrix);

				Main.spriteBatch.Draw(TextureByName[modularGun.Properties.MaskTexture], position, source, color, Projectile.rotation, origin, Projectile.scale, effects, 0);

				Main.spriteBatch.End();
				Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

				Main.EntitySpriteDraw(TextureByName[modularGun.Properties.GlowTexture], position, source, Projectile.GetAlpha(Color.White), Projectile.rotation, origin, Projectile.scale, effects);
			}

			return false;
		}
	}

	public readonly record struct PropertyInfo
	{
		public readonly string Texture, MaskTexture, GlowTexture;
		public readonly float RampValue;

		public PropertyInfo(int Seed)
		{
			UnifiedRandom random = new(Seed);
			string[] array = TextureByName.Keys.Where(x => !x.Contains('_')).ToArray();

			Texture = array[random.Next(array.Length)];

			const string _mask = "_Mask";
			MaskTexture = Texture.Insert(Texture.IndexOf('/'), _mask) + _mask;

			const string _glow = "_Glow";
			GlowTexture = Texture.Insert(Texture.IndexOf('/'), _glow) + _glow;

			RampValue = random.NextFromList(0f, 0.5f, 1f);
		}
	}

	public static readonly Asset<Texture2D> GearTexture = Main.Assets.Request<Texture2D>("Images/UI/Creative/Research_GearC");

	/// <summary> A list of all possible modifiers. </summary>
	public static readonly List<Modifier> ModifierPool = [];

	/// <summary> A hash of modifiers currently applied to this item. </summary>
	public readonly HashSet<Modifier> Modifiers = [];

	public int Seed { get; private set; }

	public PropertyInfo Properties => _properties ??= new(Seed);
	private PropertyInfo? _properties;

	public override void Load()
	{
		if (!Main.dedServ)
			LoadTextures(Mod.Assets);
	}

	public override void SetStaticDefaults()
	{
		if (!Main.dedServ) //Causes freezing
		{
			List<(TextureSlice, TextureSlice)> composited = [];

			composited.AddRange(GroupSlices(
				new(_temporaryAssets["Handle0"].Value, "Handle0", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle1"].Value, "Handle1", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle2"].Value, "Handle2", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle3"].Value, "Handle3", new Point(16, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Head0"].Value, "Head0", new Point(2, 8), GroupFlags.Inclusive),
				new(_temporaryAssets["Head1"].Value, "Head1", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head2"].Value, "Head2", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head3"].Value, "Head3", new Point(6, 12), GroupFlags.Inclusive)));

			composited.AddRange(GroupSlices( //Composite all colorable masks
				new(_temporaryAssets["Handle0_Mask"].Value, "Handle0_Mask", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle1_Mask"].Value, "Handle1_Mask", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle2_Mask"].Value, "Handle2_Mask", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle3_Mask"].Value, "Handle3_Mask", new Point(16, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Head0_Mask"].Value, "Head0_Mask", new Point(2, 8), GroupFlags.Inclusive),
				new(_temporaryAssets["Head1_Mask"].Value, "Head1_Mask", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head2_Mask"].Value, "Head2_Mask", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head3_Mask"].Value, "Head3_Mask", new Point(6, 12), GroupFlags.Inclusive)));

			composited.AddRange(GroupSlices( //Composite all glowmasks
				new(_temporaryAssets["Handle0"].Value, "Handle0_Glow", new Point(20, 4), GroupFlags.Exclusive | GroupFlags.Hidden),
				new(_temporaryAssets["Handle1"].Value, "Handle1_Glow", new Point(20, 4), GroupFlags.Exclusive | GroupFlags.Hidden),
				new(_temporaryAssets["Handle2_Glow"].Value, "Handle2_Glow", new Point(20, 4), GroupFlags.Exclusive),
				new(_temporaryAssets["Handle3"].Value, "Handle3_Glow", new Point(16, 4), GroupFlags.Exclusive | GroupFlags.Hidden),
				new(_temporaryAssets["Head0_Glow"].Value, "Head0_Glow", new Point(2, 8), GroupFlags.Inclusive),
				new(_temporaryAssets["Head1_Glow"].Value, "Head1_Glow", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head2_Glow"].Value, "Head2_Glow", new Point(2, 4), GroupFlags.Inclusive),
				new(_temporaryAssets["Head3_Glow"].Value, "Head3_Glow", new Point(6, 12), GroupFlags.Inclusive)));

			Main.QueueMainThreadAction(() => TextureByName = InitializeTextures(composited.ToArray()));
			_temporaryAssets = null;
		}

		//Populate modifier pool
	}

	public override void SetDefaults()
	{
		Item.DefaultToBow(20, 10, true);
		Item.damage = 10;
		Item.knockBack = 3;
		Item.noUseGraphic = true;

		Seed = Main.rand.Next(999);
	}

	public override void OnCreated(ItemCreationContext context)
	{
		if (context is not InitializationItemCreationContext)
		{
			//Seed = Main.rand.Next(999);
			//Apply modifiers and sync
		}
	}

	/// <summary> Adds and applies <paramref name="modifier"/> to <see cref="Modifiers"/>. </summary>
	public bool AddModifier(Modifier modifier)
	{
		if (Modifiers.Add(modifier))
		{
			modifier.OnApply(Item);
			return true;
		}

		return false;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		foreach (var modifier in Modifiers)
			modifier.OnShoot(Item, player, source, position, velocity, type, damage, knockback);

		SwungProjectile.Spawn(position, velocity, ModContent.ProjectileType<ModularGunHeld>(), damage, knockback, player, -0.5f, source, 0); //Spawn a visual projectile
		return false;
	}

	#region drawing
	public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
	{
		Texture2D texture = TextureByName[Properties.Texture];
		Rectangle source = texture.Frame();

		ItemSlot.DrawItem_GetColorAndScale(Item, Main.inventoryScale, ref drawColor, 32, ref source, out _, out scale);
		origin = source.Size() / 2;

		spriteBatch.Draw(texture, position, source, drawColor, 0, origin, scale, 0, 0);
		ApplyColorShader(spriteBatch, () => spriteBatch.Draw(TextureByName[Properties.MaskTexture], position, null, drawColor, 0, origin, scale, 0, 0), true);
		spriteBatch.Draw(TextureByName[Properties.GlowTexture], position, source, Color.White, 0, origin, scale, 0, 0);

		return false;
	}

	public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
	{
		Texture2D texture = TextureByName[Properties.Texture];
		Item.DrawInWorld(lightColor, rotation, scale, texture);

		float _rotation = rotation;
		float _scale = scale;

		ApplyColorShader(spriteBatch, () => Item.DrawInWorld(lightColor, _rotation, _scale, TextureByName[Properties.MaskTexture]));
		Item.DrawInWorld(Color.White, rotation, scale, TextureByName[Properties.GlowTexture]);

		return false;
	}

	/*public override void PostDrawTooltip(ReadOnlyCollection<DrawableTooltipLine> lines)
	{
		const float icon_scale = 1f;

		Texture2D texture = Main.Assets.Request<Texture2D>("Images/UI/Creative/Research_GearC").Value; //GearTexture.Value;
		DrawableTooltipLine firstLine = lines[0];

		string text = $"({Seed.ToString()})";
		Vector2 subFontSize = FontAssets.MouseText.Value.MeasureString(text);

		Vector2 fontSize = firstLine.Font.MeasureString(firstLine.Text);
		Vector2 position = new(firstLine.X + fontSize.X + texture.Width / 2 + 35, firstLine.Y + fontSize.Y / 2f - 3);
		Vector2 textPosition = position + new Vector2(texture.Width / 2 + 4, 0);

		Texture2D bloom = AssetLoader.LoadedTextures["Bloom"].Value;
		Main.EntitySpriteDraw(bloom, textPosition, null, Color.LightBlue.Additive() * 0.3f, 0, bloom.Size() / 2, new Vector2(1f / bloom.Width * subFontSize.X * 1.5f, 1f / bloom.Height * subFontSize.Y), default);

		Graphics.DrawOutline((offset) => 
		Main.spriteBatch.Draw(TextureColorCache.ColorSolid(texture, Color.White), position + offset * icon_scale, null, Color.LightBlue.Additive() * 0.2f, 0, texture.Size() / 2, icon_scale, 0, 0));

		Main.spriteBatch.Draw(texture, position, null, Color.White, 0, texture.Size() / 2, icon_scale, 0, 0);

		Utils.DrawBorderString(Main.spriteBatch, text, textPosition, Color.LightBlue, 0.8f, 0, 0.4f);
	}*/

	public void ApplyColorShader(SpriteBatch spriteBatch, Action action, bool useUIMatrix = false) //BATCH ME
	{
		Effect recolorShader = AssetLoader.LoadedShaders["ApplyPalette"].Value;

		recolorShader.Parameters["recolorRamp"].SetValue(ColorPalette.Value);
		recolorShader.Parameters["smoothRamp"].SetValue(Properties.RampValue);

		spriteBatch.End();
		spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, recolorShader, useUIMatrix ? Main.UIScaleMatrix : Main.GameViewMatrix.TransformationMatrix);

		action.Invoke();

		spriteBatch.End();
		spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, useUIMatrix ? Main.UIScaleMatrix : Main.GameViewMatrix.TransformationMatrix);
	}
	#endregion

	public override void NetSend(BinaryWriter writer)
	{
		writer.Write((byte)Modifiers.Count);

		foreach (Modifier modifier in Modifiers)
			writer.Write((ushort)modifier.Type);
	}

	public override void NetReceive(BinaryReader reader)
	{
		Modifiers.Clear();
		byte count = reader.ReadByte();

		for (int c = 0; c < count; c++)
			AddModifier(ModifierPool[reader.ReadUInt16()]);
	}

	public override void SaveData(TagCompound tag) => tag[nameof(Seed)] = Seed;
	public override void LoadData(TagCompound tag) => Seed = tag.GetInt(nameof(Seed));
}