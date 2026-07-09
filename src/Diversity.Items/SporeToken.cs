using RWCustom;
using System;
using UnityEngine;

namespace Diversity
{
	public class SporeToken : UpdatableAndDeletable, IDrawable
	{
		public class TokenStalk : UpdatableAndDeletable, IDrawable
		{
			public Vector2 hoverPos;

			public SporeToken token;

			public Vector2[,] stalk;

			public Vector2 basePos;

			public Vector2 mainDir;

			public float flip;

			public Vector2 armPos;

			public Vector2 lastArmPos;

			public Vector2 armVel;

			public Vector2 armGetToPos;

			public Vector2 head;

			public Vector2 lastHead;

			public Vector2 headVel;

			public Vector2 headDir;

			public Vector2 lastHeadDir;

			private float headDist = 15f;

			public float armLength;

			private Vector2[,] coord;

			private float coordLength;

			private float coordSeg = 3f;

			private float[,] curveLerps;

			private float keepDistance;

			private float sinCounter;

			private float lastSinCounter;

			private float lampPower;

			private float lastLampPower;

			private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;

			public Color lampColor;

			public bool forceSatellite;

			public int sataFlasherLight;

			private Color lampOffCol;

			public int BaseSprite => 0;

			public int Arm1Sprite => 1;

			public int Arm2Sprite => 2;

			public int Arm3Sprite => 3;

			public int Arm4Sprite => 4;

			public int Arm5Sprite => 5;

			public int ArmJointSprite => 6;

			public int SocketSprite => 7;

			public int HeadSprite => 8;

			public int LampSprite => 9;

			public int SataFlasher => 10;

			public int TotalSprites => (ModManager.MSC ? 11 : 10) + coord.GetLength(0);

			public float alive
			{
				get
				{
					if (token == null)
					{
						return 0f;
					}

					return 0.25f + 0.75f;
				}
			}

			public int CoordSprite(int s)
			{
				return (ModManager.MSC ? 11 : 10) + s;
			}

			public TokenStalk(Room room, Vector2 hoverPos, Vector2 basePos, SporeToken token)
			{
				this.token = token;
				this.hoverPos = hoverPos;
				this.basePos = basePos;
				if (token != null)
				{
					lampPower = 1f;
					lastLampPower = 1f;
				}

				lampColor = Color.Lerp(RainWorld.GoldRGB, new Color(1f, 1f, 1f), 0.5f);
				UnityEngine.Random.State state = UnityEngine.Random.state;
				UnityEngine.Random.InitState((int)(hoverPos.x * 10f) + (int)(hoverPos.y * 10f));
				curveLerps = new float[2, 5];
				for (int i = 0; i < curveLerps.GetLength(0); i++)
				{
					curveLerps[i, 0] = 1f;
					curveLerps[i, 1] = 1f;
				}

				curveLerps[0, 3] = UnityEngine.Random.value * 360f;
				curveLerps[1, 3] = Mathf.Lerp(10f, 20f, UnityEngine.Random.value);
				flip = ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f);
				mainDir = Custom.DirVec(basePos, hoverPos);
				coordLength = Vector2.Distance(basePos, hoverPos) * 0.6f;
				coord = new Vector2[(int)(coordLength / coordSeg), 3];
				armLength = Vector2.Distance(basePos, hoverPos) / 2f;
				armPos = basePos + mainDir * armLength;
				lastArmPos = armPos;
				armGetToPos = armPos;
				for (int j = 0; j < coord.GetLength(0); j++)
				{
					coord[j, 0] = armPos;
					coord[j, 1] = armPos;
				}

				head = hoverPos - mainDir * headDist;
				lastHead = head;
				UnityEngine.Random.state = state;
			}

