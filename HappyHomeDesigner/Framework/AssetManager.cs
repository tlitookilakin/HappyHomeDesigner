using HappyHomeDesigner.Data;
using HappyHomeDesigner.Menus;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Shops;
using StarModGen.Lib;
using System.Collections.Generic;

namespace HappyHomeDesigner.Framework;

public partial class AssetManager
{
	[Asset("LooseSprites/Book_Animation")]
	public static partial Texture2D BookSpriteSheet { get; }

	[Asset("/Collections", "assets/data/collections.json")]
	public static partial Dictionary<string, StyleCollection> Collections { get; }

	[Asset("/UI")]
	public static partial Texture2D MenuTexture { get; }

	[Asset("/Overlay", "assets/textures/season_overlay.png")]
	public static partial Texture2D OverlayTexture { get; }

	[Asset("/Catalogue", "assets/textures/catalog.png")]
	public static partial Texture2D ItemTexture { get; }

	[Asset("/Logo", "assets/textures/logo.png")]
	public static partial Texture2D LogoTexture { get; }

	private static IModContentHelper ModContent;
	private static readonly string[] RareCatalogueShops =
		["JunimoFurnitureCatalogue", "TrashFurnitureCatalogue", "RetroFurnitureCatalogue", "WizardFurnitureCatalogue", "JojaFurnitureCatalogue"];
	private static IAssetName FurnitureName;

	[ModEvent]
	public static void Init(object _, ModInitEventArgs e)
	{
		ModContent = e.Helper.ModContent;
		FurnitureName = e.Helper.GameContent.ParseAssetName("Data/Furniture");
		Config.Changed += ReloadIfNecessary;
	}

	private static void ReloadIfNecessary(Configuration cfg)
	{
		__MenuTexture?.Invalidate();
	}

	[ModEvent]
	internal static void AssetInvalidated(object sender, AssetsInvalidatedEventArgs e)
	{
		foreach (var name in e.NamesWithoutLocale)
		{
			if (name.Equals(FurnitureName))
			{
				Catalog.EmptyMenuCache(true);
				return;
			}
		}
	}

	[AssetLoad("/UI")]
	[AssetPriority("Exclusive")]
	internal static Texture2D LoadUI()
		=> ModContent.Load<Texture2D>($"assets/skins/{Config.UiName}.png");

	[AssetEdit("Data/Mail")]
	internal static void AddMail(IAssetData asset)
	{
		if (asset.Data is Dictionary<string, string> data)
		{
			data.TryAdd(CARD_MAIL,
				$"[letterbg Mods/{MOD_ID}/Mail 0]^{I18n.Mail_CollectorAcceptance_Text()}" +
				$" ^ ^\t\t-Esme Blackbriar%item id (O){CARD_ID} 1 %%[#]{I18n.Mail_CollectorAcceptance_Name()}"
			);

			data.TryAdd(FAIRY_MAIL,
				$"[textcolor cyan][letterbg 2]^{I18n.Mail_FairyDust_Text()}[#]{I18n.Mail_FairyDust_Name()}"
			);

			data.TryAdd(COLLECTOR_MAIL,
				$"[letterbg Mods/{MOD_ID}/Mail 0]^{I18n.Mail_StartCollection_Text()}[#]{I18n.Mail_StartCollection_Name()}"
			);

			data.TryAdd(DELUXE_MAIL,
				$"{I18n.Mail_CombineCatalogs_Text()}%item id (F){CATALOGUE_ID} 1 %%[#]{I18n.Mail_CombineCatalogs_Name()}"
			);
		}
	}

	[AssetEdit("Data/Shops")]
	internal static void TagShops(IAssetData asset)
	{
		if (asset.Data is Dictionary<string, ShopData> data)
		{
			for (int i = 0; i < RareCatalogueShops.Length; i++)
				if (data.TryGetValue(RareCatalogueShops[i], out var rare))
					(rare.CustomFields ??= [])["HappyHomeDesigner/Catalogue"] = "True";

			var local = ModContent.Load<Dictionary<string, ShopItemData>>("assets/data/shops.json");

			if (data.TryGetValue("Carpenter", out var shop))
			{
				AddShopEntry(local, shop.Items, "CollectorsCatalogue");
				AddShopEntry(local, shop.Items, "BlueprintBook");
			}

			if (Config.EasierTrashCatalogue && data.TryGetValue("ShadowShop", out shop))
				AddShopEntry(local, shop.Items, "TrashCatalogue");

			#if DEBUG
			if (data.TryGetValue("Catalogue", out var catalogue))
			{
				AddShopEntry(local, shop.Items, "DEBUG_HOUSEPLANT");
				AddShopEntry(local, shop.Items, "DEBUG_STONE");
			}
			#endif
		}
	}

	private static void AddShopEntry(Dictionary<string, ShopItemData> from, List<ShopItemData> to, string which)
	{
		if (!from.TryGetValue(which, out var entry))
		{
			LogError($"Required shop data '{which}' missing from mod assets. Some files may be corrupted, please reinstall this mod.");
			return;
		}

		entry.Condition = from[which].Condition?.Replace("{{ModId}}", MOD_ID);
		entry.ItemId = from[which].ItemId.Replace("{{ModId}}", MOD_ID);
		entry.PerItemCondition = from[which].PerItemCondition?.Replace("{{ModId}}", MOD_ID);
		entry.Id = $"{MOD_ID}_{which}";

		to.Add(entry);
	}
}
