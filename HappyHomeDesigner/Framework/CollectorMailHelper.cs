using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Delegates;
using StarModGen.Lib;
using System;
using System.Linq;
using static StardewValley.GameStateQuery;

namespace HappyHomeDesigner.Framework
{
	internal class CollectorMailHelper
	{
		private static readonly string[] RareCatalogueIDs = 
			["(F)JunimoCatalogue", "(F)WizardCatalogue", "(F)TrashCatalogue", "(F)JojaCatalogue", "(F)RetroCatalogue"];

		[ModEvent]
		internal static void Init(object _, ModInitEventArgs e)
		{
			Register($"{MOD_ID}_RARE_CATALOGUES", RareCatalogueQuery);
		}

		[ModEvent]
		internal static void SaveLoaded(object _, SaveLoadedEventArgs e)
		{
			foreach (var id in RareCatalogueIDs)
			{
				if (Game1.MasterPlayer.modData.ContainsKey($"{MOD_ID}_Found_{id}"))
					Game1.player.stats.Set(id, 1u);
			}
		}

		internal static void CheckAndMark(string id, Farmer who)
		{
			if (id.StartsWith($"(F){MOD_ID}_") || id is "(F)1226" or "(F)1308" || RareCatalogueIDs.Contains(id))
				who.stats.Set(id, 1u);
		}

		private static bool RareCatalogueQuery(string[] query, GameStateQueryContext context)
		{
			if (!ArgUtility.TryGet(query, 1, out var type, out var err, false, "Type"))
				return Helpers.ErrorResult(query, err);

			if (type is not ("Any" or "All"))
				return Helpers.ErrorResult(query, $"Type '{type}' is not valid; must be 'Any' or 'All'.");

			bool any = type is "Any";

			return Helpers.WithPlayer(
				context.Player,
				ArgUtility.TryGet(query, 2, out var name, out _) ? name : "Current",
				(who) => any 
				? RareCatalogueIDs.Any(id => who.stats.Get(id) != 0u || who.Items.CountId(id) != 0) 
				: !RareCatalogueIDs.Any(id => who.stats.Get(id) == 0 && who.Items.CountId(id) == 0)
			);
		}
	}
}
