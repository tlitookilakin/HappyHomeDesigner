using HappyHomeDesigner.Data;
using StardewModdingAPI;
using StardewValley;
using StarModGen.Lib;
using System;
using System.Collections.Generic;

namespace HappyHomeDesigner.Framework
{
	public static class DataService
	{
		public const string PATH = MOD_ID + "_Layouts";

		private static IDataHelper Data = null!;

		[ModEvent]
		public static void Init(object _, ModInitEventArgs e)
		{
			Data = e.Helper.Data;
		}

		public static List<RoomLayoutData> GetLayoutsFor(GameLocation where)
		{
			List<RoomLayoutData> entries = null;
			try
			{
				entries = Data.ReadGlobalData<List<RoomLayoutData>>($"{PATH}_{where.Name.SanitizeFilename()}");
			}
			catch (Exception e)
			{
				LogWarn($"Error loading layouts for location '{where.Name}':\n{e}");
			}
			return entries ?? [];
		}

		public static void SaveLayoutsFor(GameLocation where, IList<RoomLayoutData> data)
		{
			try
			{
				Data.WriteGlobalData($"{PATH}_{where.Name.SanitizeFilename()}", data);
			}
			catch(Exception e)
			{
				LogWarn($"Error saving layouts for location '{where.Name}':\n{e}");
			}
		}

		public static IEnumerable<string> GetFavoritesFor(Farmer who, string key)
		{
			IEnumerable<string> favs = null;
			string altKey = key.Replace('/', '_');

			if (!Context.IsSplitScreen || who.IsMainPlayer)
				favs = Data.ReadGlobalData<IEnumerable<string>>(altKey);

			if (favs is null)
			{
				if (Game1.player.modData.TryGetValue(key, out var s))
					favs = s.Split('	', StringSplitOptions.RemoveEmptyEntries);
				else
					favs = [];
			}

			return favs;
		}

		public static void SaveFavoritesFor(Farmer who, string key, IEnumerable<string> favorites)
		{
			string altKey = key.Replace('/', '_');

			if (!Context.IsSplitScreen || who.IsMainPlayer)
			{
				Data.WriteGlobalData(altKey, favorites);
				who.modData.Remove(key);
				return;
			}
			
			who.modData[key] = string.Join('	', favorites);
		}
	}
}
