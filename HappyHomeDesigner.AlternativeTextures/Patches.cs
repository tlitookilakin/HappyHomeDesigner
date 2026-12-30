using AlternativeTextures.Framework.Models;
using HappyHomeDesigner;
using HappyHomeDesigner.Patches;
using HappyHomeDesigner.StarModGen;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using System.Reflection;
using System.Reflection.Emit;
using SObject = StardewValley.Object;

namespace AlternativeTexturesPlugin;

internal static class Patches
{
	private static IModHelper helper = null!;
	private static IHomeDesignerAPI api = null!;
	private static Func<string, AlternativeTextureModel> GetModel = null!;
	private static Func<string, int, bool> IsVariationDisabled = null!;
	private static Func<AlternativeTextureModel, int, int, bool, bool> IsFrameValid = null!;

	internal static void Init(IModHelper Helper, IHomeDesignerAPI Api, IMonitor monitor)
	{
		const BindingFlags FLAGS = BindingFlags.NonPublic | BindingFlags.Public;

		helper = Helper;
		api = Api;
		var harmony = new HarmonyHelper(new(Constants.MOD_ID + ".AlternatativeTextures"), monitor);
		var manager = typeof(AlternativeTextures.AlternativeTextures).GetField("textureManager", BindingFlags.Static | FLAGS)!.GetValue(null)!;
		var config = typeof(AlternativeTextures.AlternativeTextures)!.GetField("modConfig", BindingFlags.Static | FLAGS)!.GetValue(null)!;

		GetModel = manager.GetType()
			.GetMethod("GetSpecificTextureModel", FLAGS | BindingFlags.Instance)
			!.CreateDelegate<Func<string, AlternativeTextureModel>>(manager);
		IsVariationDisabled = config.GetType()
			!.GetMethod("IsTextureVariationDisabled", FLAGS | BindingFlags.Instance)
			!.CreateDelegate<Func<string, int, bool>>(config);
		IsFrameValid = typeof(AlternativeTextureModel)
			.GetMethod("IsFrameValid", FLAGS | BindingFlags.Instance)
			!.CreateDelegate<Func<AlternativeTextureModel, int, int, bool, bool>>();

		var asm = typeof(AlternativeTextures.AlternativeTextures).Assembly;
		var furniturePatcher = asm.GetType("AlternativeTextures.Framework.Patches.StandardObjects.FurniturePatch");
		var objectPatcher = asm.GetType("AlternativeTextures.Framework.Patches.StandardObjects.ObjectPatch");
		var bedPatcher = asm.GetType("AlternativeTextures.Framework.Patches.StandardObjects.BedFurniturePatch");

		harmony
			.With(objectPatcher, "DrawPlacementBoundsPrefix").Prefix(SkipNameCaching)
			.With("PlacementActionPostfix").Prefix(PreventRandomVariant)
			.With(furniturePatcher, "DrawPrefix").Transpiler(FixFurniturePreview)
			.With("DrawInMenuPrefix").Transpiler(MenuDraw)
			.With(bedPatcher, "DrawPrefix").Transpiler(FixBedPreview)
			.With<SObject>(
				nameof(SObject.drawInMenu),
				[typeof(SpriteBatch), typeof(Vector2), typeof(float), typeof(float),
					typeof(float), typeof(StackDrawType), typeof(Color), typeof(bool)]
			).Prefix(ObjectMenuPrefix);
	}

	private static bool ObjectMenuPrefix(SObject __instance, SpriteBatch spriteBatch, Vector2 location, float scaleSize,
		float transparency, float layerDepth, StackDrawType drawStackNumber, Color color)
	{
		if (!api.IsCatalogOpen)
			return true;

		__instance.AdjustMenuDrawForRecipes(ref transparency, ref scaleSize);

		if (__instance.bigCraftable.Value && scaleSize > .2f)
			scaleSize /= 2f;

		if (!TryDrawWithTexture(__instance, spriteBatch, (int)location.X, (int)location.Y, transparency, layerDepth, scaleSize, color))
			return true;

		__instance.DrawMenuIcons(spriteBatch, location, scaleSize, transparency, layerDepth, drawStackNumber, color);
		return false;
	}

