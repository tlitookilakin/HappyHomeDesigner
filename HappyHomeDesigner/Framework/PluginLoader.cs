using HappyHomeDesigner.Integration;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StarModGen.Lib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HappyHomeDesigner.Framework
{
	internal class PluginLoader
	{
		private static readonly KeyValuePair<string, string>[] pluginNames = [
			new("PeacefulEnd.AlternativeTextures", "AlternativeTextures")
		];
		private static readonly List<PluginEntry> plugins = [];

		[ModEvent]
		internal static void Init(object _, ModInitEventArgs e)
		{
			foreach (var name in pluginNames)
			{
				if (!e.Helper.ModRegistry.IsLoaded(name.Key))
					continue;

				string? err = null;
				try
				{
					err = LoadPlugin(name.Value, e.Helper);
				}
				catch (Exception ex)
				{
					err = "An exception occurred, see log for details.";
					LogTrace(ex.ToString());
				}

				if (err != null)
				{
					LogError($"Plugin for {name.Key} failed to initialize: {err}");
				}
				else
				{
					LogInfo($"Successfully loaded plugin for {name.Key}.");
				}
			}

			foreach (var plugin in plugins)
				plugin.Init(e.Helper, e.Api, e.Monitor);
		}

		[ModEvent]
		internal static void GameLaunched(object sender, GameLaunchedEventArgs e)
		{
			foreach (var plugin in plugins)
				plugin.GameLaunched();
		}

		private static string? LoadPlugin(string name, IModHelper helper)
		{
			var filename = $"HappyHomeDesigner.{name}.dll";
			var asm = Assembly.LoadFile(Path.Join(helper.DirectoryPath, filename));

			var entry = asm.GetExportedTypes().FirstOrDefault(t => t.IsAssignableTo(typeof(PluginEntry)));
			if (entry is null)
				return "No public entrypoint detected.";

			var cons = entry.GetConstructor(Type.EmptyTypes);
			if (cons is null)
				return "No available constructor.";

			var instance = (PluginEntry)cons.Invoke(null);
			plugins.Add(instance);

			return null;
		}
	}
}
