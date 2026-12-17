using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Common.ModCompat.Replacement;
using SpiritReforged.Common.Particle;
using SpiritReforged.Content.Particles;
using Terraria.Utilities;

namespace SpiritReforged.Content.Ocean.Items;

[ReplaceContent("SpiritMod/DeepCascadeShard")]
public class MineralSlag : ModItem
{
	private struct ItemData(int itemType, int stack = 1) //Extractinator use
	{
		public int itemType = itemType;
		public int stack = stack;
	}

	public override string Texture => base.Texture + "0";

	public override void SetStaticDefaults()
	{
		ItemID.Sets.ExtractinatorMode[Type] = Type;
		VariantItemRenderer.VariantCounts[Type] = 4;

		Item.ResearchUnlockCount = 25;
	}

	public override void SetDefaults()
	{
		Item.Size = new Vector2(20);
		Item.value = 100;
		Item.maxStack = Item.CommonMaxStack;
		Item.rare = ItemRarityID.Blue;
		Item.useTime = 10;
		Item.useAnimation = 15;
		Item.useStyle = ItemUseStyleID.Swing;
		Item.autoReuse = true;
		Item.consumable = true;
	}

	public override void ExtractinatorUse(int extractinatorBlockType, ref int resultType, ref int resultStack)
	{
		var choice = new WeightedRandom<ItemData>();
		choice.Add(new ItemData(ItemID.GoldCoin), 0.09f);
		choice.Add(new ItemData(ItemID.SilverCoin, Main.rand.Next(3) + 1), 0.7f);
		choice.Add(new ItemData(ItemID.CopperCoin, Main.rand.Next(40) + 1), 1.25f);

		choice.Add(new ItemData(ItemID.CopperOre, Main.rand.Next(3) + 1));
		choice.Add(new ItemData(ItemID.TinOre, Main.rand.Next(3) + 1));
		choice.Add(new ItemData(ItemID.IronOre, Main.rand.Next(3) + 1));
		choice.Add(new ItemData(ItemID.LeadOre, Main.rand.Next(3) + 1));
		choice.Add(new ItemData(ItemID.SilverOre, Main.rand.Next(3) + 1), 0.8f);
		choice.Add(new ItemData(ItemID.TungstenOre, Main.rand.Next(3) + 1), 0.8f);
		choice.Add(new ItemData(ItemID.GoldOre, Main.rand.Next(3) + 1), 0.5f);
		choice.Add(new ItemData(ItemID.PlatinumOre, Main.rand.Next(3) + 1), 0.5f);

		resultType = ((ItemData)choice).itemType;
		resultStack = ((ItemData)choice).stack;
	}
}

/// <summary> Non-functional variant of <see cref="MineralSlag"/> used for visual effects. </summary>
public class MineralSlagPickup : MineralSlag
{
	private const int TimeLeftMax = 60 * 60 * 2;

	private int _timeLeft = TimeLeftMax;
	private bool _collided = false;

	public override LocalizedText DisplayName => ModContent.GetInstance<MineralSlag>().DisplayName;
	public override LocalizedText Tooltip => ModContent.GetInstance<MineralSlag>().Tooltip;

	public override string Texture => ModContent.GetInstance<MineralSlag>().Texture;

	public override void SetStaticDefaults()
	{
		ItemID.Sets.IsAPickup[Type] = true;
		ItemID.Sets.ItemsThatShouldNotBeInInventory[Type] = true;

		base.SetStaticDefaults();
	}

	public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, float rotation, float scale, int whoAmI)
	{
		if (_timeLeft > TimeLeftMax - 60 * 5) //Draw glow
		{
			float duration = 60f * 5;
			float intensity = (_timeLeft - (TimeLeftMax - duration)) / duration;
			Texture2D texture = VariantItemRenderer.GetTexture(Item, out _);

			Main.EntitySpriteDraw(AssetLoader.LoadedTextures["Bloom"].Value, Item.Center - Main.screenPosition, null,
				Color.Yellow.Additive() * 0.35f * intensity, rotation, AssetLoader.LoadedTextures["Bloom"].Size() / 2, scale * 0.3f, 0);

			for (int i = 0; i < 3; i++)
				Item.DrawInWorld(Color.Lerp(Color.BlueViolet, Color.Orange, intensity).Additive() * intensity, rotation, scale, texture);
		}
	}

	public override void Update(ref float gravity, ref float maxFallSpeed)
	{
		if (--_timeLeft <= 0)
			Item.active = false;

		if (!_collided)
		{
			if (Item.velocity == Vector2.Zero)
			{
				Item.velocity = Vector2.UnitY * -1f;
				if (!Main.dedServ)
				{
					for (int i = 0; i < 10; i++)
					{
						var color = Color.Lerp(Color.Yellow, Color.Orange, Main.rand.NextFloat());
						float magnitude = Main.rand.NextFloat();

						ParticleRenderers.UnderProjectiles.Add(new GlowParticle(Item.Bottom, Vector2.UnitY * -magnitude,
							color, (1f - magnitude) * 0.5f, Main.rand.Next(30, 120), 5, extraUpdateAction: delegate (Particle p)
							{
								p.Velocity = p.Velocity.RotatedBy(Main.rand.NextFloat(-0.1f, 0.1f));
							}));
					}
				}

				_collided = true;
			}

			if (Main.rand.NextBool(3))
			{
				int type = Main.rand.NextBool() ? DustID.Torch : DustID.Ash;
				var dust = Dust.NewDustDirect(Item.position, Item.width, Item.height, type, 0, 0, 0, default, Main.rand.NextFloat(0.5f, 2f));
				dust.noGravity = true;
				dust.velocity = -Item.velocity * Main.rand.NextFloat(0.5f);

				if (type == DustID.Ash)
					dust.alpha = 150;
			}
		}
	}

	public override void OnStack(Item source, int numToTransfer)
	{
		if (source.ModItem is MineralSlagPickup slag)
			_timeLeft = slag._timeLeft;
	}

	public override bool CanPickup(Player player) => true;

	public override bool OnPickup(Player player)
	{
		player.QuickSpawnItem(Item.GetSource_FromThis(), ModContent.ItemType<MineralSlag>(), Item.stack);
		return false;
	}
}