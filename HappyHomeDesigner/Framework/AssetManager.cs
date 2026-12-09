using HappyHomeDesigner.Data;
using HappyHomeDesigner.Menus;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Powers;
using StardewValley.GameData.Shops;
using StardewValley.GameData.Tools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HappyHomeDesigner.Framework
{
	internal class AssetManager
	{
		private static bool IsClientMode
		{
			get;
			set
			{
				if (field == value)
					return;

				field = value;

				foreach (var asset in rawAssets)
					if (asset.IsServer)
						asset.Invalidate(true);
			}
		} = false;

		private static readonly string[] RareCatalogueShops = 
			["JunimoFurnitureCatalogue", "TrashFurnitureCatalogue", "RetroFurnitureCatalogue", "WizardFurnitureCatalogue", "JojaFurnitureCatalogue"];

		public static bool ClientMode => IsClientMode;

		#region asset storage

		/// <summary>Vanilla flipping book sprite</summary>
		public static Texture2D BookSpriteSheet
			=> bookSprite.Value;
		private static Asset<Texture2D> bookSprite;

		/// <summary>Style collections asset</summary>
		public static Dictionary<string, StyleCollection> Collections 
			=> collections.Value;
		private static Asset<Dictionary<string, StyleCollection>> collections;

		/// <summary>Menu Texture</summary>
		public static Texture2D MenuTexture
			=> menuTexture.Value;
		private static Asset<Texture2D> menuTexture;

		/// <summary>Overlay Texture</summary>
		public static Texture2D OverlayTexture
			=> overlayTexture.Value;
		private static Asset<Texture2D> overlayTexture;

		/// <summary>Regular item textures</summary>
		public static Texture2D ItemTexture
			=> itemTexture.Value;
		private static Asset<Texture2D> itemTexture;

		/// <summary>Mod logo</summary>
		public static Texture2D LogoTexture
			=> logoTexture.Value;
		private static Asset<Texture2D> logoTexture;

		#endregion

		// asset handling
		private static readonly Dictionary<IAssetName, IAsset> assets = [];
		private static readonly Dictionary<string, IAsset> caches = [];
		private static readonly Dictionary<string, IAsset> fileNames = [];
		private static readonly IAsset[] rawAssets = 
		[
			new Asset<Texture2D>("ui", $"Mods/{MOD_ID}/UI", false, load: LoadUI, priority: AssetLoadPriority.Exclusive),
			new Asset<Texture2D>("items", $"Mods/{MOD_ID}/Catalogue", false, "assets/textures/catalog.png"),
			new Asset<Texture2D>("mailbg", $"Mods/{MOD_ID}/Mail", false, "assets/textures.mail.png"),
			new Asset<Texture2D>("overlay", $"Mods/{MOD_ID}/Overlay", false, "assets/textures/season_overlay.png"),
			new Asset<Dictionary<string, string>>("strings", $"Mods/{MOD_ID}/Strings", false, load: () => new Dictionary<string, string>(TranslationKeys)),
			new Asset<Dictionary<string, StyleCollection>>(
				"collections", $"Mods/{MOD_ID}/Collections", false,
				load: () => new Dictionary<string, StyleCollection>(StringComparer.OrdinalIgnoreCase)
			),
			new Asset<Texture2D>("booksprite", "LooseSprites/Book_Animation", false),
			new Asset<Dictionary<string, string>>("furniture", "Data/Furniture", true, edit: BindInclude<string>("assets/data/furniture.json")),
			new Asset<Dictionary<string, PowersData>>("powers", "Data/Powers", true, edit: BindInclude<PowersData>("assets/data/powers.json")),
			new Asset<Dictionary<string, ObjectData>>("objects", "Data/Objects", true, edit: BindInclude<ObjectData>("assets/data/objects.json")),
			new Asset<Dictionary<string, string>>("mail", "Data/Mail", true, edit: AddMail),
			new Asset<Dictionary<string, string>>("tools", "Data/Tools", true, edit: BindInclude<ToolData>("assets/data/tools.json")),
			new Asset<Dictionary<string, ShopData>>("shops", "Data/Shops", false, edit: TagShops),
			new Asset<Texture2D>("logo", $"Mods/{MOD_ID}/Logo", false, "assets/textures/logo.png"),
		];

		private static IEnumerable<KeyValuePair<string, string>> TranslationKeys;
		private static IModContentHelper ModContent;
		private static IGameContentHelper GameContent;

		private static IAssetName FurnitureName;

		public static void Init(IModHelper helper, Config config)
		{
			ModContent = helper.ModContent;
			GameContent = helper.GameContent;
			TranslationKeys = helper.Translation.GetTranslations().Select(static t => new KeyValuePair<string, string>(t.Key, t));
			DynamicSprites.Initialize(helper);

			foreach (var raw in rawAssets)
				raw.Initialize(helper, assets, caches);
			ConnectProperties();

			FurnitureName = helper.GameContent.ParseAssetName("Data/Furniture");

			helper.Events.Content.AssetRequested += AssetRequested;
			helper.Events.Content.AssetsInvalidated += AssetInvalidated;
			helper.Events.Multiplayer.PeerConnected += OnConnect;
			helper.Events.GameLoop.ReturnedToTitle += ResetClientMode;
			config.Changed += ReloadIfNecessary;
		}

		private static void ResetClientMode(object sender, ReturnedToTitleEventArgs e)
		{
			IsClientMode = false;
		}

		private static void OnConnect(object sender, PeerConnectedEventArgs e)
		{
			if (!e.Peer.IsHost)
				return;

			IsClientMode = !e.Peer.HasSmapi || e.Peer.GetMod(MOD_ID) is null;
		}

		private static void ReloadIfNecessary(Config cfg)
		{
			caches["ui"].Invalidate(true);
		}

		private static void ConnectProperties()
		{
			collections = (Asset<Dictionary<string, StyleCollection>>)caches["collections"];
			bookSprite = (Asset<Texture2D>)caches["booksprite"];
			menuTexture = (Asset<Texture2D>)caches["ui"];
			overlayTexture = (Asset<Texture2D>)caches["overlay"];
			itemTexture = (Asset<Texture2D>)caches["items"];
			logoTexture = (Asset<Texture2D>)caches["logo"];

			#if DEBUG
			foreach (var asset in rawAssets)
				if (asset.Source != null)
					fileNames[PathUtilities.NormalizePath(asset.Source)] = asset;

			HotReload.FileUpdated += HotReloadAssets;
			#endif
		}

		#if DEBUG
		private static void HotReloadAssets(string file)
		{
			if (fileNames.TryGetValue(file, out var asset))
			{
				asset.Invalidate(true);
			}
			else if (file.StartsWith(Path.Join("assets", "data")))
			{
				var name = Path.GetFileNameWithoutExtension(file) switch
				{
					"tools" => "Data/Tools",
					"furniture" => "Data/Furniture",
					"objects" => "Data/Objects",
					"powers" => "Data/Powers",
					"shops" => "Data/Shops",
					_ => null
				};

				if (name is null)
					return;

				GameContent.InvalidateCache(name);
			}
		}
		#endif

		private static void AssetInvalidated(object sender, AssetsInvalidatedEventArgs e)
		{
			foreach (var name in e.NamesWithoutLocale)
			{
				if (assets.TryGetValue(name, out var asset))
					asset.Invalidate();
				else if (name.Equals(FurnitureName))
					Catalog.EmptyMenuCache(true);
			}
		}

		private static void AssetRequested(object sender, AssetRequestedEventArgs e)
		{
			if (assets.TryGetValue(e.NameWithoutLocale, out var asset))
				asset.HandleRequest(e);
		}

		private static Action<IAssetData> BindInclude<T>(string local)
			=> ModUtilities.BindWith<Action<IAssetData>>(IncludeAsset<T>, local);

		private static void IncludeAsset<T>(string local, IAssetData raw)
		{
			var dict = raw.Data as IDictionary<string, T> ?? raw.AsDictionary<string, T>().Data;
			var entries = ModContent.Load<JObject>(local);

			foreach (var entry in entries)
			{
				var key = entry.Key is ['/', ..] ? $"{MOD_ID}_{entry.Key[1..]}" : entry.Key;
				JToken value = entry.Value;
				if (entry.Value is JObject child)
				{
					value = new JObject();
					foreach (var field in child)
					{
						var k = field.Key is ['/', ..] ? $"{MOD_ID}_{field.Key[1..]}" : field.Key;
						var v = field.Value.Type is JTokenType.String ? field.Value.Value<string>().Replace("@", MOD_ID) : field.Value;
						value[k] = v;
					}
				}
				else if (entry.Value.Type is JTokenType.String)
				{
					value = new JValue(entry.Value.ToString().Replace("@", MOD_ID));
				}
				dict[key] = value.ToObject<T>();
			}
		}

		private static Texture2D LoadUI()
			=> ModContent.Load<Texture2D>($"assets/skins/{ModEntry.config.UiName}.png");

		private static void AddMail(IAssetData asset)
		{
			if (asset.Data is Dictionary<string, string> data)
			{
				data.TryAdd(CARD_MAIL,
					$"[letterbg Mods/{MOD_ID}/Mail 0]^{Game1.content.LoadString($"{TEXT_PATH}:mail.collectorAcceptance.text")}" +
					$" ^ ^\t\t-Esme Blackbriar%item id (O){CARD_ID} 1 %%[#]{Game1.content.LoadString($"{TEXT_PATH}:mail.collectorAcceptance.name")}"
				);

				data.TryAdd(FAIRY_MAIL,
					$"[letterbg 2]{Game1.content.LoadString($"{TEXT_PATH}:mail.fairyDust.text")}[#]{Game1.content.LoadString($"{TEXT_PATH}:mail.fairyDust.name")}"
				);
			}
		}

		private static void TagShops(IAssetData asset)
		{
			if (asset.Data is Dictionary<string, ShopData> data)
			{
				for (int i = 0; i < RareCatalogueShops.Length; i++)
					if (data.TryGetValue(RareCatalogueShops[i], out var shop))
						(shop.CustomFields ??= [])["HappyHomeDesigner/Catalogue"] = "True";

				if (!IsClientMode)
				{
					var local = ModContent.Load<Dictionary<string, ShopItemData>>("assets/data/shops.json");

					if (data.TryGetValue("Carpenter", out var shop))
					{
						AddShopEntry(local, shop.Items, "CollectorsCatalogue");
						AddShopEntry(local, shop.Items, "BlueprintBook");
					}

					if (ModEntry.config.EasierTrashCatalogue && data.TryGetValue("ShadowShop", out shop))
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
		}

		private static void AddShopEntry(Dictionary<string, ShopItemData> from, List<ShopItemData> to, string which)
		{
			if (!from.TryGetValue(which, out var entry))
			{
				LogError($"Required shop data '{which}' missing from mod assets. Some files may be corrupted, please reinstall this mod.");
				return;
			}

			entry.Condition = from[which].Condition?.Replace("@", MOD_ID);
			entry.ItemId = from[which].ItemId.Replace("@", MOD_ID);
			entry.PerItemCondition = from[which].PerItemCondition?.Replace("@", MOD_ID);
			entry.Id = $"{MOD_ID}_{which}";

			to.Add(entry);
		}

		public static Effect? LoadEffect(string path, string? asm = null)
		{
			asm ??= Assembly.GetCallingAssembly().GetName().Name;
			var fname = Path.Join(HotReload.FolderPath, path);
			try
			{
				using Stream stream =
#if DEBUG
				File.OpenRead(Path.Join(HotReload.FolderPath, path));
#else
				typeof(ModUtilities).Assembly.GetManifestResourceStream(asm + '.' + path.Replace('/', '.').Replace('\\', '.'));
#endif

				using var reader = new BinaryReader(stream);
				return new(Game1.graphics.GraphicsDevice, reader.ReadBytes((int)stream.Length));
			}
			catch (Exception e)
			{
				LogError($"Could not load effect '{path}':\n{e}");
				return null;
			}
		}
	}
}
