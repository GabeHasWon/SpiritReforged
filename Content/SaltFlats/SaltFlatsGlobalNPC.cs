using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Misc;
using SpiritReforged.Content.SaltFlats.Biome;
using SpiritReforged.Content.SaltFlats.Tiles.Paintings;
using SpiritReforged.Content.SaltFlats.Tiles.Salt;
using SpiritReforged.Content.Savanna.Tiles.Paintings;

namespace SpiritReforged.Content.SaltFlats;

public class SaltFlatsGlobalNPC : GlobalNPC
{
	public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
	{
		if (!spawnInfo.EventSafe())
			return;

		if (spawnInfo.Player.InModBiome<SaltBiome>())
			pool.Remove(0);

		if (spawnInfo.SpawnTileType == ModContent.TileType<SaltBlock>() || spawnInfo.SpawnTileType == ModContent.TileType<SaltBlockDull>())
		{
			if (spawnInfo.PlayerInTown)
			{
				if (Main.dayTime)
				{
					pool[NPCID.RedDragonfly] = .08f;
					pool[NPCID.BirdRed] = .03f;
				}

				return;
			}

			if (Main.raining)
			{
				pool[NPCID.FlyingFish] = Main.dayTime ? .25f : .18f;
			}

			if (Main.dayTime)
			{
				pool[NPCID.RedDragonfly] = .05f;
				pool[NPCID.BirdRed] = .02f;
			}
			else
			{
				pool[NPCID.DemonEye] = .18f;
				pool[NPCID.SleepyEye2] = .07f;
				pool[NPCID.DialatedEye2] = .07f;
				pool[NPCID.CataractEye2] = .07f;
			}

			if (Main.hardMode && !Main.dayTime)
			{
				pool[NPCID.Wraith] = .25f;
				pool[NPCID.PossessedArmor] = .15f;
			}
		}
	}

	public override void ModifyShop(NPCShop shop)
	{
		if (shop.NpcType == NPCID.Painter && shop.Name == "Decor")
		{
			shop.Add(AutoContent.ItemType<ViciousFlamingo>(), Condition.TimeNight, SpiritConditions.InSaltFlats);
			shop.Add(AutoContent.ItemType<Gliding>(), Condition.TimeDay, SpiritConditions.InSaltFlats);
		}
	}
}
