using TileHelper.Common;

namespace SpiritReforged.Content.Asteroid;

public class ScrapPrinter : ModTile, ILoadItem
{
	public override void SetStaticDefaults()
	{
		Main.tileFrameImportant[Type] = true;
		Main.tileNoAttach[Type] = true;
		Main.tileLavaDeath[Type] = true;

		TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
		TileObjectData.newTile.Origin = new(1, 2);
		TileObjectData.newTile.CoordinateHeights = [16, 16, 18];
		TileObjectData.addTile(Type);

		DustType = -1;
		AddMapEntry(new Color(66, 76, 85), CreateMapEntryName());
	}

	public override void MouseOver(int i, int j) => base.MouseOver(i, j);

	public override bool RightClick(int i, int j) => base.RightClick(i, j);
}