			public override void Update(bool eu)
			{
				lastArmPos = armPos;
				armPos += armVel;
				armPos = Custom.MoveTowards(armPos, armGetToPos, (0.8f + armLength / 150f) / 2f);
				armVel *= 0.8f;
				armVel += Vector2.ClampMagnitude(armGetToPos - armPos, 4f) / 11f;
				lastHead = head;
				if (token != null && token.placedObj != null)
				{
					sataFlasherLight += 2;
				}

				head += headVel;
				headVel *= 0.8f;
				if (token != null && token.slatedForDeletetion)
				{
					token = null;
				}

				lastLampPower = lampPower;
				lastSinCounter = sinCounter;
				sinCounter += UnityEngine.Random.value * lampPower;
				if (token != null)
				{
					lampPower = Custom.LerpAndTick(lampPower, 1f, 0.02f, 1f / 60f);
				}
				else
				{
					lampPower = Mathf.Max(0f, lampPower - 1f / 120f);
				}

				if (!Custom.DistLess(head, armPos, coordLength))
				{
					headVel -= Custom.DirVec(armPos, head) * (Vector2.Distance(armPos, head) - coordLength) * 0.8f;
					head -= Custom.DirVec(armPos, head) * (Vector2.Distance(armPos, head) - coordLength) * 0.8f;
				}

				headVel += (Vector2)Vector3.Slerp(Custom.DegToVec(GetCurveLerp(0, 0.5f, 1f)), new Vector2(0f, 1f), 0.4f) * 0.4f;
				lastHeadDir = headDir;
				Vector2 vector = hoverPos;

				headVel -= Custom.DirVec(vector, head) * (Vector2.Distance(vector, head) - headDist) * 0.8f;
				head -= Custom.DirVec(vector, head) * (Vector2.Distance(vector, head) - headDist) * 0.8f;
				headDir = Custom.DirVec(head, vector);
				if (UnityEngine.Random.value < 1f / Mathf.Lerp(300f, 60f, alive))
				{
					Vector2 b = basePos + mainDir * armLength * 0.7f + Custom.RNV() * UnityEngine.Random.value * armLength * Mathf.Lerp(0.1f, 0.3f, alive);
					if (SharedPhysics.RayTraceTilesForTerrain(room, armGetToPos, b))
					{
						armGetToPos = b;
					}

					NewCurveLerp(0, curveLerps[0, 3] + Mathf.Lerp(-180f, 180f, UnityEngine.Random.value), Mathf.Lerp(1f, 2f, alive));
					NewCurveLerp(1, Mathf.Lerp(10f, 20f, Mathf.Pow(UnityEngine.Random.value, 0.75f)), Mathf.Lerp(0.4f, 0.8f, alive));
				}

				headDist = GetCurveLerp(1, 0.5f, 1f);
				if (token != null)
				{
					keepDistance = Custom.LerpAndTick(keepDistance, Mathf.Sin(1f * (float)Math.PI) * alive, 0.006f, 80f);
				}

				headDist = Mathf.Lerp(headDist, 50f, Mathf.Pow(keepDistance, 0.5f));
				Vector2 vector2 = Custom.DirVec(Custom.InverseKinematic(basePos, armPos, armLength * 0.65f, armLength * 0.35f, flip), armPos);
				for (int i = 0; i < coord.GetLength(0); i++)
				{
					float num = Mathf.InverseLerp(-1f, coord.GetLength(0), i);
					Vector2 vector3 = Custom.Bezier(armPos, armPos + vector2 * coordLength * 0.5f, head, head - headDir * coordLength * 0.5f, num);
					coord[i, 1] = coord[i, 0];
					coord[i, 0] += coord[i, 2];
					coord[i, 2] *= 0.8f;
					coord[i, 2] += (vector3 - coord[i, 0]) * Mathf.Lerp(0f, 0.25f, Mathf.Sin(num * (float)Math.PI));
					coord[i, 0] += (vector3 - coord[i, 0]) * Mathf.Lerp(0f, 0.25f, Mathf.Sin(num * (float)Math.PI));
					if (i > 2)
					{
						coord[i, 2] += Custom.DirVec(coord[i - 2, 0], coord[i, 0]);
						coord[i - 2, 2] -= Custom.DirVec(coord[i - 2, 0], coord[i, 0]);
					}

					if (i > 3)
					{
						coord[i, 2] += Custom.DirVec(coord[i - 3, 0], coord[i, 0]) * 0.5f;
						coord[i - 3, 2] -= Custom.DirVec(coord[i - 3, 0], coord[i, 0]) * 0.5f;
					}

					if (num < 0.5f)
					{
						coord[i, 2] += vector2 * Mathf.InverseLerp(0.5f, 0f, num) * Mathf.InverseLerp(5f, 0f, i);
					}
					else
					{
						coord[i, 2] -= headDir * Mathf.InverseLerp(0.5f, 1f, num);
					}
				}

				ConnectCoord();
				ConnectCoord();
				for (int j = 0; j < coord.GetLength(0); j++)
				{
					SharedPhysics.TerrainCollisionData cd = scratchTerrainCollisionData.Set(coord[j, 0], coord[j, 1], coord[j, 2], 2f, new IntVector2(0, 0), goThroughFloors: true);
					cd = SharedPhysics.HorizontalCollision(room, cd);
					cd = SharedPhysics.VerticalCollision(room, cd);
					coord[j, 0] = cd.pos;
					coord[j, 2] = cd.vel;
				}

				for (int k = 0; k < curveLerps.GetLength(0); k++)
				{
					curveLerps[k, 1] = curveLerps[k, 0];
					curveLerps[k, 0] = Mathf.Min(1f, curveLerps[k, 0] + curveLerps[k, 4]);
				}

				base.Update(eu);
			}

