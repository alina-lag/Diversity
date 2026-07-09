using BepInEx.Logging;
using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class ClimbableHookerVine : HookerPlantVine, IClimbableVine
	{
		public class ClimbableHookerVineGraphic : HookerPlantVineGraphic
		{
			public ClimbableHookerVineGraphic(HookerPlantVine owner, int parts, int firstSprite) : base(owner, parts, firstSprite) { }
			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam) => base.InitiateSprites(sLeaser, rCam);
			public override void DrawSprite(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos) => base.DrawSprite(sLeaser, rCam, timeStacker, camPos);
			public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) => base.ApplyPalette(sLeaser, rCam, palette);
		}

		private bool initialized = false;
		public Rope[] ropes;
		public List<Vector2> possList;

		public ClimbableHookerVine(Room room, int firstSprite, PlacedObject placedObject, int fruitCount = 3)
		: base(room, (placedObject.data is PlacedObject.ResizableObjectData resizeData ? Mathf.Max(10f, (resizeData.handlePos.magnitude * 1.1f + 50f) / 3f) : 50f), placedObject.pos,
		placedObject.pos + (placedObject.data is PlacedObject.ResizableObjectData resizeData2 ? resizeData2.handlePos : new Vector2(0f, -100f)), true, true, fruitCount)
		{
			base.room = room;
			this.fruitCount = CalculateFruitCount(base.vineLength);
			graphic = new ClimbableHookerVineGraphic(this,
				Custom.IntClamp((int)(((placedObject.data as PlacedObject.ResizableObjectData).handlePos.magnitude * 1.1f + 50f) / 10f), 1, 200), firstSprite);
			if (stuckPosA.HasValue && stuckPosA.Value == Vector2.zero) Plugin.Logger?.LogError("stuckPosA is at zero!");
			if (stuckPosB.HasValue && stuckPosB.Value == Vector2.zero) Plugin.Logger?.LogError("stuckPosB is at zero!");

			InitializeRopes();
			RegisterWithClimbableVineSystem();
		}
		public ClimbableHookerVine(Room room, int firstSprite, BodyChunk spawnA, BodyChunk spawnB, float ropeLength)
			: base(room, (ropeLength * 1.1f + 50f) / 3f, (spawnA != null) ? spawnA.pos : Vector2.zero, (spawnB != null) ? spawnB.pos : Vector2.zero, spawnA != null, spawnB != null, 0)
		{
			base.room = room;
			stuckChunkA = spawnA;
			stuckChunkB = spawnB;
			graphic = new ClimbableHookerVineGraphic(this, Custom.IntClamp((int)((ropeLength * 1.1f + 50f) / 10f), 1, 200), firstSprite);

			InitializeRopes();
			RegisterWithClimbableVineSystem();
		}

		private void InitializeRopes()
		{
			if (segments == null || segments.GetLength(0) <= 1)
			{
				Plugin.Logger?.Log(LogLevel.Error, "Segments not initialized properly in ClimbableHookerVine");
				return;
			}

			ropes = new Rope[segments.GetLength(0) - 1];
			for (int i = 0; i < ropes.Length; i++)
			{
				ropes[i] = new Rope(room, segments[i, 0], segments[i + 1, 0], 2f);
			}

			conRad *= 3f;
			pushApart /= 3f;

			possList = new List<Vector2>();
			for (int j = 0; j < segments.GetLength(0); j++)
			{
				possList.Add(segments[j, 0]);
			}
		}

		private int CalculateFruitCount(float vineLength)
		{
			int seed = room.abstractRoom.index * 7919;
			Random.State old = Random.state;
			Random.InitState(seed);

			float density = Random.Range(40f, 100f);
			int count = Mathf.FloorToInt(vineLength / density);

			Random.state = old;
			return Mathf.Clamp(count, 1, 6);
		}

		private void RegisterWithClimbableVineSystem()
		{
			if (room.climbableVines == null)
			{
				room.climbableVines = new ClimbableVinesSystem();
				room.AddObject(room.climbableVines);
			}

			if (room.climbableVines is ClimbableVinesSystem climbSystem) climbSystem.vines.Add(this);
		}

		public override void Update(bool eu)
		{
			if (!initialized)
			{
				base.Update(eu);
				initialized = true;
			}

			if (segments == null)
			{
				Plugin.Logger?.Log(LogLevel.Error, "Segments is null in ClimbableHookerVine.Update");
				return;
			}

			base.Update(eu);

			if (stuckChunkA != null && stuckChunkA.owner != null && !stuckChunkA.owner.slatedForDeletetion)
			{
				segments[0, 0] = stuckChunkA.pos;
				segments[0, 1] = stuckChunkA.pos;
				segments[0, 2] *= 0f;
			}
			else if (stuckPosA.HasValue)
			{
				segments[0, 0] = stuckPosA.Value;
				segments[0, 1] = stuckPosA.Value;
				segments[0, 2] *= 0f;
			}
			if (stuckChunkB != null && stuckChunkB.owner != null && !stuckChunkB.owner.slatedForDeletetion)
			{
				int lastIndex = segments.GetLength(0) - 1;
				segments[lastIndex, 0] = stuckChunkB.pos;
				segments[lastIndex, 1] = stuckChunkB.pos;
				segments[lastIndex, 2] *= 0f;
			}
			else if (stuckPosB.HasValue)
			{
				int lastIndex = segments.GetLength(0) - 1;
				segments[lastIndex, 0] = stuckPosB.Value;
				segments[lastIndex, 1] = stuckPosB.Value;
				segments[lastIndex, 2] *= 0f;
			}

			if ((stuckChunkA == null && !stuckPosA.HasValue) || (stuckChunkB == null && !stuckPosB.HasValue)) Plugin.Logger?.LogWarning("ClimbableHookerVine has no anchor points!");

			for (int i = 0; i < segments.GetLength(0); i++)
			{
				if (i < possList.Count) possList[i] = segments[i, 0];
				else possList.Add(segments[i, 0]);

				segments[i, 2] += Custom.RNV() * 0.15f * UnityEngine.Random.value * Mathf.Sin((float)i / (float)(segments.GetLength(0) - 1) * (float)Math.PI) * (1f - room.gravity);
			}

			if (ropes != null)
			{
				for (int j = 0; j < ropes.Length; j++)
				{
					if (ropes[j] == null) continue;

					if (stuckChunkA != null) ropes[j].Reset();
					if (ropes[j].bends.Count > 3) ropes[j].Reset();
					ropes[j].Update(segments[j, 0], segments[j + 1, 0]);

					if (ropes[j].totalLength > conRad)
					{
						Vector2 vector = Custom.DirVec(segments[j, 0], ropes[j].AConnect);
						segments[j, 0] += vector * (ropes[j].totalLength - conRad) * 0.5f;
						segments[j, 2] += vector * (ropes[j].totalLength - conRad) * 0.5f;

						vector = Custom.DirVec(segments[j + 1, 0], ropes[j].BConnect);
						segments[j + 1, 0] += vector * (ropes[j].totalLength - conRad) * 0.5f;
						segments[j + 1, 2] += vector * (ropes[j].totalLength - conRad) * 0.5f;
					}
				}
			}
			if (graphic != null) graphic.Update();
		}

		public override float GravityAffected(int seg) =>
			Mathf.Min(Mathf.InverseLerp(2f, 5f, seg), Mathf.InverseLerp(segments.GetLength(0) - 3, segments.GetLength(0) - 6, seg));

		public Vector2 OnVinePos(float ps)
		{
			if (segments == null || segments.GetLength(0) == 0) return Vector2.zero;

			int num = Custom.IntClamp(Mathf.FloorToInt(ps * (float)(segments.GetLength(0) - 1)), 0, segments.GetLength(0) - 1);
			int num2 = Custom.IntClamp(num + 1, 0, segments.GetLength(0) - 1);
			float f = Mathf.InverseLerp(num, num2, ps * (float)(segments.GetLength(0) - 1));

			Vector2 cA = segments[num, 0] - (segments[Custom.IntClamp(num - 1, 0, segments.GetLength(0) - 1), 0] - segments[num, 0]).normalized * Vector2.Distance(segments[num, 0], segments[num2, 0]) * 0.25f;
			Vector2 cB = segments[num2, 0] - (segments[Custom.IntClamp(num2 + 1, 0, segments.GetLength(0) - 1), 0] - segments[num2, 0]).normalized * Vector2.Distance(segments[num, 0], segments[num2, 0]) * 0.25f;

			return Custom.Bezier(segments[num, 0], cA, segments[num2, 0], cB, f);
		}

		public Vector2 Pos(int index)
		{
			if (segments == null || index < 0 || index >= segments.GetLength(0)) return Vector2.zero;
			return segments[index, 0];
		}
		public int TotalPositions() => segments?.GetLength(0) ?? 0;
		public float Rad(int index)
		{
			if (index < 0 || index >= (segments?.GetLength(0) ?? 0)) return 2f;
			return 2f;
		}
		public float Mass(int index)
		{
			if (index < 0 || index >= (segments?.GetLength(0) ?? 0)) return 0.25f;
			return 0.25f;
		}
		public void Push(int index, Vector2 movement)
		{
			if (segments == null || index < 0 || index >= segments.GetLength(0)) return;
			segments[index, 0] += movement;
			segments[index, 2] += movement;
		}
		public void BeingClimbedOn(Creature crit)
		{
			if (this == null) return;
			if (this is not ClimbableHookerVine) return;

			if (crit is Player player)
			{
				Vector2 vector9 = player.SwimDir(normalize: true);
				if (vector9.magnitude > 0f)
				{
					if (UnityEngine.Random.value < 0.05f)
						room.PlaySound(SoundID.Leaves, crit.mainBodyChunk, loop: false, 0.5f, 0.5f + UnityEngine.Random.value * 1.5f);
				}
			}
			else if (UnityEngine.Random.value < 0.05f)
					room.PlaySound(SoundID.Leaves, crit.mainBodyChunk, loop: false, 0.5f, 0.5f + UnityEngine.Random.value * 1.5f);
		}
		public bool CurrentlyClimbable() => true;

		public override void Destroy()
		{
			if (room != null)
			{
				foreach (var obj in room.updateList)
				{
					if (obj is ClimbableHookerVineRenderer renderer && renderer.climbVines.Contains(this))
					{
						renderer.climbVines.Remove(this);
						break;
					}
				}
			}

			base.Destroy();
		}
	}
}