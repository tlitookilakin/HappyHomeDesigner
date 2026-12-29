using StardewValley;
using StardewValley.Locations;

namespace HappyHomeDesigner.Data
{
	public record struct WallFloorState(bool IsFloor, string Area, string Which, string Old) : IUndoRedoState<WallFloorState>
	{
		public readonly bool Apply(bool forward)
		{
			if (Area is null)
				return false;

			string what = forward ? Which : Old;

			if (what is null || Game1.currentLocation is not DecoratableLocation deco)
				return false;

			if (IsFloor)
				deco.SetFloor(what, Area);
			else
				deco.SetWallpaper(what, Area);

			return true;
		}
	}
}