			private void NewCurveLerp(int curveLerp, float to, float speed)
			{
				if (!(curveLerps[curveLerp, 0] < 1f) && !(curveLerps[curveLerp, 1] < 1f))
				{
					curveLerps[curveLerp, 2] = curveLerps[curveLerp, 3];
					curveLerps[curveLerp, 3] = to;
					curveLerps[curveLerp, 4] = speed / Mathf.Abs(curveLerps[curveLerp, 2] - curveLerps[curveLerp, 3]);
					curveLerps[curveLerp, 0] = 0f;
					curveLerps[curveLerp, 1] = 0f;
				}
			}

			private float GetCurveLerp(int curveLerp, float sCurveK, float timeStacker)
			{
				return Mathf.Lerp(curveLerps[curveLerp, 2], curveLerps[curveLerp, 3], Custom.SCurve(Mathf.Lerp(curveLerps[curveLerp, 1], curveLerps[curveLerp, 0], timeStacker), sCurveK));
			}

			private void ConnectCoord()
			{
				coord[0, 2] -= Custom.DirVec(armPos, coord[0, 0]) * (Vector2.Distance(armPos, coord[0, 0]) - coordSeg);
				coord[0, 0] -= Custom.DirVec(armPos, coord[0, 0]) * (Vector2.Distance(armPos, coord[0, 0]) - coordSeg);
				for (int i = 1; i < coord.GetLength(0); i++)
				{
					if (!Custom.DistLess(coord[i - 1, 0], coord[i, 0], coordSeg))
					{
						Vector2 vector = Custom.DirVec(coord[i, 0], coord[i - 1, 0]) * (Vector2.Distance(coord[i - 1, 0], coord[i, 0]) - coordSeg);
						coord[i, 2] += vector * 0.5f;
						coord[i, 0] += vector * 0.5f;
						coord[i - 1, 2] -= vector * 0.5f;
						coord[i - 1, 0] -= vector * 0.5f;
					}
				}

				coord[coord.GetLength(0) - 1, 2] -= Custom.DirVec(head, coord[coord.GetLength(0) - 1, 0]) * (Vector2.Distance(head, coord[coord.GetLength(0) - 1, 0]) - coordSeg);
				coord[coord.GetLength(0) - 1, 0] -= Custom.DirVec(head, coord[coord.GetLength(0) - 1, 0]) * (Vector2.Distance(head, coord[coord.GetLength(0) - 1, 0]) - coordSeg);
			}

