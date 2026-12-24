using System.Linq;

namespace SpiritReforged.Common.ItemCommon;

/// <summary> Can be applied to <see cref="DamageClass"/> or <see cref="ModItem"/> to dynamically modify the affected item's tooltip. </summary>
public interface IModifyTooltip
{
	private class TooltipGlobalItem : GlobalItem
	{
		public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.DamageType is IModifyTooltip || entity.ModItem is IModifyTooltip;

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (item.ModItem is IModifyTooltip itemModify)
				itemModify.ModifyTooltips(item, tooltips);
			else if (item.DamageType is IModifyTooltip classModify)
				classModify.ModifyTooltips(item, tooltips);
		}
	}

	public void ModifyTooltips(Item item, List<TooltipLine> tooltips);

	public static bool GetLine(string name, out TooltipLine line, List<TooltipLine> tooltips) => (line = tooltips.FirstOrDefault(x => x.Name == name)) != default;
}