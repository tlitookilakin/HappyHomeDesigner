using HappyHomeDesigner.Data;
using HappyHomeDesigner.Framework;
using HappyHomeDesigner.Integration;
using HappyHomeDesigner.Menus;
using HappyHomeDesigner.Patches;
using HappyHomeDesigner.Widgets;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using System;
using System.Linq;

namespace HappyHomeDesigner
{
	public class ModEntry : Mod
	{
		public const string MOD_ID = "tlitookilakin.HappyHomeDesigner";
		public static readonly bool ANDROID = Constants.TargetPlatform is GamePlatform.Android;

		internal static IModHelper helper;
		internal static Config config;
		internal static ITranslationHelper i18n;
		internal static API api;

		private static readonly string[] greylist = [
			"bubuge.CommercializationOfStardewValley"
		];

		public override void Entry(IModHelper helper)
		{
			LoggerInstanceInitialize(Monitor);

			ModEntry.helper = helper;
			i18n = Helper.Translation;
			config = Helper.ReadConfig<Config>();
			api = new();

			WallOfShame(helper);

			helper.Events.GameLoop.GameLaunched += Launched;
			helper.Events.Input.ButtonPressed += OnButtonPressed;
			helper.Events.Input.ButtonReleased += OnButtonReleased;
			helper.Events.Input.MouseWheelScrolled += OnMouseScroll;
			helper.Events.Player.Warped += OnWarp;
			helper.Events.GameLoop.ReturnedToTitle += OnReturnToTitle;

			AssetManager.Init(Helper, config);
			InventoryWatcher.Init(Helper);
			Commands.BindAll(Helper);
			Debug.Init(Helper);
		}

		private void OnReturnToTitle(object sender, ReturnedToTitleEventArgs e)
		{
			Catalog.ActiveMenu.Value?.exitThisMenuNoSound();
		}

		public override object GetApi()
		{
			return api;
		}

		private void OnWarp(object sender, WarpedEventArgs e)
		{
			if (Catalog.ActiveMenu.Value is Catalog catalog)
				catalog.CloseAndDestroy();
		}

		private void OnMouseScroll(object sender, MouseWheelScrolledEventArgs e)
		{
			if (e.Delta is not 0 && Catalog.ActiveMenu.Value is Catalog catalog)
			{
				var mouse = Game1.getMousePosition(true);
				if (config.AlwaysLockScroll || catalog.isWithinBounds(mouse.X, mouse.Y))
				{
					catalog.receiveScrollWheelAction(-Math.Sign(e.Delta));
					e.Suppress();
				}
			}
		}

		private void OnButtonPressed(object sender, ButtonPressedEventArgs e)
		{
			if (!e.IsSuppressed() && Game1.activeClickableMenu is null && Catalog.TryApplyButton(e.Button, true))
				e.Button.Suppress();
		}

		private void OnButtonReleased(object sender, ButtonReleasedEventArgs e)
		{
			if (!e.IsSuppressed() && Game1.activeClickableMenu is null && Catalog.TryApplyButton(e.Button, false))
				e.Button.Suppress();
		}

		private void Launched(object sender, GameLaunchedEventArgs e)
		{
			IGMCM.Init(ModManifest, Helper);
			Patch(new(new(ModManifest.UniqueID)));

			AlternativeTextures.Init(Helper);
			CustomNPCPaintings.Init();
			Spacecore.Init();
			Calcifer.Init(helper);

			if (Helper.ModRegistry.IsLoaded("spacechase0.BiggerBackpack"))
				InventoryWrapper.modified_capacity = 48;
		}

		private static void Patch(HarmonyHelper harmony)
		{
			ReplaceShop.Apply(harmony);
			ItemCloneFix.Apply(harmony);
			FurnitureAction.Apply(harmony);
			InventoryCombine.Apply(harmony);
			SearchFocusFix.Apply(harmony);
			ItemReceive.Apply(harmony);
			HandCatalogue.Apply(harmony);
			CatalogFX.Apply(harmony);
			Misc.Apply(harmony);
			CraftablePlacement.Apply(harmony);
			Freeplace.Apply(harmony);

			AltTex.Apply(harmony);
			Compat.Apply(harmony);
			PreciseFurniture.Apply(harmony);
		}

		private static void WallOfShame(IModHelper Helper)
		{
			var active = greylist.Where(Helper.ModRegistry.IsLoaded).ToList();

			if (active.Count is 0)
				return;

			LogInfo(string.Format(Helper.Translation.Get("logging.aiModWarning"), active.Count, string.Join(", ", active)));
		}
	}
}
