using HappyHomeDesigner.Framework;
using HappyHomeDesigner.Menus;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;
using System;
using System.Runtime.CompilerServices;
using StarModGen.Lib;

namespace HappyHomeDesigner.Patches
{
	internal class HandCatalogue
	{
		private static readonly Vector2 menuOffset = new(32f, 32f);
		private static readonly Vector2 menuOrigin = new(8f, 8f);
		private const float PIXEL_DEPTH = 1f / 10_000f;
		private const float DISCRIMINATOR = PIXEL_DEPTH / 10f;
		private static readonly ConditionalWeakTable<Item, FrameData> frameData = new();
		private static API api;

		[ModEvent]
		public static void Apply(object _, ModInitEventArgs e)
		{
			api = e.Api;
			e.Harmony
				.With<Tool>(nameof(Tool.DoFunction)).Postfix(OpenIfCatalogue)
				.With<Furniture>(nameof(Furniture.draw)).Postfix(DrawPatch);
		}

		private static void DrawPatch(Furniture __instance, SpriteBatch spriteBatch, int x, int y, float alpha)
		{
			if (__instance.heldObject.Value is Item item && item.QualifiedItemId is "(O)" + PORTABLE_ID)
			{
				DrawInWorld(
					item, spriteBatch,
					new(__instance.boundingBox.Center.X - 32, __instance.boundingBox.Center.Y - (__instance.drawHeldObjectLow.Value ? 32 : 85)),
					(__instance.boundingBox.Bottom + 1) * PIXEL_DEPTH
				);
			}
		}

		private static void OpenIfCatalogue(Tool __instance, Farmer who)
		{
			if (!who.IsLocalPlayer)
				return;

			if (__instance.QualifiedItemId == "(T)" + PORTABLE_ID)
			{
				var combined = ModUtilities.GetCollectorShops("Furniture Catalogue", "Catalogue");

				Catalog.ShowCatalog(combined);
				return;
			}

			if (__instance.QualifiedItemId == "(T)" + BLUEPRINT_ID)
			{
				Game1.activeClickableMenu = new BlueprintMenu(Game1.currentLocation, api);
				return;
			}
		}

		internal static void DrawInWorld(Item held, SpriteBatch batch, Vector2 position, float depth)
		{

			var localPos = Game1.GlobalToLocal(Game1.viewport, position);
			var texture = AssetManager.BookSpriteSheet;

			if (!frameData.TryGetValue(held, out var fdata))
				frameData.Add(held, fdata = new(-1));

			localPos += GetAnimationFrameAndOffset(
				ref fdata.Frame, 
				DistanceToNearestPlayer(position) < 200f, 
				fdata.LastTickedAt == Game1.ticks
			);
			fdata.LastTickedAt = Game1.ticks;

			if (fdata.Frame is 0)
			{
				var data = ItemRegistry.GetDataOrErrorItem("(T)" + PORTABLE_ID);
				batch.Draw(data.GetTexture(), localPos + new Vector2(20f, 9f), data.GetSourceRect(), Color.White,
					0f, Vector2.Zero, 4f, SpriteEffects.None, depth + DISCRIMINATOR);
			}
			else
			{
				batch.Draw(texture, localPos, new Rectangle(fdata.Frame * 20, 0, 20, 20), Color.White,
					0f, Vector2.Zero, 4f, SpriteEffects.None, depth + DISCRIMINATOR);

				batch.Draw(texture, localPos, new Rectangle(fdata.Frame * 20, 20, 20, 20), Utility.GetPrismaticColor(5, 2f),
					0f, Vector2.Zero, 4f, SpriteEffects.None, depth + DISCRIMINATOR * 2f);
			}
		}

		private static Vector2 GetAnimationFrameAndOffset(ref int frame, bool on, bool offsetOnly)
		{
			const int startLoop = 8;
			const int endLoop = 37;
			const int pause = 20;
			const float closeOffset = -5.5f * 4f;
			const float offset = -2.5f * 4f;

			if (!offsetOnly)
			{
				if (on)
					frame++;
				else
					frame--;

				if (frame < 0)
					frame = 0;

				else if (Config.ReduceMotion && frame > pause)
					frame = pause;

				else if (frame > endLoop)
					frame = ((frame - startLoop) % (endLoop - startLoop)) + startLoop;
			}

			Vector2 ret = new(offset);

			if (frame < startLoop)
				ret.X = closeOffset * (startLoop - frame) / startLoop;

			return ret;
		}

		private static float DistanceToNearestPlayer(Vector2 where)
		{
			var loc = Game1.currentLocation;
			float minDist = float.PositiveInfinity;
			foreach (var player in Game1.getOnlineFarmers())
			{
				if (player.currentLocation == loc)
					minDist = MathF.Min((player.Position - where).Length(), minDist);
			}
			return minDist;
		}

		private class FrameData(int frame)
		{
			public int Frame = frame;
			public int LastTickedAt = Game1.ticks;
		}
	}
}
