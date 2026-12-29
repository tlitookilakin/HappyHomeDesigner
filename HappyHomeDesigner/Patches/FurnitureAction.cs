using HappyHomeDesigner.Framework;
using HappyHomeDesigner.Menus;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using System.Collections.Generic;
using static HappyHomeDesigner.Framework.ModUtilities;
using StarModGen.Lib;

namespace HappyHomeDesigner.Patches
{
	internal class FurnitureAction
	{
		[ModEvent]
		internal static void Apply(object _, ModInitEventArgs e)
		{
			e.Harmony.With<Furniture>(nameof(Furniture.checkForAction)).Prefix(CheckAction);
		}

		private static List<string> GetCatalogues(Item i, bool held)
		{
			if (i is null)
				return [];

			return i.QualifiedItemId switch
			{
				"(F)" + CATALOGUE_ID => ["Furniture Catalogue", "Catalogue"],
				"(F)" + COLLECTORS_ID => GetCollectorShops(),
				"(F)" + DELUXE_ID or
				"(O)" + PORTABLE_ID or
				"(T)" + PORTABLE_ID
					=> GetCollectorShops("Furniture Catalogue", "Catalogue"),
				_ => i.GetShop(held) is string s ? [s] : []
			};
		}

		private static bool CheckAction(Furniture __instance, ref bool __result)
		{
			if (
				TryInsertHandCatalogue(__instance, Game1.player) ||
				TryApplyFairyDust(__instance, Game1.player) ||
				TryDoCatalogueBehavior(__instance)
			)
			{
				__result = true;
				return false;
			}

			return true;
		}

		private static bool TryApplyFairyDust(Furniture what, Farmer who)
		{
			if (
				who is null ||
				what.QualifiedItemId != "(F)" + DELUXE_ID ||
				who.ActiveObject is not { QualifiedItemId: "(O)872" } dust
			)
			{
				return false;
			}

			who.reduceActiveItemByOne();

			var location = what.Location;
			var tile = what.TileLocation;
			var size = what.sourceRect.Value.Size;
			var Region = new Rectangle(
				(int)tile.X + size.X / 32,
				(int)tile.Y + ((size.Y / 16) - what.getTilesHigh()) / 2,
				size.X / 16,
				size.Y / 16
			);

			Game1.playSound("secret1");
			int FlashDelay = 1500;

			Utility.addStarsAndSpirals(location, Region.X, Region.Y + Region.Height - 2, Region.Width, 1, FlashDelay, 50, Color.Magenta);

			DelayedAction.screenFlashAfterDelay(.5f, FlashDelay, "wand");
			DelayedAction.functionAfterDelay(() => {
				Utility.addSprinklesToLocation(location, Region.X, Region.Y, Region.Width, Region.Height, 400, 40, Color.White);
				location.furniture.Remove(what);
				Game1.createItemDebris(
					ItemRegistry.Create("(T)" + PORTABLE_ID),
					(tile + new Vector2(.5f)) * Game1.tileSize,
					-1,
					location
				);
			}, FlashDelay);

			return false;
		}

		private static bool TryInsertHandCatalogue(Furniture what, Farmer who)
		{
			bool inserted =
				who is not null && who.ActiveItem is {QualifiedItemId: "(T)" + PORTABLE_ID } &&
				what.performObjectDropInAction(ItemRegistry.Create("(O)" + PORTABLE_ID), false, who);

			if (inserted)
				who.reduceActiveItemByOne();

			return inserted;
		}

		// TODO custom catalogue stacking
		private static bool TryDoCatalogueBehavior(Furniture what)
		{
			var heldShop = GetCatalogues(what.heldObject.Value, true);
			List<string> targetShops;

			switch (what.QualifiedItemId)
			{
				// Furniture catalogue
				case "(F)1226":
					if (heldShop.Count == 0)
						return false;

					targetShops = ["Furniture Catalogue", .. heldShop];
					break;

				// Wallpaper catalogue
				case "(F)1308":
					if (heldShop.Count == 0)
						return false;

					targetShops = ["Catalogue", .. heldShop];
					break;

				// All others
				default:

					// portable catalogue
					if (what.heldObject.Value?.ItemId == PORTABLE_ID)
					{
						targetShops = heldShop;
					}

					// custom catalogue
					else
					{
						targetShops = GetCatalogues(what, false);
						if (targetShops.Count <= 0)
							return false;

						targetShops.AddRange(heldShop);
					}
					break;
			}

			if (
				Config.EarlyDeluxe && targetShops.Count == 2 &&
				targetShops.Contains("Furniture Catalogue") && targetShops.Contains("Catalogue")
			)
			{
				targetShops = GetCollectorShops("Furniture Catalogue", "Catalogue");
			}
			else
			{
				int index = targetShops.IndexOf("Furniture Catalogue");
				if (index > 0)
				{
					targetShops.RemoveAt(index);
					targetShops.Insert(0, "Furniture Catalogue");
				}
			}

			Catalog.ShowCatalog(targetShops);
			return true;
		}
	}
}
