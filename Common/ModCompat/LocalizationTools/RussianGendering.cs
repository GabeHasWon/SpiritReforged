namespace SpiritReforged.Common.ModCompat.LocalizationTools;

/// <summary>
/// Helper class for gendering support. Only works for Russian through tRU at the moment.
/// </summary>
internal class RussianGendering : ModSystem
{
	public static string GetGender(int id) => CrossMod.RussianTranslate.TryCall(out string gender, "GetItemGender", id) ? gender : "";

	public override bool IsLoadingEnabled(Mod mod) => CrossMod.RussianTranslate.Enabled;

	public override void PostSetupContent() => RussianTranslateCompat.tRUSupport();
}
