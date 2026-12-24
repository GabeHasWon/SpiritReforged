using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Greatshields;

namespace SpiritReforged.Common.Subclasses.Wrenches;

public class WrenchClass : DamageClass, IModifyTooltip
{
	public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
	{
		if (damageClass == Generic || damageClass == Summon)
			return StatInheritanceData.Full;

		return StatInheritanceData.None;
	}

	public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Summon;

	void IModifyTooltip.ModifyTooltips(Item item, List<TooltipLine> tooltips) => GreatshieldClass.TrimDamageLine(item, tooltips);
}
