using HappyHomeDesigner.Framework;
using HappyHomeDesigner.Widgets;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using System;
using SConstants = StardewModdingAPI.Constants;
using System.Runtime.CompilerServices;
using HappyHomeDesigner.StarModGen;
using StarModGen.Lib;
using HappyHomeDesigner.Data;

[assembly: InternalsVisibleTo("HappyHomeDesigner.AlternativeTextures")]
namespace HappyHomeDesigner
{
	public class ModEntry : Mod
	{
		public static readonly bool ANDROID = SConstants.TargetPlatform is GamePlatform.Android;

		[ModEvent]
		internal static event EventHandler<ModInitEventArgs> InitMod;

		private API api;

		public override void Entry(IModHelper helper)
		{
			LoggerInstanceInitialize(Monitor);
			EventBus.Register(helper);
			I18n.Init(helper.Translation);
			Configuration.Setup(Helper, ModManifest);
			AssetHelper.Init(helper, Monitor);
			api = new();

			InitMod?.Invoke(this, new(helper, api, new(new(MOD_ID), Monitor), Monitor));
			Helper.Events.GameLoop.GameLaunched += Launched;
		}

		public override object GetApi()
			=> api;

		internal void Launched(object sender, GameLaunchedEventArgs e)
		{
			if (Helper.ModRegistry.IsLoaded("spacechase0.BiggerBackpack"))
				InventoryWrapper.modified_capacity = 48;
		}
	}

	public record ModInitEventArgs(IModHelper Helper, API Api, HarmonyHelper Harmony, IMonitor Monitor);
}
