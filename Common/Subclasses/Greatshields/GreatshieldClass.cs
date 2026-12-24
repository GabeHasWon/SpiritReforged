using SpiritReforged.Common.ItemCommon;

namespace SpiritReforged.Common.Subclasses.Greatshields;

public class GreatshieldClass : DamageClass, IModifyTooltip
{
	public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
	{
		if (damageClass == Generic || damageClass == Melee)
			return StatInheritanceData.Full;

		return StatInheritanceData.None;
	}

	public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Melee;

	public override void SetDefaultStats(Player player) => player.GetDamage<GreatshieldClass>().Flat += player.TryGetModPlayer(out GreatshieldPlayer shield) ? shield.LastDefense : 0;

	void IModifyTooltip.ModifyTooltips(Item item, List<TooltipLine> tooltips) => TrimDamageLine(item, tooltips);

	public static void TrimDamageLine(Item item, List<TooltipLine> tooltips)
	{
		if (IModifyTooltip.GetLine("Damage", out TooltipLine line, tooltips))
			line.Text = item.damage + item.DamageType.DisplayName.Value;
	}
}