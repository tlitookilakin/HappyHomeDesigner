using HappyHomeDesigner;
using HappyHomeDesigner.Integration;
using StardewModdingAPI;

namespace AlternativeTexturesPlugin;

public class Entry : PluginEntry
{
	internal IHomeDesignerAPI api = null!;
	internal IModHelper helper = null!;

	public override void Init(IModHelper helper, IHomeDesignerAPI api)
	{
		this.api = api;
		this.helper = helper;
		Patches.Init(helper, api);
	}

	public override void GameLaunched()
	{
		api.AddItemVariantProducer(new VariantProvider(helper));
	}
}
