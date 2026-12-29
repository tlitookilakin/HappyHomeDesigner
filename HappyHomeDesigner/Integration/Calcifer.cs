using HappyHomeDesigner.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Reflection;
using StarModGen.Lib;

namespace HappyHomeDesigner.Integration
{
	internal class Calcifer : IHomeDesignerAPI.ICatalogueProvider
	{
		public static bool Active { get; private set; } = false;
		private const string CALCIFER_ID = "sophie.Calcifer";
		private const string ACTIONS_PATH = $"{CALCIFER_ID}/FurnitureActions";

		private static IAssetName ActionsName;
		private static Func<object> LoadData;
		private static IModHelper helper = null!;
		private static API api = null!;

		[ModEvent]
		internal static void Init(object _, ModInitEventArgs e)
		{
			helper = e.Helper;
			api = e.Api;
		}

		[ModEvent]
		internal static void Launch(object _, GameLaunchedEventArgs e)
		{
			Active = helper.ModRegistry.TryGetMod(CALCIFER_ID, out var mod);

			if (!Active)
				return;

			ActionsName = helper.GameContent.ParseAssetName(ACTIONS_PATH);
			helper.Events.Content.AssetsInvalidated += Invalidated;

			if (!mod.Manifest.TryGetType("Calcifer.Features.FurnitureActionData", out var type))
			{
				LogWarn("Could not find Calcifer data model. Calcifer integration failed.");
				Active = false;
				return;
			}

			LoadData = typeof(Calcifer)
				.GetMethod(nameof(LoadAsset), BindingFlags.Static | BindingFlags.NonPublic)
				.MakeGenericMethod(type)
				.CreateDelegate<Func<object>>(helper.GameContent);

			api.AddCatalogueProvider(new Calcifer());
		}

		private static void Invalidated(object sender, AssetsInvalidatedEventArgs e)
		{
			if (e.Equals(ActionsName))
				api.InvalidateProviderCache();
		}

		public IEnumerable<KeyValuePair<string, string>> GetCatalogues()
		{
			List<KeyValuePair<string, string>> pairs = [];
			var shops = ModUtilities.GetCollectorShops().ToHashSet();

			foreach(dynamic pair in (IEnumerable)LoadData())
			{
				string key = pair.Key;
				var actions = (IEnumerable<dynamic>)pair.Value.TileActions;
				if (actions is null)
					continue;

				string value = actions.FirstOrDefault(static a => a.TileAction is string s && s.StartsWith("OpenShop"))?.TileAction;

				if (value is null)
					continue;

				var split = value.Split(' ');
				if (split.Length < 2)
					continue;

				var shopId = split[1];
				if (!shops.Contains(shopId))
					continue;

				pairs.Add(new(key, shopId));
			}

			return pairs;
		}

		private static object LoadAsset<T>(IGameContentHelper helper) where T : class
		{
			return helper.Load<Dictionary<string, T>>(ActionsName);
		}
	}
}
