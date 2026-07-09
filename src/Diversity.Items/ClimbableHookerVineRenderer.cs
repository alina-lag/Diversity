using BepInEx.Logging;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
	internal class ClimbableHookerVineRenderer : UpdatableAndDeletable, INotifyWhenRoomIsReady, IDrawable
	{
		private int totalSprites;
		public List<ClimbableHookerVine> climbVines;
		private bool spritesInitialized = false;
		private RoomCamera.SpriteLeaser currentLeaser;
		private RoomCamera currentCamera;

		public ClimbableHookerVineRenderer(Room room)
		{
			base.room = room;
			climbVines = new List<ClimbableHookerVine>();
		}

		public ClimbableHookerVineRenderer(Room room, BodyChunk SpawnA, BodyChunk SpawnB, float ropeLength)
		{
			base.room = room;
			climbVines = new List<ClimbableHookerVine>();
			MakeVines(SpawnA, SpawnB, ropeLength);
		}

		public void MakeVines(BodyChunk spawnA, BodyChunk spawnB, float ropeLength)
		{
			ClimbableHookerVine climbableVine = new ClimbableHookerVine(room, totalSprites, spawnA, spawnB, ropeLength);
			room.AddObject(climbableVine);
			climbVines.Add(climbableVine);
			RecalculateTotalSprites();
		}

		private void RecalculateTotalSprites()
		{
			totalSprites = 0;
			foreach (var vine in climbVines)
			{
				if (vine != null && vine.graphic != null)
				{
					totalSprites += vine.graphic.sprites;
				}
			}
		}

		public void AIMapReady()
		{
			totalSprites = 0;
			climbVines.Clear();

			for (int i = 0; i < room.roomSettings.placedObjects.Count; i++)
			{
				if (room.roomSettings.placedObjects[i].active && room.roomSettings.placedObjects[i].type == DiversityEnums.PlacedObjectType.HookerPlantVine)
				{
					ClimbableHookerVine climbableVine = new ClimbableHookerVine(room, totalSprites, room.roomSettings.placedObjects[i]);
					room.AddObject(climbableVine);
					climbVines.Add(climbableVine);

					if (climbableVine.graphic != null)
					{
						totalSprites += climbableVine.graphic.sprites;
					}
				}
			}
		}

		public void ShortcutsReady() { }

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			try
			{
				currentLeaser = sLeaser;
				currentCamera = rCam;

				if (sLeaser.sprites != null)
				{
					for (int i = 0; i < sLeaser.sprites.Length; i++)
					{
						if (sLeaser.sprites[i] != null)
						{
							sLeaser.sprites[i].RemoveFromContainer();
							sLeaser.sprites[i] = null;
						}
					}
				}

				RecalculateTotalSprites();
				sLeaser.sprites = new FSprite[totalSprites];

				int currentSpriteIndex = 0;
				for (int i = 0; i < climbVines.Count; i++)
				{
					if (climbVines[i] == null || climbVines[i].graphic == null) continue;

					try
					{
						climbVines[i].graphic.firstSprite = currentSpriteIndex;
						climbVines[i].graphic.InitiateSprites(sLeaser, rCam);
						currentSpriteIndex += climbVines[i].graphic.sprites;
					}
					catch (Exception ex)
					{
						Plugin.Logger?.Log(LogLevel.Error, $"Error initiating sprites for vine {i}: {ex.Message}");
					}
				}

				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					if (sLeaser.sprites[i] == null)
					{
						sLeaser.sprites[i] = new FSprite("pixel");
					}
				}

				AddToContainer(sLeaser, rCam, null);
				spritesInitialized = true;
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error in InitiateSprites: {ex.Message}");
				sLeaser.sprites = new FSprite[0];
			}
		}

		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (slatedForDeletetion || room == null || room != rCam.room || sLeaser.sprites == null || sLeaser.sprites.Length == 0)
			{
				if (sLeaser.sprites != null)
				{
					foreach (var sprite in sLeaser.sprites)
					{
						sprite.isVisible = false;
					}
				}
				return;
			}
			if (slatedForDeletetion || room == null) return;

			for (int i = climbVines.Count - 1; i >= 0; i--)
			{
				if (climbVines[i] == null || climbVines[i].slatedForDeletetion || climbVines[i].room != room)
				{
					climbVines.RemoveAt(i);
				}
			}

			if (climbVines.Count == 0)
			{
				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					sLeaser.sprites[i].isVisible = false;
				}
				return;
			}

			if (!spritesInitialized || sLeaser.sprites == null || sLeaser.sprites.Length == 0)
			{
				try
				{
					InitiateSprites(sLeaser, rCam);
				}
				catch (Exception ex)
				{
					Plugin.Logger?.Log(LogLevel.Error, $"Error re-initiating sprites: {ex.Message}");
					return;
				}

				if (sLeaser.sprites == null || sLeaser.sprites.Length == 0) return;
			}

			for (int i = 0; i < climbVines.Count; i++)
			{
				if (climbVines[i] == null || climbVines[i].graphic == null) continue;

				try
				{
					climbVines[i].graphic.DrawSprite(sLeaser, rCam, timeStacker, camPos);
				}
				catch (Exception ex)
				{
					Plugin.Logger?.Log(LogLevel.Warning, $"Error drawing vine {i}: {ex.Message}");
				}
			}

			for (int i = 0; i < sLeaser.sprites.Length; i++)
			{
				sLeaser.sprites[i].isVisible = false;
			}

			for (int i = 0; i < climbVines.Count; i++)
			{
				if (climbVines[i] == null || climbVines[i].graphic == null) continue;

				for (int j = 0; j < climbVines[i].graphic.sprites; j++)
				{
					int spriteIndex = climbVines[i].graphic.firstSprite + j;
					if (spriteIndex >= 0 && spriteIndex < sLeaser.sprites.Length)
					{
						sLeaser.sprites[spriteIndex].isVisible = true;
					}
				}
			}
		}

		public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			if (sLeaser.sprites == null || sLeaser.sprites.Length == 0) return;

			for (int i = 0; i < climbVines.Count; i++)
			{
				if (climbVines[i] != null && climbVines[i].graphic != null)
				{
					try
					{
						climbVines[i].graphic.ApplyPalette(sLeaser, rCam, palette);
					}
					catch (Exception ex)
					{
						Plugin.Logger?.Log(LogLevel.Error, $"Error applying palette to vine {i}: {ex.Message}");
					}
				}
			}
		}

		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			if (sLeaser?.sprites == null || slatedForDeletetion) return;

			try
			{
				FContainer targetContainer = newContatiner ?? rCam.ReturnFContainer("Midground");

				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					if (sLeaser.sprites[i] != null)
					{
						sLeaser.sprites[i].RemoveFromContainer();
						targetContainer.AddChild(sLeaser.sprites[i]);
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error in AddToContainer: {ex.Message}");
			}
		}

		public override void Destroy()
		{
			currentLeaser = null;
			currentCamera = null;
			spritesInitialized = false;

			base.Destroy();
		}
	}
}