			public Vector2 EyePos(float timeStacker)
			{
				return Vector2.Lerp(lastHead, head, timeStacker) + (Vector2)Vector3.Slerp(lastHeadDir, headDir, timeStacker) * 3f;
			}

			public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				sLeaser.sprites = new FSprite[TotalSprites];
				sLeaser.sprites[BaseSprite] = new FSprite("Circle20");
				sLeaser.sprites[BaseSprite].scaleX = 0.5f;
				sLeaser.sprites[BaseSprite].scaleY = 0.7f;
				sLeaser.sprites[BaseSprite].rotation = Custom.VecToDeg(mainDir);
				sLeaser.sprites[Arm1Sprite] = new FSprite("pixel");
				sLeaser.sprites[Arm1Sprite].scaleX = 4f;
				sLeaser.sprites[Arm1Sprite].anchorY = 0f;
				sLeaser.sprites[Arm2Sprite] = new FSprite("pixel");
				sLeaser.sprites[Arm2Sprite].scaleX = 3f;
				sLeaser.sprites[Arm2Sprite].anchorY = 0f;
				sLeaser.sprites[Arm3Sprite] = new FSprite("pixel");
				sLeaser.sprites[Arm3Sprite].scaleX = 1.5f;
				sLeaser.sprites[Arm3Sprite].scaleY = armLength * 0.6f;
				sLeaser.sprites[Arm3Sprite].anchorY = 0f;
				sLeaser.sprites[Arm4Sprite] = new FSprite("pixel");
				sLeaser.sprites[Arm4Sprite].scaleX = 3f;
				sLeaser.sprites[Arm4Sprite].scaleY = 8f;
				sLeaser.sprites[Arm5Sprite] = new FSprite("pixel");
				sLeaser.sprites[Arm5Sprite].scaleX = 6f;
				sLeaser.sprites[Arm5Sprite].scaleY = 8f;
				sLeaser.sprites[ArmJointSprite] = new FSprite("JetFishEyeA");
				sLeaser.sprites[LampSprite] = new FSprite("tinyStar");
				sLeaser.sprites[SocketSprite] = new FSprite("pixel");
				sLeaser.sprites[SocketSprite].scaleX = 5f;
				sLeaser.sprites[SocketSprite].scaleY = 9f;
				if (token != null)
				{
					sLeaser.sprites[HeadSprite] = new FSprite("MiniSatellite");
					sLeaser.sprites[SataFlasher] = new FSprite("Futile_White");
					sLeaser.sprites[SataFlasher].shader = rCam.room.game.rainWorld.Shaders["FlatLight"];
					sLeaser.sprites[SataFlasher].scale = 0.8f;
					sLeaser.sprites[SataFlasher].isVisible = false;
				}
				else
				{
					sLeaser.sprites[HeadSprite] = new FSprite("pixel");
					sLeaser.sprites[HeadSprite].scaleX = 4f;
					sLeaser.sprites[HeadSprite].scaleY = 6f;
					sLeaser.sprites[SataFlasher] = new FSprite("pixel");
					sLeaser.sprites[SataFlasher].isVisible = false;
				}

				for (int i = 0; i < coord.GetLength(0); i++)
				{
					sLeaser.sprites[CoordSprite(i)] = new FSprite("pixel");
					sLeaser.sprites[CoordSprite(i)].scaleX = ((i % 2 == 0) ? 2f : 3f);
					sLeaser.sprites[CoordSprite(i)].scaleY = 5f;
				}

				AddToContainer(sLeaser, rCam, null);
			}

