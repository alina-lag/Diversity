using BepInEx.Logging;
using RWCustom;
using System;
using UnityEngine;

namespace Diversity
{
	public class WingCloak : PhysicalObject, IDrawable
	{
		public class SimpleBodyPart
		{
			public Vector2 pos;
			public Vector2 lastPos;
			public Vector2 vel;
			public float rad;
			public float mass;

			public SimpleBodyPart(Vector2 startPos, float radius, float bodyMass)
			{
				pos = startPos;
				lastPos = startPos;
				vel = Vector2.zero;
				rad = radius;
				mass = bodyMass;
			}

			public void Update()
			{
				lastPos = pos;
				pos += vel;
				vel *= 0.9f;
			}

			public void ConnectToPoint(Vector2 pnt, float connectionRad, bool push, float elasticMovement, Vector2 hostVel, float hostWeight, float deatachResistance)
			{
				Vector2 direction = pnt - pos;
				float distance = direction.magnitude;
				if (distance > connectionRad)
				{
					Vector2 correction = direction.normalized * (distance - connectionRad);
					pos += correction * elasticMovement;
					vel += correction * elasticMovement * 0.5f;
				}

				Vector2 toPoint = pnt - pos;
				if (toPoint.magnitude > 0.1f)
				{
					vel += toPoint.normalized * 0.1f * elasticMovement;
				}
			}
		}

		public SimpleBodyPart[] wings;
		private int firstSprite;
		private int totalSprites;
		private int wingCount = 4;
		private Color blackCol;
		private Color wingColor;
		private Vector2 zRot;
		private Vector2 lastZrot;
		private float wingFlap;
		private float lastWingFlap;
		public int WingSprite(int s, int i)
		{
			if (s == 0)
			{
				return i;
			}

			return firstSprite + 1 + i;
		}

		public WingCloak(AbstractPhysicalObject abstractPhysicalObject) : base(abstractPhysicalObject)
		{
			base.bodyChunks = new BodyChunk[1];
			base.bodyChunks[0] = new BodyChunk(this, 0, new Vector2(0f, 0f), 8f, 0.2f);
			bodyChunkConnections = new BodyChunkConnection[0];
			base.gravity = 0f;
			collisionLayer = 0;
			canBeHitByWeapons = false;

			wings = new SimpleBodyPart[wingCount];
			for (int j = 0; j < wings.GetLength(0); j++)
			{
				for (int k = 0; k < wings.GetLength(1); k++)
				{
					wings[wingCount] = new SimpleBodyPart(Vector2.zero, 2f, 0.5f);
				}
			}
			totalSprites = 1 + (wingCount * 2);
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			sLeaser.sprites = new FSprite[totalSprites];
			for (int i = 0; i < wings.GetLength(0); i++)
			{
				for (int j = 0; j < wings.GetLength(1); j++)
				{
					sLeaser.sprites[WingSprite(i, j)] = new CustomFSprite("CentipedeWing");
					sLeaser.sprites[WingSprite(i, j)].shader = rCam.room.game.rainWorld.Shaders["CicadaWing"];
				}
			}
		}

		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			if (newContatiner == null)
			{
				newContatiner = rCam.ReturnFContainer("Background");
			}

			if (sLeaser?.sprites == null)
			{
				Plugin.Logger?.Log(LogLevel.Warning, "AddToContainer: sLeaser or sprites is null");
				return;
			}

			for (int i = 0; i < sLeaser.sprites.Length; i++)
			{
				if (sLeaser.sprites[i] != null)
				{
					newContatiner.AddChild(sLeaser.sprites[i]);
				}
				else
				{
					Plugin.Logger?.Log(LogLevel.Warning, $"AddToContainer: Sprite at index {i} is null");
				}
			}
		}

		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (base.slatedForDeletetion || room == null || rCam.room != room || this.room == null)
			{
				try
				{
					if (sLeaser != null && sLeaser.sprites != null)
					{
						for (int i = 0; i < sLeaser.sprites.Length; i++) if (sLeaser.sprites[i] != null) sLeaser.sprites[i].RemoveFromContainer();
						sLeaser.sprites = null;
					}
				}
				catch (Exception ex)
				{
					Plugin.Logger?.Log(LogLevel.Error, $"Error in DrawSprites cleanup: {ex.Message}");
				}
				return;
			}

