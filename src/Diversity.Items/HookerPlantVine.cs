using RWCustom;
using System;
using UnityEngine;
using Color = UnityEngine.Color;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class HookerPlantVine : UpdatableAndDeletable
	{
		public class HookerPlantVineGraphic : RopeGraphic
		{
			public struct Leaf
			{
				public Vector2 pos;
				public float size;

				public Leaf(Vector2 pos, float size)
				{
					this.pos = pos;
					this.size = size;
				}
			}
			public struct DecorativeCircle
			{
				public Vector2 pos;
				public float size;
				public float phase;
				public DecorativeCircle(Vector2 pos, float size, float phase)
				{
					this.pos = pos;
					this.size = size;
					this.phase = phase;
				}
			}
			public class GraphicStalk
			{
				public int vineSegment;
				public float offset;
				public float length;
				public HookerPlantFruit fruit;
				public int regenCyclesLeft;
				public bool regenReady;
				public Vector2[] segs;
				public Vector2[] lastSegs;
				public Vector2[] vels;
			}

			public HookerPlantVine owner;
			public int firstSprite;
			public int sprites;
			public int segmentCount;
			public int stalkSegments = 4;
			public Leaf[] leaves;
			public DecorativeCircle[] decorativeCircles;
			public GraphicStalk[] stalks;
			public int LeafSprite(int leaf) => firstSprite + 1 + leaf;
			public int CircleSprite(int circle) => firstSprite + 1 + leaves.Length + circle;
			public int StalkSprite(int stalk) => firstSprite + 1 + leaves.Length + decorativeCircles.Length + stalk;

			public HookerPlantVineGraphic(HookerPlantVine owner, int segments, int firstSprite) : base(segments)
			{
				this.owner = owner;
				this.firstSprite = firstSprite;
				segmentCount = owner.segments.GetLength(0);

				if (owner.room.abstractRoom.singleRealizedRoom) leaves = new Leaf[Math.Max(0, segments + Random.Range(0, 10))];
				else leaves = new Leaf[Math.Max(0, segments * 2 + Random.Range(-5, 10))];

				for (int i = 0; i < leaves.Length; i++)
				{
					leaves[i] = new Leaf(new Vector2(Mathf.Lerp(-1f, 1f, Random.value) * 2f, Random.value), Mathf.Pow(Random.value, 1.4f));
				}

				int circleCount = Mathf.Max(1, segments / 3);
				decorativeCircles = new DecorativeCircle[circleCount];
				for (int i = 0; i < circleCount; i++)
				{
					float circlePosY = (i + 1f) / (circleCount + 1f);
					decorativeCircles[i] = new DecorativeCircle(new Vector2(Random.value * 3f - 1f/* fruit hight difference from vine line */,
						circlePosY * UnityEngine.Random.value * 5f) /* distance between fruits */, Random.Range(0.1f, 0.3f), Random.value * Mathf.PI * 8f);
				}

				int fruitCount = owner.CalculateFruitCount(owner.segments.GetLength(0));
				stalks = new GraphicStalk[fruitCount];

				for (int i = 0; i < fruitCount; i++)
				{
					float t = (i + 1f) / (fruitCount + 1f);
					int seg = Mathf.RoundToInt(t * (segmentCount - 1));
					seg = Mathf.Clamp(seg, 1, segmentCount - 2);

					stalks[i] = new GraphicStalk
					{
						vineSegment = seg,
						offset = Random.Range(-1f, 1f),
						length = Random.Range(20f, 50f),
						fruit = null,
						segs = new Vector2[stalkSegments],
						lastSegs = new Vector2[stalkSegments],
						vels = new Vector2[stalkSegments]
					};

					Vector2 basePos = GetStalkBasePos(stalks[i], 1f);
					for (int j = 0; j < stalkSegments; j++)
					{
						float segT = (float)j / (stalkSegments - 1);
						stalks[i].segs[j] = basePos + new Vector2(0f, -stalks[i].length * segT);
						stalks[i].lastSegs[j] = stalks[i].segs[j];
						stalks[i].vels[j] = Vector2.zero;
					}
				}

				sprites = 1 + leaves.Length + decorativeCircles.Length + stalks.Length;
			}

			public override void Update()
			{
				if (segments == null || owner == null || owner.segments == null) return;

				int minLength = Math.Min(segmentCount, owner.segments.GetLength(0));
				for (int i = 0; i < minLength; i++)
				{
					segments[i].lastPos = segments[i].pos;
					segments[i].pos = owner.segments[i, 0];
				}

				UpdateStalksPhysics();
			}
			private void UpdateStalksPhysics()
			{
				if (stalks == null) return;

				foreach (var stalk in stalks)
				{
					Vector2 basePos = GetStalkBasePos(stalk, 1f);

					for (int i = 0; i < stalk.segs.Length; i++) stalk.lastSegs[i] = stalk.segs[i];
					stalk.segs[0] = basePos;
					stalk.vels[0] = Vector2.zero;

					for (int i = 1; i < stalk.segs.Length; i++)
					{
						stalk.vels[i].y -= owner.room.gravity * 0.2f;
						stalk.vels[i] *= 0.95f;
						stalk.segs[i] += stalk.vels[i];
						stalk.segs[i] = Vector2.Lerp(stalk.segs[i], basePos + new Vector2(0f, -stalk.length * ((float)i / (stalk.segs.Length - 1))), 0.05f);
					}

					if (stalk.fruit != null && !stalk.fruit.slatedForDeletetion)
					{
						int lastSeg = stalk.segs.Length - 1;
						Vector2 fruitPos = stalk.fruit.firstChunk.pos;
						Vector2 dirToFruit = (fruitPos - stalk.segs[lastSeg]).normalized;
						float distToFruit = Vector2.Distance(stalk.segs[lastSeg], fruitPos);

						if (distToFruit > stalk.length * 0.1f)
						{
							float attractionForce = Mathf.Min(0.5f, distToFruit * 0.1f);
							stalk.segs[lastSeg] += dirToFruit * attractionForce;
						}
					}

					for (int iter = 0; iter < 3; iter++)
					{
						for (int i = 1; i < stalk.segs.Length; i++)
						{
							Vector2 direction = (stalk.segs[i] - stalk.segs[i - 1]).normalized;
							float currentDist = Vector2.Distance(stalk.segs[i], stalk.segs[i - 1]);
							float targetDist = stalk.length / (stalk.segs.Length - 1);

							if (Mathf.Abs(currentDist - targetDist) > 0.01f)
							{
								float correction = (currentDist - targetDist) * 0.3f;
								Vector2 correctionVec = direction * correction;

								stalk.segs[i] -= correctionVec * 0.5f;
								stalk.segs[i - 1] += correctionVec * 0.5f;
							}
						}
					}

					for (int i = 1; i < stalk.segs.Length; i++)
					{
						float minDist = stalk.length / (stalk.segs.Length * 2f);
						float currentDist = Vector2.Distance(stalk.segs[i], stalk.segs[i - 1]);

						if (currentDist < minDist && currentDist > 0.01f)
						{
							Vector2 dir = (stalk.segs[i] - stalk.segs[i - 1]).normalized;
							stalk.segs[i] = stalk.segs[i - 1] + dir * minDist;
						}
					}
				}
			}

			public override void ConnectPhase(float totalRopeLength) { }
			public override void MoveSegment(int segment, Vector2 goalPos, Vector2 smoothedGoalPos)
			{
				segments[segment].vel *= 0f;
				if (owner.room.GetTile(smoothedGoalPos).Solid && !owner.room.GetTile(goalPos).Solid)
				{
					FloatRect floatRect = Custom.RectCollision(smoothedGoalPos, goalPos, owner.room.TileRect(owner.room.GetTilePosition(smoothedGoalPos)).Grow(3f));
					segments[segment].pos = new Vector2(floatRect.left, floatRect.bottom);
				}
				else segments[segment].pos = smoothedGoalPos;
			}

			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				if (firstSprite < 0 || firstSprite >= sLeaser.sprites.Length)
				{
					Plugin.Logger?.LogError($"Invalid firstSprite index: {firstSprite}");
					return;
				}

				sLeaser.sprites[firstSprite] = TriangleMesh.MakeLongMeshAtlased(segmentCount, pointyTip: false, customColor: true);

				for (int i = 0; i < leaves.Length; i++)
				{
					if (LeafSprite(i) < sLeaser.sprites.Length)
					{
						sLeaser.sprites[LeafSprite(i)] = new FSprite("Leaf" + Random.Range(0, 5), quadType: false);
						sLeaser.sprites[LeafSprite(i)].scale = leaves[i].size * 1.55f;
						sLeaser.sprites[LeafSprite(i)].anchorY = 0.9f;
						sLeaser.sprites[LeafSprite(i)].rotation = Random.value * 360f;
					}
					else Plugin.Logger?.LogWarning($"Leaf sprite index {LeafSprite(i)} out of bounds");
				}
				for (int i = 0; i < decorativeCircles.Length; i++)
				{
					if (CircleSprite(i) < sLeaser.sprites.Length)
					{
						sLeaser.sprites[CircleSprite(i)] = new FSprite("Circle20");
						sLeaser.sprites[CircleSprite(i)].scale = decorativeCircles[i].size;
					}
					else Plugin.Logger?.LogWarning($"Circle sprite index {CircleSprite(i)} out of bounds");
				}
				for (int i = 0; i < stalks.Length; i++)
				{
					int idx = StalkSprite(i);
					sLeaser.sprites[idx] = TriangleMesh.MakeLongMeshAtlased(stalkSegments, false, true);
				}

				ApplyPalette(sLeaser, rCam, rCam.currentPalette);
			}
			public override void DrawSprite(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				if (sLeaser.sprites == null || sLeaser.sprites.Length == 0)
				{
					if (sLeaser.sprites != null) foreach (var sprite in sLeaser.sprites) sprite.isVisible = false;
					return;
				}

				Vector2 vinePos = Vector2.Lerp(segments[0].lastPos, segments[0].pos, timeStacker);
				vinePos += Custom.DirVec(Vector2.Lerp(segments[1].lastPos, segments[1].pos, timeStacker), vinePos) * 1f;
				if (segmentCount < 2) return;
				float thickness = 2f;
				for (int i = 0; i < segmentCount; i++)
				{
					_ = (float)i / (float)(segmentCount - 1);
					Vector2 segmentPos = Vector2.Lerp(segments[i].lastPos, segments[i].pos, timeStacker);
					if (i < segmentCount - 1)
					{
						Vector2.Lerp(segments[i + 1].lastPos, segments[i + 1].pos, timeStacker);
					}

					Vector2 dir = vinePos - segmentPos;
					if (dir.sqrMagnitude < 0.0001f) continue;
					Vector2 direction = Custom.PerpendicularVector(dir.normalized);
					if (float.IsNaN(segmentPos.x) || float.IsNaN(segmentPos.y)) return;
					(sLeaser.sprites[firstSprite] as TriangleMesh).MoveVertice(i * 4 + 0, vinePos - direction * thickness - camPos);
					(sLeaser.sprites[firstSprite] as TriangleMesh).MoveVertice(i * 4 + 1, vinePos + direction * thickness - camPos);
					(sLeaser.sprites[firstSprite] as TriangleMesh).MoveVertice(i * 4 + 2, segmentPos - direction * thickness - camPos);
					(sLeaser.sprites[firstSprite] as TriangleMesh).MoveVertice(i * 4 + 3, segmentPos + direction * thickness - camPos);
					vinePos = segmentPos;
				}
				for (int j = 0; j < leaves.Length; j++)
				{
					Vector2 leafPos = OnVinePos(leaves[j].pos, timeStacker);
					sLeaser.sprites[LeafSprite(j)].x = leafPos.x - camPos.x;
					sLeaser.sprites[LeafSprite(j)].y = leafPos.y - camPos.y;
				}
				for (int i = 0; i < decorativeCircles.Length; i++)
				{
					Vector2 circlePos = OnVinePos(decorativeCircles[i].pos, timeStacker);
					float pulse = 1f + Mathf.Sin((Time.time + decorativeCircles[i].phase) * 0.5f) * 0.1f;
					sLeaser.sprites[CircleSprite(i)].x = circlePos.x - camPos.x;
					sLeaser.sprites[CircleSprite(i)].y = circlePos.y - camPos.y;
					sLeaser.sprites[CircleSprite(i)].scale = decorativeCircles[i].size * 1.5f * pulse;
					sLeaser.sprites[CircleSprite(i)].alpha = 0.9f * pulse;
				}
				for (int i = 0; i < stalks.Length; i++)
				{
					TriangleMesh mesh = sLeaser.sprites[StalkSprite(i)] as TriangleMesh;
					DrawStalk(mesh, stalks[i], timeStacker, camPos);
				}
			}
			public void DrawStalk(TriangleMesh mesh, GraphicStalk stalk, float timeStacker, Vector2 camPos)
			{
				Vector2 basePos = GetStalkBasePos(stalk, timeStacker);
				if (float.IsNaN(basePos.x) || float.IsNaN(basePos.y)) basePos = Vector2.zero;
				if (stalk == null || stalk.segs == null || stalk.segs.Length < 2)
				{
					mesh.isVisible = false;
					return;
				}
				mesh.isVisible = true;

				int segCount = stalk.segs.Length;
				Vector2 prev = Vector2.Lerp(stalk.lastSegs[0], stalk.segs[0], timeStacker);
				float width = 1.4f;

				for (int i = 0; i < segCount; i++)
				{
					Vector2 curr;
					if (i == segCount - 1 && stalk.fruit != null && stalk.fruit.room != null)
					{
						curr = Vector2.Lerp(stalk.fruit.firstChunk.lastPos, stalk.fruit.firstChunk.pos, timeStacker);
					}
					else
					{
						if (i < stalk.lastSegs.Length && i < stalk.segs.Length) curr = Vector2.Lerp(stalk.lastSegs[i], stalk.segs[i], timeStacker);
						else
						{
							float a = (float)i / (stalk.segs.Length - 1);
							curr = basePos + new Vector2(0f, -stalk.length * a);
						}
					}

					Vector2 dir = (curr - prev);
					if (dir.sqrMagnitude < 0.001f) dir = Vector2.down;
					Vector2 normal = Custom.PerpendicularVector(dir.normalized);

					float t = (float)i / (segCount - 1);
					float startWidth = 1.4f;
					float endWidth = 0.75f;
					float currentWidth = Mathf.Lerp(startWidth, endWidth, t);
					float nextWidth = Mathf.Lerp(startWidth, endWidth, Mathf.Clamp01((float)(i + 1) / (stalk.segs.Length - 1)));

					int v = i * 4;
					if (v + 3 >= mesh.vertices.Length) break;

					mesh.MoveVertice(v + 0, prev - normal * width - camPos);
					mesh.MoveVertice(v + 1, prev + normal * width - camPos);
					mesh.MoveVertice(v + 2, curr - normal * nextWidth - camPos);
					mesh.MoveVertice(v + 3, curr + normal * nextWidth - camPos);

					Color fruitVineColor = new Color(0.878f, 0.690f, 1f);
					Color segColor;

					if (stalk.fruit != null)
					{
						segColor = Color.Lerp(owner.EffectColor, fruitVineColor, t);
						segColor = Color.Lerp(segColor, fruitVineColor, Mathf.SmoothStep(0f, 1f, t));
					}
					else segColor = Color.Lerp(owner.EffectColor, owner.EffectColor * 0.7f, t * 0.3f);

					mesh.verticeColors[v + 0] = segColor;
					mesh.verticeColors[v + 1] = segColor;
					mesh.verticeColors[v + 2] = segColor;
					mesh.verticeColors[v + 3] = segColor;

					prev = curr;
					width = nextWidth;
				}
			}
			public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
			{
				for (int i = 0; i < (sLeaser.sprites[firstSprite] as TriangleMesh).vertices.Length; i++)
				{
					float floatPos = (float)i / (float)((sLeaser.sprites[firstSprite] as TriangleMesh).vertices.Length - 1);
					(sLeaser.sprites[firstSprite] as TriangleMesh).verticeColors[i] = Color.Lerp(palette.blackColor, owner.EffectColor, OnVineEffectColorFac(floatPos));
				}
				for (int j = 0; j < leaves.Length; j++)
				{
					sLeaser.sprites[LeafSprite(j)].color = Color.Lerp(palette.blackColor, owner.EffectColor, OnVineEffectColorFac(leaves[j].pos.y));
				}
				for (int k = 0; k < decorativeCircles.Length; k++)
				{
					if (CircleSprite(k) < sLeaser.sprites.Length)
					{
						sLeaser.sprites[CircleSprite(k)].color = new Color(0.965f, 0.914f, 1f);
					}
				}
				//foreach (var stalkMesh in stalkMeshes)
				//{
				//	for (int i = 0; i < stalkMesh.verticeColors.Length; i++)
				//	{
				//		float t = (float)i / (stalkMesh.verticeColors.Length - 1);
				//		stalkMesh.verticeColors[i] = Color.Lerp(palette.blackColor, owner.EffectColor, t);
				//	}
				//}
			}

			public virtual float OnVineEffectColorFac(float floatPos) => Mathf.Clamp(Mathf.Pow(floatPos, 1.5f) * 0.4f, 0.5f, 1f);
			public Vector2 OnVinePos(Vector2 pos, float timeStacker)
			{
				Vector2 p = OneDimensionalVinePos(pos.y - 1f / (float)(segmentCount - 1), timeStacker);
				Vector2 p2 = OneDimensionalVinePos(pos.y + 1f / (float)(segmentCount - 1), timeStacker);
				return OneDimensionalVinePos(pos.y, timeStacker) + Custom.PerpendicularVector(Custom.DirVec(p, p2)) * pos.x;
			}
			public Vector2 OneDimensionalVinePos(float floatPos, float timeStacker)
			{
				int num = Custom.IntClamp(Mathf.FloorToInt(floatPos * (float)(segmentCount - 1)), 0, segmentCount - 1);
				int num2 = Custom.IntClamp(num + 1, 0, segmentCount - 1);
				float t = Mathf.InverseLerp(num, num2, floatPos * (float)(segmentCount - 1));
				return Vector2.Lerp(Vector2.Lerp(segments[num].lastPos, segments[num2].lastPos, t), Vector2.Lerp(segments[num].pos, segments[num2].pos, t), timeStacker);
			}

			public Vector2 GetStalkBasePos(GraphicStalk stalk, float timeStacker)
			{
				float t = stalk.vineSegment / (float)(segmentCount - 1);

				Vector2 p = OneDimensionalVinePos(t, timeStacker);
				Vector2 pPrev = OneDimensionalVinePos(Mathf.Max(0f, t - 0.01f), timeStacker);
				Vector2 pNext = OneDimensionalVinePos(Mathf.Min(1f, t + 0.01f), timeStacker);

				Vector2 tangent = (pNext - pPrev).normalized;

				if (tangent.sqrMagnitude < 0.001f) tangent = Vector2.down;

				Vector2 normal = Custom.PerpendicularVector(tangent);

				return p + normal * (stalk.offset * 2f);
			}
			public Vector2 GetStalkTipPos(GraphicStalk stalk, float timeStacker)
			{
				Vector2 basePos = GetStalkBasePos(stalk, timeStacker);
				return basePos + Vector2.down * stalk.length;
			}
		}

		public HookerPlantVineGraphic graphic;
		public Color baseColor;
		public float conRad;
		public float pushApart;
		public Vector2[,] segments;
		public Vector2? stuckPosA;
		public Vector2? stuckPosB;
		public BodyChunk stuckChunkA;
		public BodyChunk stuckChunkB;
		public Color EffectColor => baseColor;
		internal int fruitCount;
		private Vector2 posA, posB;
		private bool initialized;
		internal float vineLength;

		public HookerPlantVine(Room room, float length, Vector2 spawnPosA, Vector2 spawnPosB, bool stuckAtA, bool stuckAtB, int fruitCount = -1) : base()
		{
			Plugin.Logger.LogInfo($"[HPV] CONSTRUCTOR called with fruits. Room={room?.abstractRoom?.name}, length={length}");
			base.room = room;
			conRad = 10f;
			pushApart = 0.15f;
			vineLength = length;
			if (stuckAtA) stuckPosA = spawnPosA;
			if (stuckAtB) stuckPosB = spawnPosB;

			segments = new Vector2[Mathf.Max(2, (int)Mathf.Clamp(length / conRad, 1f, 200f)), 3];
			if (fruitCount <= 0) this.fruitCount = CalculateFruitCount(segments.GetLength(0));
			else this.fruitCount = fruitCount;
			Plugin.Logger.LogInfo($"[HPV] CONSTRUCTOR called with fruits. Segment amount={Mathf.Max(2, (int)Mathf.Clamp(length / conRad, 1f, 200f))}," +
				$"fruit amount coded={fruitCount}, fruit amount set={this.fruitCount}");

			for (int i = 0; i < segments.GetLength(0); i++)
			{
				float t = (float)i / (float)(segments.GetLength(0) - 1);
				segments[i, 0] = Vector2.Lerp(spawnPosA, spawnPosB, t) + Custom.RNV() * Random.value;
				segments[i, 1] = segments[i, 0];
				segments[i, 2] = Custom.RNV() * Random.value;
			}

			Vector2 colorPos = stuckPosA ?? stuckChunkA?.pos ?? spawnPosA;
			if (room.game?.cameras == null || room.game.cameras.Length == 0) baseColor = Color.white;
			else
			{
				RoomPalette currentPalette = room.game.cameras[0].currentPalette;
				baseColor = currentPalette.texture.GetPixel(15 + (int)colorPos.x % 9, 2 + (int)colorPos.x % 2);
				baseColor += currentPalette.texture.GetPixel(4, 8) / 2f;
				float num = base.room.game.cameras[0].PaletteDarkness() * 0.1f;
				baseColor -= new Color(num, num, num, 1f);
				baseColor.r = Mathf.Clamp(baseColor.r, 0f, 1f);
				baseColor.g = Mathf.Clamp(baseColor.g, 0f, 1f);
				baseColor.b = Mathf.Clamp(baseColor.b, 0f, 1f);
				baseColor.a = Mathf.Clamp(baseColor.a, 0f, 1f);
			}
		}
		public HookerPlantVine(Room room, float length, BodyChunk spawnPosA, BodyChunk spawnPosB, bool stuckAtA, bool stuckAtB)
		{
			base.room = room;
			conRad = 10f;
			pushApart = 0.15f;
			if (stuckAtA) stuckChunkA = spawnPosA;
			if (stuckAtB) stuckChunkB = spawnPosB;

			segments = new Vector2[Mathf.Max(2, (int)Mathf.Clamp(length / conRad, 1f, 200f)), 3];
			for (int i = 0; i < segments.GetLength(0); i++)
			{
				float t = (float)i / (float)(segments.GetLength(0) - 1);
				segments[i, 0] = Vector2.Lerp(spawnPosA.pos, spawnPosB.pos, t) + Custom.RNV() * Random.value;
				segments[i, 1] = segments[i, 0];
				segments[i, 2] = Custom.RNV() * Random.value;
			}

			if (room.game?.cameras == null || room.game.cameras.Length == 0) baseColor = Color.white;
			else
			{
				RoomPalette currentPalette = base.room.game.cameras[0].currentPalette;
				baseColor = currentPalette.texture.GetPixel(15 + (int)stuckChunkA.pos.x % 9, 2 + (int)stuckChunkA.pos.x % 2);
				baseColor += currentPalette.texture.GetPixel(4, 8) / 2f;
				float num = base.room.game.cameras[0].PaletteDarkness() * 0.1f;
				baseColor -= new Color(num, num, num, 1f);
				baseColor.r = Mathf.Clamp(baseColor.r, 0f, 1f);
				baseColor.g = Mathf.Clamp(baseColor.g, 0f, 1f);
				baseColor.b = Mathf.Clamp(baseColor.b, 0f, 1f);
				baseColor.a = Mathf.Clamp(baseColor.a, 0f, 1f);
			}
		}

		public override void Update(bool eu)
		{
			base.Update(eu);
			if (room == null || room.abstractRoom == null || slatedForDeletetion)
			{
				Plugin.Logger.LogError("[HPV] Cannot update - room is null or deleted!");
				return;
			}

			if (segments == null)
			{
				Plugin.Logger.LogError("[HPV] Segments is null in Update!");
				return;
			}

			if (stuckChunkA != null && (stuckChunkA.owner == null || stuckChunkA.owner.slatedForDeletetion)) stuckChunkA = null;
			if (stuckChunkB != null && (stuckChunkB.owner == null || stuckChunkB.owner.slatedForDeletetion)) stuckChunkB = null;

			for (int i = 2; i < segments.GetLength(0); i++)
			{
				Vector2 vector = Custom.DirVec(segments[i - 2, 0], segments[i, 0]);
				segments[i - 2, 2] -= vector * pushApart;
				segments[i, 2] += vector * pushApart;
			}

			if (room.aimap != null)
			{
				for (int j = 0; j < segments.GetLength(0); j++)
				{
					_ = (float)j / (float)(segments.GetLength(0) - 1);
					segments[j, 2].y -= 0.9f * room.gravity * GravityAffected(j);
					segments[j, 1] = segments[j, 0];
					segments[j, 0] += segments[j, 2];
					segments[j, 2] *= 0.999f;
					if (room.gravity < 1f && room.readyForAI && room.aimap.getTerrainProximity(segments[j, 0]) < 4)
					{
						IntVector2 tilePosition = room.GetTilePosition(segments[j, 0]);
						Vector2 vector2 = new Vector2(0f, 0f);
						for (int k = 0; k < 4; k++)
						{
							if (!room.GetTile(tilePosition + Custom.fourDirections[k]).Solid && !room.aimap.getAItile(tilePosition + Custom.fourDirections[k]).narrowSpace)
							{
								float num = 0f;
								for (int l = 0; l < 4; l++)
								{
									num += (float)room.aimap.getTerrainProximity(tilePosition + Custom.fourDirections[k] + Custom.fourDirections[l]);
								}

								vector2 += Custom.fourDirections[k].ToVector2() * num;
							}
						}

						segments[j, 2] += vector2.normalized * ((!room.GetTile(segments[j, 0]).Solid)
							? Custom.LerpMap(room.aimap.getTerrainProximity(segments[j, 0]), 0f, 3f, 2f, 0.2f) : 1f) * (1f - room.gravity);
					}

					if (j > 2 && room.aimap.getTerrainProximity(segments[j, 0]) < 3)
					{
						SharedPhysics.TerrainCollisionData cd2 = SharedPhysics.VerticalCollision
							(cd: new SharedPhysics.TerrainCollisionData
							(segments[j, 0], segments[j, 1], segments[j, 2], 2f, new IntVector2(0, 0), goThroughFloors: true), room: room);
						cd2 = SharedPhysics.HorizontalCollision(room, cd2);
						segments[j, 0] = cd2.pos;
						segments[j, 2] = cd2.vel;
						if (cd2.contactPoint.x != 0) segments[j, 2].y *= 0.6f;
						if (cd2.contactPoint.y != 0) segments[j, 2].x *= 0.6f;
					}
				}
			}

			ConnectToWalls();
			for (int m = segments.GetLength(0) - 1; m > 0; m--) Connect(m, m - 1);
			ConnectToWalls();
			for (int m = 1; m < segments.GetLength(0); m++) Connect(m, m - 1);
			ConnectToWalls();
			if (graphic != null)
			{
				graphic.Update();
				if (graphic.stalks != null)
				{
					foreach (var stalk in graphic.stalks)
					{
						//if (stalk.fruit == null && stalk.regenCyclesLeft > 0)
						//{
						//	stalk.regenCyclesLeft--;
						//	if (stalk.regenCyclesLeft == 0) SpawnFruitForStalk(stalk);
						//}

						if (stalk.fruit != null && stalk.fruit.slatedForDeletetion)
						{
							stalk.fruit = null;
							stalk.regenCyclesLeft = Random.Range(2, 5);
						}
					}
				}
				if (!initialized)
				{
					initialized = true;
					InitAfterRoomLoaded();
				}
			}
		}

		public int CalculateFruitCount(int segmentCount)
		{
			int count = Mathf.Max(1, segmentCount / 3);
			Plugin.Logger.LogInfo($"[HPV] Creating fruits for stalks={count} for vine with {segmentCount} segments");
			return Mathf.Clamp(count, 1, 10);
		}

		public void InitAfterRoomLoaded()
		{
			if (graphic == null || graphic.stalks == null) return;
			foreach (var stalk in graphic.stalks) if (stalk.fruit == null) SpawnFruitForStalk(stalk);
		}

		private void SpawnFruitForStalk(HookerPlantVine.HookerPlantVineGraphic.GraphicStalk stalk)
		{
			if (room.abstractRoom == null) return;

			Vector2 pos = graphic.GetStalkTipPos(stalk, 1f);
			WorldCoordinate coord = room.GetWorldCoordinate(pos);

			var absFruit = new HookerPlantFruitAbstract(room.world, null, coord, room.game.GetNewID(), room.abstractRoom.index, -1, null) { shouldBeAttached = true };

			room.abstractRoom.AddEntity(absFruit);
			absFruit.RealizeInRoom();

			foreach (var obj in room.updateList)
			{
				if (obj is HookerPlantFruit fruit && fruit.abstractPhysicalObject == absFruit)
				{
					stalk.fruit = fruit;
					fruit.attachedStalk = stalk;
					break;
				}
			}
		}

		public void CycleTick()
		{
			foreach (ref var stalk in graphic.stalks.AsSpan())
			{
				if (stalk.fruit != null) continue;

				if (stalk.regenCyclesLeft > 0)
				{
					stalk.regenCyclesLeft--;
					if (stalk.regenCyclesLeft == 0) SpawnFruitForStalk(stalk);
				}
			}
		}

		private void ConnectToWalls()
		{
			if (stuckPosA.HasValue)
			{
				segments[0, 0] = stuckPosA.Value;
				segments[0, 2] *= 0f;
			}
			else if (stuckChunkA != null)
			{
				segments[0, 0] = stuckChunkA.pos;
				segments[0, 2] *= 0f;
			}

			if (stuckPosB.HasValue)
			{
				segments[segments.GetLength(0) - 1, 0] = stuckPosB.Value;
				segments[segments.GetLength(0) - 1, 2] *= 0f;
			}
			else if (stuckChunkB != null)
			{
				segments[segments.GetLength(0) - 1, 0] = stuckChunkB.pos;
				segments[segments.GetLength(0) - 1, 2] *= 0f;
			}
		}

		private void Connect(int A, int B)
		{
			Vector2 normalized = (segments[A, 0] - segments[B, 0]).normalized;
			float num = Vector2.Distance(segments[A, 0], segments[B, 0]);
			float num2 = Mathf.InverseLerp(0f, conRad, num);
			segments[A, 0] += normalized * (conRad - num) * 0.5f * num2;
			segments[A, 2] += normalized * (conRad - num) * 0.5f * num2;
			segments[B, 0] -= normalized * (conRad - num) * 0.5f * num2;
			segments[B, 2] -= normalized * (conRad - num) * 0.5f * num2;
		}

		public virtual float GravityAffected(int seg) => 1f;

		public override void Destroy() => base.Destroy();
	}
}