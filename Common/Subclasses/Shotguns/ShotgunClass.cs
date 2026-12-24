using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.Subclasses.Greatshields;

namespace SpiritReforged.Common.Subclasses.Shotguns;

public class ShotgunClass : DamageClass, IModifyTooltip
{
	public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
	{
		if (damageClass == Generic || damageClass == Ranged)
			return StatInheritanceData.Full;

		return StatInheritanceData.None;
	}

	public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Ranged;

	void IModifyTooltip.ModifyTooltips(Item item, List<TooltipLine> tooltips) => GreatshieldClass.TrimDamageLine(item, tooltips);
}