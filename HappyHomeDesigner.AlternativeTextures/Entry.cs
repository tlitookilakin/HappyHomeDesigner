using HappyHomeDesigner;
using HappyHomeDesigner.Integration;
using StardewModdingAPI;

namespace AlternativeTexturesPlugin;

public class Entry : PluginEntry
{
	internal IHomeDesignerAPI api = null!;
	internal IModHelper helper = null!;
	internal IMonitor monitor = null!;

	public override void Init(IModHelper helper, IHomeDesignerAPI api, IMonitor monitor)
	{
		this.api = api;
		this.helper = helper;
		this.monitor = monitor;
	}

	public override void GameLaunched()
	{
		Patches.Init(helper, api, monitor);
		api.AddItemVariantProducer(new VariantProvider(helper));
	}
}
