using HappyHomeDesigner.Menus;
using StardewModdingAPI.Events;
using StardewValley;
using StarModGen.Lib;
using System;

namespace HappyHomeDesigner.Framework;

internal static class Input
{
	[ModEvent]
	internal static void OnMouseScroll(object sender, MouseWheelScrolledEventArgs e)
	{
		if (e.Delta is not 0 && Catalog.ActiveMenu.Value is Catalog catalog)
		{
			var mouse = Game1.getMousePosition(true);
			if (Config.AlwaysLockScroll || catalog.isWithinBounds(mouse.X, mouse.Y))
			{
				catalog.receiveScrollWheelAction(-Math.Sign(e.Delta));
				e.Suppress();
			}
		}
	}

	[ModEvent]
	internal static void OnButtonPressed(object sender, ButtonPressedEventArgs e)
	{
		if (!e.IsSuppressed() && Game1.activeClickableMenu is null && Catalog.TryApplyButton(e.Button, true))
			e.Button.Suppress();
	}

	[ModEvent]
	internal static void OnButtonReleased(object sender, ButtonReleasedEventArgs e)
	{
		if (!e.IsSuppressed() && Game1.activeClickableMenu is null && Catalog.TryApplyButton(e.Button, false))
			e.Button.Suppress();
	}
}