			public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				sLeaser.sprites[BaseSprite].x = basePos.x - camPos.x;
				sLeaser.sprites[BaseSprite].y = basePos.y - camPos.y;
				Vector2 vector = Vector2.Lerp(lastHead, head, timeStacker);
				Vector2 v = Vector3.Slerp(lastHeadDir, headDir, timeStacker);
				Vector2 vector2 = Vector2.Lerp(lastArmPos, armPos, timeStacker);
				Vector2 vector3 = Custom.InverseKinematic(basePos, vector2, armLength * 0.65f, armLength * 0.35f, flip);
				sLeaser.sprites[Arm1Sprite].x = basePos.x - camPos.x;
				sLeaser.sprites[Arm1Sprite].y = basePos.y - camPos.y;
				sLeaser.sprites[Arm1Sprite].scaleY = Vector2.Distance(basePos, vector3);
				sLeaser.sprites[Arm1Sprite].rotation = Custom.AimFromOneVectorToAnother(basePos, vector3);
				sLeaser.sprites[Arm2Sprite].x = vector3.x - camPos.x;
				sLeaser.sprites[Arm2Sprite].y = vector3.y - camPos.y;
				sLeaser.sprites[Arm2Sprite].scaleY = Vector2.Distance(vector3, vector2);
				sLeaser.sprites[Arm2Sprite].rotation = Custom.AimFromOneVectorToAnother(vector3, vector2);
				sLeaser.sprites[SocketSprite].x = vector2.x - camPos.x;
				sLeaser.sprites[SocketSprite].y = vector2.y - camPos.y;
				sLeaser.sprites[SocketSprite].rotation = Custom.VecToDeg(Vector3.Slerp(Custom.DirVec(vector3, vector2), Custom.DirVec(vector2, Vector2.Lerp(coord[0, 1], coord[0, 0], timeStacker)), 0.4f));
				Vector2 p = Vector2.Lerp(basePos, vector3, 0.3f);
				Vector2 p2 = Vector2.Lerp(vector3, vector2, 0.4f);
				sLeaser.sprites[Arm3Sprite].x = p.x - camPos.x;
				sLeaser.sprites[Arm3Sprite].y = p.y - camPos.y;
				sLeaser.sprites[Arm3Sprite].rotation = Custom.AimFromOneVectorToAnother(p, p2);
				sLeaser.sprites[Arm4Sprite].x = p2.x - camPos.x;
				sLeaser.sprites[Arm4Sprite].y = p2.y - camPos.y;
				sLeaser.sprites[Arm4Sprite].rotation = Custom.AimFromOneVectorToAnother(p, p2);
				p += Custom.DirVec(basePos, vector3) * (armLength * 0.1f + 2f);
				sLeaser.sprites[Arm5Sprite].x = p.x - camPos.x;
				sLeaser.sprites[Arm5Sprite].y = p.y - camPos.y;
				sLeaser.sprites[Arm5Sprite].rotation = Custom.AimFromOneVectorToAnother(basePos, vector3);
				sLeaser.sprites[LampSprite].x = p.x - camPos.x;
				sLeaser.sprites[LampSprite].y = p.y - camPos.y;
				sLeaser.sprites[LampSprite].color = Color.Lerp(lampOffCol, lampColor, Mathf.Lerp(lastLampPower, lampPower, timeStacker) * Mathf.Pow(UnityEngine.Random.value, 0.5f) * (0.5f + 0.5f * Mathf.Sin(Mathf.Lerp(lastSinCounter, sinCounter, timeStacker) / 6f)));
				sLeaser.sprites[ArmJointSprite].x = vector3.x - camPos.x;
				sLeaser.sprites[ArmJointSprite].y = vector3.y - camPos.y;
				sLeaser.sprites[HeadSprite].x = vector.x - camPos.x;
				sLeaser.sprites[HeadSprite].y = vector.y - camPos.y;
				if (forceSatellite && sLeaser.sprites[HeadSprite].element.name != "MiniSatellite")
				{
					sLeaser.sprites[HeadSprite].SetElementByName("MiniSatellite");
					sLeaser.sprites[HeadSprite].scaleX = 1f;
					sLeaser.sprites[HeadSprite].scaleY = 1f;
				}

