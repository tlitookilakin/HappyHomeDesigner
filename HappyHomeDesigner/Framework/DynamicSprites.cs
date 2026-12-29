using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StarModGen.Lib;
using System;
using System.Collections.Generic;

namespace HappyHomeDesigner.Framework;

internal partial class DynamicSprites
{
	private static RenderTarget2D? buffer = null;
	private static int lastTick = 0;
	private static SpriteBatch sb;

	[Asset("/FX/Architect", "assets/fx/architect.mgfx")]
	private static partial Effect ArchitectFX { get; }

	[Asset("/FX/Designer", "assets/fx/designer.mgfx")]
	private static partial Effect DesignerFX { get; }

	[Asset("/FX/Blueprint", "assets/fx/blueprint.mgfx")]
	private static partial Effect BlueprintFX { get; }

	[ModEvent]
	public static void Initialize(object _, ModInitEventArgs e)
	{
		var cache = e.Helper.Reflection.GetProperty<Dictionary<string, object>>(Game1.content, "LoadedAssets");
		buffer = new(Game1.graphics.GraphicsDevice, 64, 64);
		e.Helper.Events.Content.LocaleChanged += (s, e) => SetBuffer(cache);
		SetBuffer(cache);
	}

	private static void SetBuffer(IReflectedProperty<Dictionary<string, object>> field)
	{
		field.GetValue()[DYNAMIC_PATH] = buffer;
	}

	[ModEvent]
	internal static void Render(object sender, RenderingEventArgs e)
	{
		if (buffer == null || !Context.IsWorldReady || Game1.ticks == lastTick || Game1.game1.takingMapScreenshot)
			return;

		sb ??= new(Game1.graphics.GraphicsDevice);
		lastTick = Game1.ticks;

		RenderTarget2D oldtarg = null;
		if (Game1.graphics.GraphicsDevice.GetRenderTargets() is [var oldbind, ..])
			oldtarg = (RenderTarget2D)oldbind.RenderTarget;

		Game1.SetRenderTarget(buffer);

		Game1.graphics.GraphicsDevice.Clear(Color.Transparent);

		DrawCollectors(new(0, 0));
		DrawBlueprint(new(48, 16));
		DrawDesigners(new(16, 0));
		DrawArchitects(new(48, 0));

		Game1.SetRenderTarget(oldtarg);
	}

	private static void DrawCollectors(Point position)
	{
		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
		float offset = (float)Math.Sin(Game1.ticks * .05f);
		offset *= 6f;
		sb.Draw(AssetManager.ItemTexture, new Rectangle(position.X, position.Y + 16, 16, 32), new(32, 0, 16, 32), Color.White);
		sb.Draw(AssetManager.ItemTexture, new Vector2(position.X, position.Y + offset + 12), new(48, 0, 16, 16), Color.White);
		sb.End();
	}

	private static void DrawBlueprint(Point position)
	{
		var dest = new Rectangle(position, new(16, 16));

		BlueprintFX.Parameters["ColorA"]?.SetValue(Color.RoyalBlue.ToVector4());
		BlueprintFX.Parameters["ColorB"]?.SetValue(Color.Turquoise.ToVector4());
		BlueprintFX.Parameters["Time"]?.SetValue((float)Game1.ticks);

		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(0, 80, 16, 16), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, effect: BlueprintFX);
		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(16, 80, 16, 16), Color.White);
		sb.End();
	}

	private static void DrawDesigners(Point position)
	{
		var dest = new Rectangle(position, new(32, 32));
		DesignerFX.Parameters["Time"]?.SetValue((float)Game1.ticks);

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new(0, 48, 32, 32), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, effect: DesignerFX);
		sb.Draw(AssetManager.ItemTexture, dest, new(32, 48, 32, 32), Color.White);
		sb.End();
	}

	private static void DrawArchitects(Point position)
	{
		var dest = new Rectangle(position, new(16, 16));
		ArchitectFX.Parameters["Time"]?.SetValue((float)Game1.ticks);

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new(16, 32, 16, 16), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, effect: ArchitectFX);
		sb.Draw(AssetManager.ItemTexture, dest, new(32, 32, 16, 16), Color.White);
		sb.End();
	}
}