			//float num = Mathf.Lerp(lastFlying, flying, timeStacker);
			Vector2 vector2 = Vector3.Slerp(lastZrot, zRot, timeStacker);

			for (int l = 0; l < wings.GetLength(0); l++)
			{
				for (int m = 0; m < wings.GetLength(1); m++)
				{
					Vector2 vector10 = GraphSegmentPos(wingCount, timeStacker);
					Vector2 p = Vector2.Lerp(wings[wingCount].lastPos, wings[wingCount].pos, timeStacker);
					Vector2 segmentDir = GetSegmentDir(wingCount, timeStacker);
					vector10 -= Custom.PerpendicularVector(segmentDir) * 5f * Mathf.Abs(vector2.y) * ((l == 0) ? (-1f) : 1f);
					p.y -= (18f + 18f * Mathf.Sin((Mathf.Lerp(lastWingFlap, wingFlap, timeStacker) + ((m == 0) ? 0.33f : 0f)) * (float)Math.PI * 2f))/* * num*/;
					p = vector10 + Custom.DirVec(vector10, p)/* * Mathf.Lerp(40f, 60f, num)*/;
					Vector2 vector11 = Vector3.Slerp(Custom.PerpendicularVector(segmentDir) * ((l == 0) ? (-1f) : 1f), new Vector2((l == 0) ? (-1f) : 1f, 0f), 1f /*num*/);
					int num8 = ((l == 0 != vector2.x > 0f) ? 1 : 0);
					(sLeaser.sprites[WingSprite(num8, m)] as CustomFSprite).MoveVertice(1, p + vector11 * 2f - camPos);
					(sLeaser.sprites[WingSprite(num8, m)] as CustomFSprite).MoveVertice(0, p - vector11 * 2f - camPos);
					(sLeaser.sprites[WingSprite(num8, m)] as CustomFSprite).MoveVertice(2, vector10 + vector11 * 2f - camPos);
					(sLeaser.sprites[WingSprite(num8, m)] as CustomFSprite).MoveVertice(3, vector10 - vector11 * 2f - camPos);
				}
			}
		}

		public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			blackCol = palette.blackColor;
			for (int m = 0; m < wings.GetLength(0); m++)
			{
				for (int n = 0; n < wings.GetLength(1); n++)
				{
					(sLeaser.sprites[WingSprite(m, n)] as CustomFSprite).verticeColors[2] = Color.Lerp(palette.fogColor, wingColor, 0.5f);
					(sLeaser.sprites[WingSprite(m, n)] as CustomFSprite).verticeColors[3] = Color.Lerp(palette.fogColor, wingColor, 0.5f);
					(sLeaser.sprites[WingSprite(m, n)] as CustomFSprite).verticeColors[0] = Color.Lerp(palette.fogColor, new Color(1f, 1f, 1f), 0.5f);
					(sLeaser.sprites[WingSprite(m, n)] as CustomFSprite).verticeColors[1] = Color.Lerp(palette.fogColor, new Color(1f, 1f, 1f), 0.5f);
				}
			}
		}

		public Vector2 GetSegmentDir(int seg, float timeStacker)
		{
			if (seg == 0) return Custom.DirVec(GetSegmentPos(1, timeStacker), GetSegmentPos(0, timeStacker));
			return Custom.DirVec(GetSegmentPos(seg, timeStacker), GetSegmentPos(seg - 1, timeStacker));
		}
		public Vector2 GetSegmentPos(int seg, float timeStacker)
		{
			if (seg < base.bodyChunks.Length)
			{
				return Vector2.Lerp(base.bodyChunks[seg].lastPos, base.bodyChunks[seg].pos, timeStacker);
			}

			return Vector2.Lerp(base.firstChunk.pos, base.firstChunk.lastPos, timeStacker);
		}
		private Vector2 GraphSegmentPos(int i, float timeStacker)
		{
			return GetSegmentPos(i - wings.Length, timeStacker);
		}
	}
}