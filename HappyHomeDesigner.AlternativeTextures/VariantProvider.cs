using AlternativeTextures.Framework.Models;
using HappyHomeDesigner;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using System.Reflection;

namespace AlternativeTexturesPlugin;

internal class VariantProvider : IHomeDesignerAPI.IItemVariantProvider
{
	private HashSet<string> Index = [];
	private readonly IReflectedField<List<AlternativeTextureModel>> listField;
	private readonly Func<string, string, Season, List<AlternativeTextureModel>> getModels;
	private readonly Func<AlternativeTextureModel, string> seasonGetter; 
	private readonly Func<string, int, bool> isVariationDisabled;

	internal VariantProvider(IModHelper helper)
	{
		var managerField = 
			typeof(AlternativeTextures.AlternativeTextures)
			.GetField("textureManager", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)!;
		var manager = managerField.GetValue(null)!;
		var config = typeof(AlternativeTextures.AlternativeTextures)!
			.GetField("modConfig", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

		listField = helper.Reflection.GetField<List<AlternativeTextureModel>>(manager, "_alternativeTextures");
		getModels = managerField.FieldType
			.GetMethod("GetAvailableTextureModels", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, [typeof(string), typeof(string), typeof(Season)])!
			.CreateDelegate<Func<string, string, Season, List<AlternativeTextureModel>>>(manager);
		seasonGetter = typeof(AlternativeTextureModel)
			!.GetProperty("Season", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetMethod
			!.CreateDelegate<Func<AlternativeTextureModel, string>>();
		isVariationDisabled = config.GetType()
			!.GetMethod("IsTextureVariationDisabled", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
			!.CreateDelegate<Func<string, int, bool>>(config);
	}

	public IEnumerable<Item> CreateVariantsFor(Item item)
	{
		GetId(item, out var id, out var name);

		foreach (var model in getModels(id, name, Game1.GetSeasonForLocation(Game1.currentLocation)))
		{
			var mid = model.GetId();
			var manualVariations = model.ManualVariations.Where(v => v.Id != -1);
			if (manualVariations.Any())
			{
				foreach (var variation in manualVariations)
				{
					if (!isVariationDisabled(mid, variation.Id))
						yield return GetVariant(variation.Id.ToString(), variation.Name, model, item.getOne());
				}
			}
			else
			{
				for (int v = 0; v < model.Variations; v++)
				{
					if (!isVariationDisabled(mid, v))
						yield return GetVariant(v.ToString(), "", model, item.getOne());
				}
			}
		}
	}

	public bool HasAnyVariants(Item item, string season)
	{
		GetId(item, out var id, out var name);
		return
				Index.Contains(id) || Index.Contains(name) ||
				Index.Contains($"{id}_{season}") || Index.Contains($"{name}_{season}");
	}

	public void Setup()
	{
		HashSet<string> set = [];
		foreach (var name in listField.GetValue())
			set.Add(name.GetNameWithSeason());
		Index = set;
	}

	private static void GetId(Item item, out string id, out string name)
	{
		string prefix = 
			item is Furniture ? "Furniture_" :
			item is StardewValley.Object ? "Craftable_" :
			"";

		id = prefix + item.ItemId;
		name = prefix + item.Name;
	}

	private Item GetVariant(string id, string name, AlternativeTextureModel model, Item furn)
	{
		furn.modData[KEY_OWNER] = model.Owner;
		furn.modData[KEY_NAME] = model.GetId();
		furn.modData[KEY_VARIATION] = id;
		furn.modData[KEY_SEASON] = seasonGetter(model);
		furn.modData[KEY_DISPLAY_NAME] = name;
		return furn;
	}
}
