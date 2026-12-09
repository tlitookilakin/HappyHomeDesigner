using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Extensions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace HappyHomeDesigner.Framework;

internal class DynamicSprites
{
	private static RenderTarget2D? buffer = null;
	private static int lastTick = 0;
	private static SpriteBatch sb;
	private static Effect architectFX;
	private static Effect designerFX;
	private static Effect blueprintFX;

	private const string ARCHITECT_PATH = "assets/fx/architect.mgfx";
	private const string DESIGNER_PATH = "assets/fx/designer.mgfx";
	private const string BLUEPRINT_PATH = "assets/fx/blueprint.mgfx";

	public static void Initialize(IModHelper helper)
	{
		var cache = helper.Reflection.GetProperty<Dictionary<string, object>>(Game1.content, "LoadedAssets");
		buffer = new(Game1.graphics.GraphicsDevice, 64, 64);
		helper.Events.Display.Rendering += Render;
		helper.Events.Content.LocaleChanged += (s, e) => SetBuffer(cache);
		SetBuffer(cache);

		architectFX = AssetManager.LoadEffect(ARCHITECT_PATH);
		designerFX = AssetManager.LoadEffect(DESIGNER_PATH);
		blueprintFX = AssetManager.LoadEffect(BLUEPRINT_PATH);

		SetStaticUniforms();

		#if DEBUG
		HotReload.FileUpdated += ReloadShaders;
		HotReload.SourceFileChanged += CompileShaders;
		#endif
	}

	private static void SetStaticUniforms()
	{
		blueprintFX?.Parameters["ColorA"]?.SetValue(Color.RoyalBlue.ToVector4());
		blueprintFX?.Parameters["ColorB"]?.SetValue(Color.Turquoise.ToVector4());
	}

	private static void SetBuffer(IReflectedProperty<Dictionary<string, object>> field)
	{
		field.GetValue()[DYNAMIC_PATH] = buffer;
	}

	private static void Render(object sender, RenderingEventArgs e)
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
		blueprintFX?.Parameters["Time"]?.SetValue((float)Game1.ticks);

		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(0, 80, 16, 16), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, effect: blueprintFX);
		sb.Draw(AssetManager.ItemTexture, dest, new Rectangle(16, 80, 16, 16), Color.White);
		sb.End();
	}

	private static void DrawDesigners(Point position)
	{
		var dest = new Rectangle(position, new(32, 32));
		designerFX?.Parameters["Time"]?.SetValue((float)Game1.ticks);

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
		architectFX?.Parameters["Time"]?.SetValue((float)Game1.ticks);

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
		sb.Draw(AssetManager.ItemTexture, dest, new(16, 32, 16, 16), Color.White);
		sb.End();

		sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, effect: architectFX);
		sb.Draw(AssetManager.ItemTexture, dest, new(32, 32, 16, 16), Color.White);
		sb.End();
	}

	#if DEBUG
	private static void CompileShaders(string path)
	{
		if (!Path.GetExtension(path).EqualsIgnoreCase(".fx"))
			return;

		var full = Path.Join(HotReload.SourceFolder, path);
		Process.Start("mgfxc", $"{full} {Path.ChangeExtension(full, ".mgfx")} /Profile:OpenGL");
	}

	private static void ReloadShaders(string path)
	{
		if (!Path.GetExtension(path).EqualsIgnoreCase(".mgfx"))
			return;

		switch (path.Replace('\\', '/'))
		{
			case ARCHITECT_PATH:
				architectFX = AssetManager.LoadEffect(ARCHITECT_PATH);
				break;

			case DESIGNER_PATH:
				designerFX = AssetManager.LoadEffect(DESIGNER_PATH);
				break;

			case BLUEPRINT_PATH:
				blueprintFX = AssetManager.LoadEffect(BLUEPRINT_PATH);
				break;

			default: return;
		}

		SetStaticUniforms();
	}
	#endif
}
