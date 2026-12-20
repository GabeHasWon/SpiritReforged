using SpiritReforged.Common.DebuffOverhaul;
using SpiritReforged.Common.Multiplayer;
using System.IO;

namespace SpiritReforged.Common.NPCCommon;

public static class NPCHelper
{
	/// <summary> <see cref="NPC.CanBeChasedBy"/> without checking <see cref="NPC.chaseable"/>. </summary>
	public static bool CanBeStruck(this NPC npc, bool allowDummy = true)
	{
		if (allowDummy && npc.type == NPCID.TargetDummy)
			return true;

		return npc.active && npc.lifeMax > 5 && !npc.dontTakeDamage && !npc.friendly && !npc.immortal;
	}

	/// <summary> Applies summon tag of <paramref name="damage"/> to this NPC. </summary>
	public static void ApplySummonTag(this NPC npc, int damage, bool sync = true)
	{
		if (npc.TryGetGlobalNPC(out SummontTagGlobalNPC tagNPC))
			tagNPC.ApplySummonTag(damage, npc.whoAmI, sync);
	}

	public static Color DrawColor(this NPC npc, Color drawColor) => npc.GetAlpha(npc.GetNPCColorTintedByBuffs(drawColor));

	public static void Step(this NPC npc)
	{
		bool below = npc.HasPlayerTarget && Main.player[npc.target].Center.Y - 32 > npc.position.Y;
		npc.GetTileCollisionParameters(out Vector2 cPosition, out int cWidth, out int cHeight);

		Vector2 collisionOffset = npc.position - cPosition;
		npc.position += collisionOffset;

		if (below && npc.velocity.Y == 0)
			Collision.StepDown(ref npc.position, ref npc.velocity, cWidth, cHeight, ref npc.stepSpeed, ref npc.gfxOffY);

		if (npc.velocity.Y >= 0)
			Collision.StepUp(ref npc.position, ref npc.velocity, cWidth, cHeight, ref npc.stepSpeed, ref npc.gfxOffY, 1, !below, 1);

		npc.position -= collisionOffset;
	}

	public static StatGlobalNPC GetStats(this NPC npc) => npc.TryGetGlobalNPC(out StatGlobalNPC statGlobalNPC) ? statGlobalNPC : default;

	#region buff immunity
	public static void BuffImmune(int type, bool whipsToo = false)
	{
		if (whipsToo)
			NPCID.Sets.ImmuneToAllBuffs[type] = true;
		else
			NPCID.Sets.ImmuneToRegularBuffs[type] = true;
	}

	public static void BuffImmune(ModNPC npc, bool whipsToo = false) => BuffImmune(npc.Type, whipsToo);

	public static void ImmuneTo(ModNPC npc, params int[] buffs)
	{
		foreach (int buff in buffs)
			NPCID.Sets.SpecificDebuffImmunity[npc.Type][buff] = true;
	}

	public static void ImmuneTo<T>(ModNPC npc, params int[] buffs) where T : ModBuff => ImmuneTo(npc, [.. new List<int>(buffs) { ModContent.BuffType<T>() }]);

	public static void ImmuneTo<T1, T2>(ModNPC npc, params int[] buffs) where T1 : ModBuff where T2 : ModBuff 
		=> ImmuneTo(npc, [.. new List<int>(buffs) { ModContent.BuffType<T1>(), ModContent.BuffType<T2>() }]);

	public static void ImmuneTo<T1, T2, T3>(ModNPC npc, params int[] buffs) where T1 : ModBuff where T2 : ModBuff where T3 : ModBuff
		=> ImmuneTo(npc, [.. new List<int>(buffs) { ModContent.BuffType<T1>(), ModContent.BuffType<T2>(), ModContent.BuffType<T3>() }]);
	#endregion

	#region buff handling
	/// <summary> Gets the data associated with the buff of <paramref name="type"/> from this NPC. Returns null if no data exists. </summary>
	public static bool TryGetBuffExtension<T>(this NPC npc, int type, out T buffExtension) where T : BuffExtension
	{
		if (npc.TryGetGlobalNPC(out ExtendedBuffGlobalNPC extendedBuffGlobalNPC) && extendedBuffGlobalNPC.buffByType.TryGetValue(type, out var value))
		{
			buffExtension = (T)value;
			return true;
		}

		buffExtension = null;
		return false;
	}

	/// <summary> Safely removes <paramref name="buffType"/> from this NPC with considerations for multiplayer clients. </summary>
	public static void RemoveBuff(this NPC npc, int buffType)
	{
		int index = npc.FindBuffIndex(buffType);
		if (index != -1)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				new RequestBuffRemovalData((short)npc.whoAmI, buffType).Send();
			else
				npc.DelBuff(index);
		}
	}

	/// <summary> Requests buff removal by the server from a client. </summary>
	internal class RequestBuffRemovalData : PacketData
	{
		private readonly short _npcIndex;
		private readonly int _buffType;

		public RequestBuffRemovalData() { }
		public RequestBuffRemovalData(short npcIndex, int buffType)
		{
			_npcIndex = npcIndex;
			_buffType = buffType;
		}

		public override void OnReceive(BinaryReader reader, int whoAmI)
		{
			short npcIndex = reader.ReadInt16();
			int buffType = reader.ReadInt32();

			if (npcIndex > 0 && npcIndex < Main.maxNPCs)
				Main.npc[npcIndex].DelBuff(Main.npc[npcIndex].FindBuffIndex(buffType));
		}

		public override void OnSend(ModPacket modPacket)
		{
			modPacket.Write(_npcIndex);
			modPacket.Write(_buffType);
		}
	}
	#endregion
}