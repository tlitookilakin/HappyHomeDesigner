using HappyHomeDesigner.Menus;
using StardewValley;
using System.Collections.Generic;
using System.Linq;

namespace HappyHomeDesigner.Framework
{
	public class API : IHomeDesignerAPI
	{
		private readonly HashSet<IHomeDesignerAPI.ICatalogueProvider> catalogueProviders = [];
		private readonly HashSet<IHomeDesignerAPI.IItemVariantProvider> variantProviders = [];
		private Dictionary<string, string> shopsByFurniture;
		private Dictionary<string, string> furnitureByShops;

		public Dictionary<string, string> ShopsByFurniture
		{
			get
			{
				if (shopsByFurniture is null)
					ReloadCache();
				return shopsByFurniture;
			}
		}
		public Dictionary<string, string> FurnitureByShops
		{
			get
			{
				if (furnitureByShops is null)
					ReloadCache();
				return furnitureByShops;
			}
		}

		public bool IsCatalogOpen => Catalog.ActiveMenu.Value != null;

		public IHomeDesignerAPI.IShareService CurrentSharingService { get; set; }

		public void AddCatalogueProvider(IHomeDesignerAPI.ICatalogueProvider provider)
		{
			catalogueProviders.Add(provider);
		}

		public void AddItemVariantProducer(IHomeDesignerAPI.IItemVariantProvider provider)
		{
			variantProviders.Add(provider);
		}

		public void InvalidateProviderCache()
		{
			shopsByFurniture = null;
			furnitureByShops = null;
		}

		public bool TryOpenCatalogue(params IEnumerable<string> catalogues)
		{
			if (!catalogues.Any())
				catalogues = ModUtilities.GetCollectorShops("Furniture Catalogue", "Catalogue");

			Catalog.ShowCatalog(catalogues);

			return Catalog.ActiveMenu.Value != null;
		}

		public void SetupVariants()
		{
			foreach (var provider in variantProviders)
				provider.Setup();
		}

		public bool HasVariant(Item what, string season)
		{
			foreach (var provider in variantProviders)
				if (provider.HasAnyVariants(what, season))
					return true;

			return false;
		}

		public IEnumerable<Item> GetVariants(Item source)
		{
			return variantProviders.SelectMany(p => p.CreateVariantsFor(source));
		}

		private void ReloadCache()
		{
			var pairs = catalogueProviders.SelectMany(p => p.GetCatalogues());

			shopsByFurniture = [];
			furnitureByShops = [];

			// can't use constructor because it will throw on duplicate
			// overwriting may cause some oddness but should be okay
			foreach (var (item, shop) in pairs)
			{
				shopsByFurniture[item] = shop;
				furnitureByShops[shop] = item;
			}
		}
	}
}