	private static bool TryDrawWithTexture(SObject item, SpriteBatch batch, int x, int y, float alpha, float depth, float scale, Color tint)
	{
		if (!item.modData.ContainsKey(KEY_NAME))
			return false;

		var textureModel = GetModel(item.modData[KEY_NAME]);
		if (textureModel is null)
			return false;

		var textureVariation = int.Parse(item.modData[KEY_VARIATION]);
		if (textureVariation == -1 || IsVariationDisabled(textureModel.GetId(), textureVariation))
			return true;

		var textureOffset = textureModel.GetTextureOffset(textureVariation);

		// Get the current X index for the source tile
		var xTileOffset = item.modData.TryGetValue(KEY_SHEET_ID, out var s) ? item.ParentSheetIndex - int.Parse(s) : 0;
		if (item.showNextIndex.Value)
			xTileOffset += 1;

		// Override xTileOffset if AlternativeTextureModel has an animation
		if (textureModel.HasAnimation(textureVariation))
		{
			if (
				!item.modData.ContainsKey("AlternativeTextureCurrentFrame") || 
				!item.modData.ContainsKey("AlternativeTextureFrameIndex") || 
				!item.modData.ContainsKey("AlternativeTextureFrameDuration") || 
				!item.modData.ContainsKey("AlternativeTextureElapsedDuration")
			)
			{
				item.modData["AlternativeTextureCurrentFrame"] = "0";
				item.modData["AlternativeTextureFrameIndex"] = "0";
				item.modData["AlternativeTextureFrameDuration"] = textureModel.GetAnimationDataAtIndex(textureVariation, 0).Duration.ToString();
				item.modData["AlternativeTextureElapsedDuration"] = "0";
			}

			var currentFrame = int.Parse(item.modData["AlternativeTextureCurrentFrame"]);
			var frameIndex = int.Parse(item.modData["AlternativeTextureFrameIndex"]);
			var frameDuration = int.Parse(item.modData["AlternativeTextureFrameDuration"]);
			var elapsedDuration = int.Parse(item.modData["AlternativeTextureElapsedDuration"]);

			if (elapsedDuration >= frameDuration || !IsFrameValid(textureModel, textureVariation, currentFrame, false))
			{
				frameIndex = textureModel.GetNextValidFrameFromIndex(textureVariation, frameIndex, false);

				var animationData = textureModel.GetAnimationDataAtIndex(textureVariation, frameIndex);
				currentFrame = animationData.Frame;

				item.modData["AlternativeTextureCurrentFrame"] = currentFrame.ToString();
				item.modData["AlternativeTextureFrameIndex"] = frameIndex.ToString();
				item.modData["AlternativeTextureFrameDuration"] = animationData.Duration.ToString();
				item.modData["AlternativeTextureElapsedDuration"] = "0";
			}
			else
			{
				item.modData["AlternativeTextureElapsedDuration"] = (elapsedDuration + Game1.currentGameTime.ElapsedGameTime.Milliseconds).ToString();
			}

			xTileOffset = currentFrame;
		}

		xTileOffset *= textureModel.TextureWidth;
		var source = new Rectangle(xTileOffset, textureOffset, textureModel.TextureWidth, textureModel.TextureHeight);

		batch.Draw(
			textureModel.GetTexture(textureVariation), 
			new Vector2(x + 32f, y + 32f), 
			source, tint * alpha, 0f,
			new Vector2(source.Width / 2, source.Height / 2), 
			scale * 4f, SpriteEffects.None, depth
		);

		return true;
	}

	private static IEnumerable<CodeInstruction> MenuDraw(IEnumerable<CodeInstruction> source, ILGenerator gen)
	{
		var skipRotation = gen.DefineLabel();
		var skipOffset = gen.DefineLabel();
		var skipCheck = gen.DefineLabel();

		var batchdraw = typeof(SpriteBatch).GetMethod(nameof(SpriteBatch.Draw), [
			typeof(Texture2D), typeof(Vector2), typeof(Rectangle?), typeof(Color),
				typeof(float), typeof(Vector2), typeof(float), typeof(SpriteEffects), typeof(float)
		]);

		var il = new CodeMatcher(source)
			.MatchStartForward(
				new(OpCodes.Isinst),
				new(OpCodes.Brtrue_S)
			)
			.Advance(-1)
			.InsertAndAdvance(
				new(OpCodes.Ldarg_0),
				Call(ShouldForceDrawObject),
				new(OpCodes.Brtrue, skipCheck)
			)
			.MatchEndForward(
				new(OpCodes.Ldc_I4_0),
				new(OpCodes.Ceq),
				new(OpCodes.Br_S)
			)
			.MatchEndForward(
				new(OpCodes.Brfalse),
				new(OpCodes.Nop)
			)
			.AddLabels([skipCheck])
			.MatchStartForward(
				new(OpCodes.Ldarg_0),
				new(OpCodes.Ldfld, typeof(Furniture).GetField(nameof(Furniture.rotations)))
			)
			.InsertAndAdvance(
				Call(IsMenuOpen),
				new(OpCodes.Brtrue, skipRotation)
			)
			.MatchStartForward(
				new(OpCodes.Ldarg_0),
				new(OpCodes.Ldfld, typeof(Furniture).GetField(nameof(Furniture.defaultSourceRect)))
			)
			.AddLabels([skipRotation])
			.MatchStartForward(
				new(OpCodes.Ldc_I4_0),
				new(OpCodes.Ldarg_0),
				new(OpCodes.Ldfld, typeof(Furniture).GetField(nameof(Furniture.sourceRect)))
			)
			.InsertAndAdvance(
				new(OpCodes.Ldc_I4_0),
				Call(IsMenuOpen),
				new(OpCodes.Brtrue, skipOffset),
				new(OpCodes.Pop)
			)
			.MatchStartForward(
				new CodeMatch(OpCodes.Stfld, typeof(Rectangle).GetField(nameof(Rectangle.X)))
			)
			.AddLabels([skipOffset])
			.MatchEndForward(
				new CodeMatch(OpCodes.Callvirt, batchdraw)
			)
			.RemoveInstruction()
			.InsertAndAdvance(
				new(OpCodes.Ldarg_0),
				Call(DrawReplace)
			);

		return il.InstructionEnumeration();
	}

