using HappyHomeDesigner.Framework;
using HappyHomeDesigner.Menus;
using StardewValley;
using StardewValley.Menus;
using StarModGen.Lib;
using System;
using System.Reflection;

namespace HappyHomeDesigner.Integration
{
	public static class CustomNPCPaintings
	{
		public static Action ShowMenu;

		private const string ID = "AvalonMFX.CustomNPCPaintings";

		[ModEvent]
		internal static void Init(object _, ModInitEventArgs e)
		{
			if (!e.Helper.ModRegistry.TryGetMod(ID, out var mod))
				return;

			if (!mod.Manifest.TryGetType("DynamicNPCPaintings.UI.Customiser", out var type))
			{
				LogWarn(I18n.Logging_Cnpcp_Notype());
				LogTrace("CNPC: no menu type");
				return;

			}

			ShowMenu = typeof(CustomNPCPaintings)
				.GetMethod(nameof(ShowMenuImpl), BindingFlags.Static | BindingFlags.NonPublic)
				.MakeGenericMethod(type).CreateDelegate<Action>();
		}

		private static void ShowMenuImpl<T>() where T: IClickableMenu, new()
		{
			Game1.activeClickableMenu = new T();
		}

		public static ClickableTextureComponent GetButton()
			=> ShowMenu is null ? null : new(new(0, 0, 64, 64), Catalog.MenuTexture, new(0, 97, 16, 16), 4f);
	}
}
