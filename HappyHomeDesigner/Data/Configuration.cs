using HappyHomeDesigner.Framework;
using HappyHomeDesigner.StarModGen;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StarModGen.Lib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HappyHomeDesigner.Data;

[Config]
public partial class Configuration
{
	public static Configuration Cfg { get; private set; } = null!;

	public enum Recolor { Auto, Default, Overgrown, Vintage, Earthy, OldVintage }

	[ConfigPage("controls")]
	public bool CloseWithKey { get; set; } = true;

	[ConfigPage("controls")]
	public KeybindList GiveModifier { get; set; } = new(SButton.LeftShift);

	[ConfigPage("controls")]
	public KeybindList FavoriteModifier { get; set; } = new(SButton.LeftControl);

	public bool ExtendedCategories { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool FurnitureTooltips { get; set; } = true;

	public bool PauseTime { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool ReplaceFurnitureCatalog { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool ReplaceWallpaperCatalog { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool ReplaceRareCatalogs { get; set; } = true;

	[ConfigPage("controls")]
	public KeybindList ToggleShortcut { get; set; } = new(SButton.None);

	[ConfigPage("controls")]
	public bool AlwaysLockScroll { get; set; } = false;

	[ConfigPage("cheats")]
	public bool EarlyDeluxe { get; set; } = false;

	[ConfigPage("cheats")]
	public KeybindList OpenMenu { get; set; } = new(SButton.None);

	public Recolor UiSkin { get; set; } = Recolor.Default;

	[ConfigPage("cheats")]
	public bool EasierTrashCatalogue { get; set; } = true;

	public bool Magnify { get; set; } = false;

	[ConfigPage("tweaks")]
	[ConfigRange(Max = 5f, Min = 1f, Step = .1f)]
	public float MagnifyScale { get; set => field = Math.Clamp(value, 1f, 5f); } = 2f;

	[ConfigPage("tweaks")]
	public bool GMCMButton { get; set; } = true;

	[ConfigPage("controls")]
	public KeybindList QuickDelete { get; set; } = new(SButton.Delete);

	public bool PickupCraftables { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool ExpandSearch { get; set; } = true;

	public bool SeasonalOverlay { get; set; } = true;

	public bool DisableBlueprintChecks { get; set; } = false;

	[ConfigPage("tweaks")]
	[ConfigRange(Max = 800, Min = 400, Step = 40)]
	public int MenuWidth { get; set => field = Math.Clamp(value, 400, 800); } = 400;

	public bool EnableFreePlace { get; set; } = true;

	[ConfigPage("controls")]
	public KeybindList FreePlaceKeys { get; set; } = new(SButton.LeftControl);

	[ConfigPage("controls")]
	public KeybindList MoveFront { get; set; } = new(SButton.OemCloseBrackets);

	[ConfigPage("controls")]
	public KeybindList MoveBack { get; set; } = new(SButton.OemOpenBrackets);

	[ConfigPage("tweaks")]
	public bool AllowOverlap { get; set; } = true;

	[ConfigPage("tweaks")]
	public bool ReduceMotion { get; set; } = false;

	public bool CanShowConfigButton()
		=> GMCMButton && isRegistered;

	public void ShowConfig()
	{
		if (isRegistered)
			showConfigImpl();
	}

	partial void Registering(IGenericModConfigMenuApi api, IManifest manifest, IModHelper helper)
	{
		showConfigImpl = () => api.OpenModMenu(manifest);
		isRegistered = true;
		api.AddImage(manifest, () => AssetManager.LogoTexture, AssetManager.LogoTexture.Bounds, 2);
	}

	partial void Applied()
	{
		foreach (var h in staticHandlers)
			h?.Invoke(this);

		foreach (var p in handlers)
			p.Value?.Invoke(this);
	}

	private static readonly string[] uiNames =
		["ui", "ui_overgrown", "ui_vintage", "ui_earthy", "ui_vintage_old"];
	private static readonly string[] uiMods =
		["Maraluna.OvergrownFloweryInterface", "ManaKirel.VintageInterface2", "DaisyNiko.EarthyRecolour", "ManaKirel.VMI"];
	private static IModHelper helper;
	private bool isRegistered = false;
	private Action showConfigImpl;

	internal string UiName => UiSkin is Recolor.Auto ? GetAutoSkin() : uiNames[(int)UiSkin - 1];

	internal static void Setup(IModHelper Helper, IManifest Manifest)
	{
		helper = Helper;
		try
		{
			Cfg = helper.ReadConfig<Configuration>();
		}
		catch
		{
			Cfg = new();
			helper.WriteConfig(Cfg);
		}
		Cfg.Register(Helper, Manifest);
	}

	private static string GetAutoSkin()
	{
		for (int i = 1; i < uiMods.Length; i++)
		{
			string id = uiMods[i];
			if (helper.ModRegistry.IsLoaded(id))
				return uiNames[i + 1];
		}
		return "ui";
	}

	public event Action<Configuration> Changed
	{
		add
		{
			var host = value.Target;
			if (host is null)
			{
				staticHandlers.Add(value);
			}
			else
			{
				if (handlers.TryGetValue(host, out var handler))
					handlers.AddOrUpdate(host, handler + value);
				else
					handlers.AddOrUpdate(host, value);
			}
		}

		remove
		{
			if (staticHandlers.Remove(value))
				return;

			var host = value.Target;
			if (handlers.TryGetValue(host, out var handler))
			{
				handler -= value;
				if (handler is null)
					handlers.Remove(host);
				else
					handlers.AddOrUpdate(host, handler);
			}
		}
	}

	private readonly ConditionalWeakTable<object, Action<Configuration>> handlers = [];
	private readonly List<Action<Configuration>> staticHandlers = [];
}
