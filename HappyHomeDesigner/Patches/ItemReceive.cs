using HappyHomeDesigner.Framework;
using StardewValley;
using StarModGen.Lib;

namespace HappyHomeDesigner.Patches
{
	internal class ItemReceive
	{
		[ModEvent]
		public static void Apply(object _, ModInitEventArgs e)
		{
			e.Harmony
				.With<Farmer>(nameof(Farmer.GetItemReceiveBehavior)).Postfix(ChangeItemReceiveBehavior)
				.With(nameof(Farmer.OnItemReceived)).Postfix(ReceiveItem)
				.With<Item>(nameof(Item.checkForSpecialItemHoldUpMeessage)).Postfix(AddHoldUpMessage);
		}

		private static void ReceiveItem(Farmer __instance, Item item)
		{
			switch(item.QualifiedItemId)
			{
				case "(O)" + CARD_ID:
					if (__instance.hasOrWillReceiveMail(CARD_FLAG))
						return;

					__instance.mailReceived.Add(CARD_FLAG);
					Game1.PerformActionWhenPlayerFree(
						() => __instance.holdUpItemThenMessage(item, true)
					);
					break;

				case "(O)" + PORTABLE_ID:
					__instance.removeItemFromInventory(item);
					__instance.addItemToInventory(ItemRegistry.Create("(T)" + PORTABLE_ID));
					break;

				default:
					CollectorMailHelper.CheckAndMark(item.QualifiedItemId, __instance);
					break;
			}
		}

		private static string AddHoldUpMessage(string original, Item __instance)
		{
			if (__instance.QualifiedItemId is "(O)" + CARD_ID)
				return I18n.Item_Card_Receive();
			return original;
		}

		private static void ChangeItemReceiveBehavior(Item item, ref bool needsInventorySpace, ref bool showNotification)
		{
			switch (item.QualifiedItemId)
			{
				case "(O)" + CARD_ID:
					needsInventorySpace = false;
					showNotification = false;
					break;

				case "(O)" + PORTABLE_ID:
					needsInventorySpace = true;
					showNotification = false;
					break;
			}
		}
	}
}
