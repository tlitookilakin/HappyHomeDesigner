using HappyHomeDesigner.Integration;
using StardewModdingAPI;

namespace HappyHomeDesigner.AlternativeTextures;

public class Entry : PluginEntry
{
	internal IHomeDesignerAPI api = null!;

	public override void Init(IModHelper helper, IHomeDesignerAPI api)
	{
		this.api = api;
	}

	public override void GameLaunched()
	{
	}
}