	private static bool IsMenuOpen()
		=> api.IsCatalogOpen;

	private static bool ShouldForceDrawObject(Furniture f)
		=> api.IsCatalogOpen &&
		f.modData.ContainsKey("AlternativeTextureName") &&
		f.modData.TryGetValue("AlternativeTextureOwner", out var owner) &&
		owner is not "Stardew.Default";

	private static void DrawReplace(SpriteBatch b, Texture2D tex, Vector2 pos, Rectangle? src, Color tint,
		float ang, Vector2 origin, float scale, SpriteEffects fx, float depth, Furniture f)
	{
		// fixes shrunken AT objects
		// why are they shrunken? who knows.
		// if AT items start looking too large in menus, try tweaking/removing this
		scale *= 1.3f;

		b.Draw(tex, pos, src, tint, ang, origin, scale, fx, depth);

		if (f is not BedFurniture || !src.HasValue)
			return;

		var source = src.Value;
		source.X += source.Width;

		b.Draw(tex, pos, source, tint, ang, origin, scale, fx, depth);
	}

	private static bool SkipNameCaching(ref bool __result, SObject __0)
	{
		if (!api.IsCatalogOpen)
			return true;

		// don't ditch at name, so we can see it in previews
		__result = true;
		if (__0.modData.TryGetValue("AlternativeTextureName", out var name))
			__0.modData["AlternativeTextureNameCached"] = name;
		return false;
	}

	private static IEnumerable<CodeInstruction> FixFurniturePreview(IEnumerable<CodeInstruction> source)
	{
		// when not drawing in-world, still use AT sourcerect instead of default sourcerect
		var il = new CodeMatcher(source)
			.MatchStartForward(
				new CodeMatch(OpCodes.Ldsfld, typeof(Furniture).GetField(nameof(Furniture.isDrawingLocationFurniture)))
			).MatchStartBackwards(
				new CodeMatch(OpCodes.Ldloca_S)
			);
		var sourceRect = il.Instruction.operand;
		il.MatchStartForward(
				new(OpCodes.Ldarg_0),
				new(OpCodes.Ldfld, typeof(Furniture).GetField(nameof(Furniture.sourceRect))),
				new(OpCodes.Callvirt, typeof(NetFieldBase<Rectangle, NetRectangle>)!.GetProperty(nameof(NetRectangle.Value))!.GetMethod)
			)
			.RemoveInstructions(3)
			.InsertAndAdvance(
				new CodeInstruction(OpCodes.Ldloc_S, sourceRect)
			);

		il.Start();
		Freeplace.ApplyDepthInjection(il);

		return il.InstructionEnumeration();
	}
	private static IEnumerable<CodeInstruction> FixBedPreview(IEnumerable<CodeInstruction> source, ILGenerator gen)
	{
		LocalBuilder bounds = gen.DeclareLocal(typeof(Vector2));
		// just remove location furniture check completely and fix the offset
		var il = new CodeMatcher(source)
			.MatchStartForward(
				new CodeMatch(OpCodes.Ldsfld, typeof(Furniture).GetField(nameof(Furniture.isDrawingLocationFurniture)))
			).MatchStartForward(
				new CodeMatch(OpCodes.Brfalse)
			)
			.RemoveInstruction()
			.InsertAndAdvance(
				new(OpCodes.Ldarg_1),
				new(OpCodes.Call, typeof(NetFieldBase<Vector2, NetVector2>)!.GetProperty(nameof(NetVector2.Value))!.GetMethod),
				new(OpCodes.Ldarg_3),
				new(OpCodes.Ldarg_S, 4),
				new(OpCodes.Ldarg_0),
				Call(AdjustBedPosition),
				new(OpCodes.Stloc, bounds)
			);

		while (true)
		{
			il.MatchStartForward(
				new(OpCodes.Ldarg_1),
				new(OpCodes.Call, typeof(NetFieldBase<Vector2, NetVector2>).GetMethod("op_Implicit"))
			);
			if (il.IsInvalid)
				break;
			il.RemoveInstructions(2)
				.InsertAndAdvance(
					new CodeInstruction(OpCodes.Ldloc, bounds)
				);
		}

		return il.InstructionEnumeration();
	}

	private static Vector2 AdjustBedPosition(bool placed, Vector2 DrawPosition, int x, int y, BedFurniture __instance)
	{
		if (placed)
			return DrawPosition;
		return new(x * 64, y * 64 - (__instance.sourceRect.Height * 4 - __instance.boundingBox.Height));
	}

	private static bool PreventRandomVariant()
	{
		return !api.IsCatalogOpen;
	}

	private static CodeMatch Call(Delegate d)
	{
		return new(OpCodes.Call, d.Method);
	}
}