				if (token != null || forceSatellite)
				{
					sLeaser.sprites[HeadSprite].rotation = Custom.VecToDeg(v) - 90f;
					if (sataFlasherLight >= 99)
					{
						sLeaser.sprites[SataFlasher].isVisible = !sLeaser.sprites[SataFlasher].isVisible;
						sataFlasherLight = 0;
					}

					sLeaser.sprites[SataFlasher].color = Color.Lerp(Color.white, lampOffCol, UnityEngine.Random.value * 0.1f);
					sLeaser.sprites[SataFlasher].alpha = 0.9f + UnityEngine.Random.value * 0.09f;
					sLeaser.sprites[SataFlasher].x = vector.x + v.x * 5f - camPos.x;
					sLeaser.sprites[SataFlasher].y = vector.y + v.y * 5f - camPos.y;
				}
				else
				{
					sLeaser.sprites[HeadSprite].rotation = Custom.VecToDeg(v);
					sLeaser.sprites[SataFlasher].isVisible = false;
				}

				Vector2 p3 = vector2;
				for (int i = 0; i < coord.GetLength(0); i++)
				{
					Vector2 vector4 = Vector2.Lerp(coord[i, 1], coord[i, 0], timeStacker);
					sLeaser.sprites[CoordSprite(i)].x = vector4.x - camPos.x;
					sLeaser.sprites[CoordSprite(i)].y = vector4.y - camPos.y;
					sLeaser.sprites[CoordSprite(i)].rotation = Custom.AimFromOneVectorToAnother(p3, vector4);
					p3 = vector4;
				}

