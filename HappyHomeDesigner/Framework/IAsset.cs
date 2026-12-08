using StardewModdingAPI;
using StardewModdingAPI.Events;
using System;
using System.Collections.Generic;

namespace HappyHomeDesigner.Framework;

public interface IAsset
{
	public string Source { get; }
	public string Id { get; }
	public IAssetName Name { get; }
	public bool IsServer { get; }
	public void HandleRequest(AssetRequestedEventArgs ev);
	public void Initialize(IModHelper helper, IDictionary<IAssetName, IAsset> storage, IDictionary<string, IAsset> cache);
	public void Invalidate(bool propogate = false);
}

internal sealed class Asset<T>(
		string id, string path, bool serverOnly, string? sourceFile = null, 
		Action<IAssetData>? edit = null, Func<object>? load = null, AssetLoadPriority priority = AssetLoadPriority.Medium
	) : IAsset where T : class
{
	public string Source => sourceFile;

	public string Id => id;

	public IAssetName Name { get; private set; }

	public bool IsServer => serverOnly;

	public T Value
		=> value ??= Load();
	private T? value = null;

	private IModHelper helper;

	public void HandleRequest(AssetRequestedEventArgs ev)
	{
		if (serverOnly && AssetManager.ClientMode)
			return;

		if (sourceFile != null)
			ev.LoadFromModFile<T>(sourceFile, priority);

		else if (load != null)
			ev.LoadFrom(load, priority);

		if (edit != null)
			ev.Edit(edit);
	}

	public void Initialize(IModHelper helper, IDictionary<IAssetName, IAsset> storage, IDictionary<string, IAsset> cache)
	{
		this.helper = helper;
		Name = helper.GameContent.ParseAssetName(path);
		storage[Name] = this;
		cache[id] = this;
	}

	public T Load()
	{
		return helper.GameContent.Load<T>(Name);
	}

	public void Invalidate(bool propogate = false)
	{
		if (propogate)
			helper.GameContent.InvalidateCache(Name);
		else
			value = null;
	}
}
