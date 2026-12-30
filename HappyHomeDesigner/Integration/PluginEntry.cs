using StardewModdingAPI;

namespace HappyHomeDesigner.Integration
{
	public abstract class PluginEntry
	{
		public abstract void Init(IModHelper helper, IHomeDesignerAPI api, IMonitor monitor);

		public abstract void GameLaunched();
	}
}