				if (base.slatedForDeletetion || room != rCam.room)
				{
					sLeaser.CleanSpritesAndRemove();
				}
			}

			public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
			{
				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					sLeaser.sprites[i].color = palette.blackColor;
				}

				lampOffCol = Color.Lerp(palette.blackColor, new Color(1f, 1f, 1f), 0.15f);
			}

			public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
			{
				if (newContatiner == null)
				{
					newContatiner = rCam.ReturnFContainer("Midground");
				}

				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					sLeaser.sprites[i].RemoveFromContainer();
					if (ModManager.MSC && i == SataFlasher)
					{
						rCam.ReturnFContainer("ForegroundLights").AddChild(sLeaser.sprites[SataFlasher]);
					}
					else
					{
						newContatiner.AddChild(sLeaser.sprites[i]);
					}
				}
			}
		}

		public Vector2 hoverPos;

		public Vector2 pos;

		public Vector2 lastPos;

		public Vector2 vel;

		public float sinCounter;

		public float sinCounter2;

		public Vector2[] trail;

		public Vector2[,] lines;

		public bool underWaterMode;

		public PlacedObject placedObj;

		public TokenStalk stalk;

		public bool locked;

		private int lockdownCounter;

		public int LightSprite => 0;

		public int MainSprite => 1;

		public int TrailSprite => 2;

		public int TotalSprites => 3;

		public int LineSprite(int line)
		{
			return 3 + line;
		}

		public SporeToken(Room room, PlacedObject placedObj)
		{
			this.placedObj = placedObj;
			base.room = room;
			underWaterMode = room.GetTilePosition(placedObj.pos).y < room.defaultWaterLevel;
			stalk = new TokenStalk(room, placedObj.pos, placedObj.pos + (placedObj.data as PlacedObject.ResizableObjectData).handlePos, this);
			room.AddObject(stalk);
			pos = placedObj.pos;
			hoverPos = pos;
			lastPos = pos;
			lines = new Vector2[4, 4];
			for (int i = 0; i < lines.GetLength(0); i++)
			{
				lines[i, 0] = pos;
				lines[i, 1] = pos;
			}

			lines[0, 2] = new Vector2(-7f, 0f);
			lines[1, 2] = new Vector2(0f, 11f);
			lines[2, 2] = new Vector2(7f, 0f);
			lines[3, 2] = new Vector2(0f, -11f);
			trail = new Vector2[5];
			for (int j = 0; j < trail.Length; j++)
			{
				trail[j] = pos;
			}
		}

		public override void Update(bool eu)
		{
			sinCounter += UnityEngine.Random.value;
			sinCounter2 += (1f + Mathf.Lerp(-10f, 10f, UnityEngine.Random.value));
			float f = Mathf.Sin(sinCounter2 / 20f);
			f = Mathf.Pow(Mathf.Abs(f), 0.5f) * Mathf.Sign(f);
			lastPos = pos;
			for (int i = 0; i < lines.GetLength(0); i++)
			{
				lines[i, 1] = lines[i, 0];
			}

			for (int num = trail.Length - 1; num >= 1; num--)
			{
				trail[num] = trail[num - 1];
			}

			trail[0] = lastPos;
			pos += vel;
			for (int j = 0; j < lines.GetLength(0); j++)
			{
				if (stalk != null)
				{
					lines[j, 0] += stalk.head - stalk.lastHead;
				}

				if (Mathf.Pow(UnityEngine.Random.value, 0.1f * 5f) > lines[j, 3].x)
				{
					lines[j, 0] = Vector2.Lerp(lines[j, 0], pos + new Vector2(lines[j, 2].x * f, lines[j, 2].y), Mathf.Pow(UnityEngine.Random.value, 1f + lines[j, 3].x * 17f));
				}

				if (UnityEngine.Random.value < Mathf.Pow(lines[j, 3].x, 0.2f) && UnityEngine.Random.value < Mathf.Pow(0.5f, 0.8f - 0.4f * lines[j, 3].x))
				{
					lines[j, 0] += Custom.RNV() * 17f * lines[j, 3].x * 0.5f;
					lines[j, 3].y = Mathf.Max(lines[j, 3].y, 1f);
				}

				lines[j, 3].x = Custom.LerpAndTick(lines[j, 3].x, lines[j, 3].y, 0.01f, 1f / 30f);
				lines[j, 3].y = Mathf.Max(0f, lines[j, 3].y - 1f / 70f);
				if (UnityEngine.Random.value < 1f / Mathf.Lerp(210f, 20f, 0.5f))
				{
					lines[j, 3].y = Mathf.Max(0.5f, UnityEngine.Random.value);
				}
			}

			vel *= 0.995f;
			vel += Vector2.ClampMagnitude(hoverPos + new Vector2(0f, Mathf.Sin(sinCounter / 15f) * 7f) - pos, 15f) / 81f;
			vel += Custom.RNV() * UnityEngine.Random.value * UnityEngine.Random.value * Mathf.Lerp(0.06f, 0.4f, 0.5f);
			pos += Custom.RNV() * Mathf.Pow(UnityEngine.Random.value, 7f - 6f) * Mathf.Lerp(0.06f, 1.2f, 0.5f);
			base.Update(eu);
		}

		public Color GoldCol(float g)
		{
			return Color.Lerp(new Color(0f, 0f, 0.53f), new Color(1f, 1f, 1f), Mathf.Pow(Mathf.InverseLerp(0.5f, 1f, g), 0.5f));
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			AddToContainer(sLeaser, rCam, null);
		}

		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (base.slatedForDeletetion || room != rCam.room)
			{
				sLeaser.CleanSpritesAndRemove();
			}
		}

		public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) { }

		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			if (newContatiner == null)
			{
				newContatiner = rCam.ReturnFContainer("Water");
			}

			for (int i = 0; i < sLeaser.sprites.Length; i++)
			{
				sLeaser.sprites[i].RemoveFromContainer();
			}

			for (int l = 0; l < 4; l++)
			{
				rCam.ReturnFContainer("GrabShaders").AddChild(sLeaser.sprites[LineSprite(l)]);
			}
		}
	}
}