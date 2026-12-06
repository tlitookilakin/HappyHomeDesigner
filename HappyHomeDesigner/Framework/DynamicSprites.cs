using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using System;

namespace HappyHomeDesigner.Framework;

internal class DynamicSprites
{
	private static RenderTarget2D? buffer = null;
	private static int lastTick = 0;
	private static SpriteBatch sb;
	private static Effect architectFX;
	private static Effect designerFX;
	private static bool isLoaded = false;

	public static void Initialize(IModHelper helper)
	{
		helper.Events.Display.Rendering += Render;
		Game1.graphics.DeviceDisposing += DestroyDevice;
	}

	private static void DestroyDevice(object sender, System.EventArgs e)
	{
		isLoaded = false;
		sb = null;
		buffer = null;
	}

	private static void Render(object sender, RenderingEventArgs e)
	{
		if (buffer == null || !Context.IsWorldReady || Game1.ticks == lastTick)
			return;

		sb ??= new(Game1.graphics.GraphicsDevice);
		lastTick = Game1.ticks;

		RenderTarget2D oldtarg = null;
		if (Game1.graphics.GraphicsDevice.GetRenderTargets() is [var oldbind, ..])
			oldtarg = (RenderTarget2D)oldbind.RenderTarget;

		Game1.SetRenderTarget(buffer);

		Game1.graphics.GraphicsDevice.Clear(Color.Transparent);
		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

		DrawCollectors(new(0, 0));
		DrawBlueprint(new(48, 16));

		sb.End();

		DrawDesigners(new(16, 0));
		DrawArchitects(new(48, 0));

		Game1.SetRenderTarget(oldtarg);
	}

	public static Texture2D LoadBuffer()
	{
		if (!isLoaded)
			Load();

		return buffer;
	}

	private static void Load()
	{
		buffer = new(Game1.graphics.GraphicsDevice, 64, 64);

		isLoaded = true;
	}

	private static void DrawCollectors(Point position)
	{
		float offset = (float)Math.Sin(Game1.ticks * (Math.Tau / 100.0)) * 2f;
		sb.Draw(AssetManager.ItemTexture, new Rectangle(position.X, position.Y + 16, 16, 32), new(32, 0, 16, 32), Color.White);
		sb.Draw(AssetManager.ItemTexture, new Rectangle(position.X, position.Y + (int)offset + 16, 16, 16), new(48, 0, 16, 16), Color.White);
	}

	private static void DrawBlueprint(Point position)
	{
		var c = Utility.Get2PhaseColor(Color.Turquoise, Color.RoyalBlue);
		var dest = new Rectangle(position, new(16, 16));

		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(0, 112, 16, 16), Color.White);
		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(16, 112, 16, 16), c);
	}

	private static void DrawDesigners(Point position)
	{
		var dest = new Rectangle(position, new(32, 32));
		designerFX.Parameters["time"]?.SetValue(Game1.ticks);

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new(0, 48, 32, 32), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, effect: designerFX);
		sb.Draw(AssetManager.ItemTexture, dest, new(32, 48, 32, 32), Color.White);
		sb.End();
	}

	private static void DrawArchitects(Point position)
	{
		var dest = new Rectangle(position, new(16, 16));
		architectFX.Parameters["time"]?.SetValue(Game1.ticks);

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new(0, 48, 16, 16), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, effect: architectFX);
		sb.Draw(AssetManager.ItemTexture, dest, new(32, 48, 16, 16), Color.White);
		sb.End();

	}
}
