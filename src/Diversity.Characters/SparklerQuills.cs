using RWCustom;
using System.Reflection;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class SparklerQuills // Keep in mind that this thing has its space inverted: x is y and y is x. So when writing the y for it, you're moving the x
	{
		private class QuillSegment
		{
			public Vector2 pos;
			public Vector2 lastPos;
			public Vector2 vel;
			public float rad;

			public QuillSegment(Vector2 startPos)
			{
				pos = startPos;
				lastPos = startPos;
				vel = Vector2.zero;
				rad = 1f;
			}
		}

		private readonly PlayerGraphics pGraphics;
		private readonly int firstSprite;

		private Vector2[][,] quills;
		private int quillCount = 12;
		private int segmentsPerQuill = 15;

		private float[] quillLengths;
		private float[] quillThickness;
		private float[] quillBaseAngles;
		private bool[] quillOnRightSide;
		private float[] quillHeightOffsets;
		private float[] quillVerticalPosition;
		private float[] quillBendMultiplier;
		private float[] quillLengthMultiplier;
		private float[] quillSagAmount;
		private float[] quillSagSpeed;
		private float[] quillSagTarget;
		private float lastPlayerSpeed = 0f;
		private float stopTime = 0f;

		private Vector2[] quillDrift;
		private float[] quillDriftSpeed;
		private float[] quillDriftTimer;
		private Vector2 windForce;
		private float windIntensity;
		private float windTime;
		private static bool? hasRegionKitWind = null;
		private static bool? hasWatcherWind = null;

		private float[] sideVisibility = new float[2] { 1f, 1f };

		private float threatIntensity = 0f;
		private float threatShakeTimer = 0f;
		private bool isNearWall = false;
		private int wallDirection = 0; // -1 = слева, 1 = справа
		private Vector2[] wallAttachPoints;

		public int SpriteCount => quillCount * segmentsPerQuill;
		public int StartIndex => firstSprite;
		private int QuillSprite(int quill, int segment) => firstSprite + quill * segmentsPerQuill + segment;

		public SparklerQuills(PlayerGraphics pg, int firstSprite)
		{
			this.pGraphics = pg;
			this.firstSprite = firstSprite;

			Random.State originalState = Random.state;
			Random.InitState(pGraphics.owner.abstractPhysicalObject.ID.RandomSeed);

			quills = new Vector2[quillCount][,];
			quillLengths = new float[quillCount];
			quillThickness = new float[quillCount];
			quillBaseAngles = new float[quillCount];
			quillOnRightSide = new bool[quillCount];
			quillHeightOffsets = new float[quillCount];
			quillVerticalPosition = new float[quillCount];
			quillBendMultiplier = new float[quillCount];
			quillLengthMultiplier = new float[quillCount];
			quillDrift = new Vector2[quillCount];
			quillDriftSpeed = new float[quillCount];
			quillDriftTimer = new float[quillCount];
			wallAttachPoints = new Vector2[quillCount];
			quillSagAmount = new float[quillCount];
			quillSagSpeed = new float[quillCount];
			quillSagTarget = new float[quillCount];

			int quillsPerSide = quillCount / 2;

			for (int i = 0; i < quillCount; i++)
			{
				bool isRightSide = i < quillsPerSide;
				int sideIndex = isRightSide ? i : i - quillsPerSide;
				float sideProgress = sideIndex / (float)(quillsPerSide - 1);

				quillOnRightSide[i] = isRightSide;
				quillLengths[i] = Random.Range(25f, 35f);
				quillThickness[i] = Mathf.Lerp(0.9f, 1.3f, Random.value);
				quillHeightOffsets[i] = Random.Range(5f, 18f);
				quillVerticalPosition[i] = Random.Range(0f, 1f);

				float verticalFactor = quillVerticalPosition[i]; // 0 = верх, 1 = низ
				quillBendMultiplier[i] = Mathf.Lerp(1f, 2.5f, verticalFactor);
				quillLengthMultiplier[i] = Mathf.Lerp(1f, 0.7f, verticalFactor);

				quillDrift[i] = Custom.RNV();
				quillDriftSpeed[i] = Random.Range(0.5f, 2f);
				quillDriftTimer[i] = Random.Range(0f, 100f);

				if (isRightSide) quillBaseAngles[i] = Mathf.Lerp(60f, 80f, sideProgress);
				else quillBaseAngles[i] = Mathf.Lerp(120f, 100f, sideProgress);

				quillBaseAngles[i] += Random.Range(-5f, 5f);

				quills[i] = new Vector2[segmentsPerQuill, 4];
				Vector2 basePos = GetQuillBasePosition(i, 1f);

				quillSagAmount[i] = 0f;
				quillSagSpeed[i] = 0f;
				quillSagTarget[i] = 0f;

				for (int j = 0; j < segmentsPerQuill; j++)
				{
					quills[i][j, 0] = basePos;
					quills[i][j, 1] = basePos;
					quills[i][j, 2] = Vector2.zero;
					quills[i][j, 3] = new Vector2(i, j);
				}
			}

			Random.state = originalState;
		}

		private Vector2 GetQuillBasePosition(int quillIndex, float timeStacker)
		{
			Player player = pGraphics.owner as Player;
			if (player == null) return pGraphics.owner.bodyChunks[1].pos;

			Vector2 bodyPos = Vector2.Lerp(player.bodyChunks[1].lastPos, player.bodyChunks[1].pos, timeStacker);
			Vector2 headPos = Vector2.Lerp(player.bodyChunks[0].lastPos, player.bodyChunks[0].pos, timeStacker);
			Vector2 lookDir = Custom.DirVec(bodyPos, headPos);
			float lookAngle = Custom.VecToDeg(lookDir);

			Vector2 rotatedOffset = Custom.RotateAroundOrigo(new Vector2(quillHeightOffsets[quillIndex], 0f), lookAngle - 90f);

			return bodyPos + rotatedOffset;
		}
		private Vector2 QuillDirection(int quillIdx, float timeStacker)
		{
			Player player = pGraphics.owner as Player;
			if (player == null) return new Vector2(0f, 1f);

			Vector2 bodyPos = Vector2.Lerp(player.bodyChunks[1].lastPos, player.bodyChunks[1].pos, timeStacker);
			Vector2 headPos = Vector2.Lerp(player.bodyChunks[0].lastPos, player.bodyChunks[0].pos, timeStacker);

			Vector2 lookDir = Custom.DirVec(bodyPos, headPos);
			float lookAngle = Custom.VecToDeg(lookDir);

			float baseAngle = quillBaseAngles[quillIdx];
			float poseInfluence = GetPoseInfluence();
			float adjustedAngle = baseAngle;

			if (poseInfluence > 0.1f)
			{
				if (quillOnRightSide[quillIdx]) adjustedAngle = Mathf.Lerp(baseAngle, 180f, poseInfluence);
				else adjustedAngle = Mathf.Lerp(baseAngle, 0f, poseInfluence);
			}

			float bendInfluence = quillBendMultiplier[quillIdx] * 0.2f;
			if (quillOnRightSide[quillIdx]) adjustedAngle += bendInfluence;
			else adjustedAngle -= bendInfluence;

			float finalAngle = adjustedAngle + lookAngle - 90f;
			return Custom.DegToVec(finalAngle);
		}

		private float GetBodyTiltAngle()
		{
			Player player = pGraphics.owner as Player;
			if (player == null) return 0f;

			Vector2 upVector = new Vector2(0f, 1f);
			Vector2 bodyPos = player.bodyChunks[1].pos;
			Vector2 headPos = player.bodyChunks[0].pos;
			Vector2 bodyDirection = Custom.DirVec(bodyPos, headPos);

			float angle = Vector2.Angle(bodyDirection, upVector);
			return angle;
		}
		private float GetPoseInfluence()
		{
			Player player = pGraphics.owner as Player;
			if (player == null) return 0f;

			float bodyTilt = GetBodyTiltAngle();
			float angleInfluence = Mathf.InverseLerp(30f, 80f, bodyTilt); // 30° - начало наклона, 80° - полный наклон

			float crawlInfluence = 0f;
			if (HelpingHand.HelperMethods.IsCrawling(player)) crawlInfluence = 1f;

			float speed = player.bodyChunks[1].vel.magnitude;
			float speedInfluence = Mathf.InverseLerp(2f, 8f, speed) * 0.5f;

			float totalInfluence = Mathf.Max(angleInfluence, crawlInfluence);
			totalInfluence = Mathf.Clamp01(totalInfluence + speedInfluence);

			return totalInfluence;
		}
		private void UpdateSideVisibility(Player player)
		{
			if (player == null || pGraphics == null) return;

			Vector2 lookDir = pGraphics.lookDirection;
			float headAngle = Custom.VecToDeg(lookDir);
			float normalizedHeadAngle = Mathf.DeltaAngle(headAngle, 90f);
			float headTurnIntensity = Mathf.Clamp01(Mathf.Abs(normalizedHeadAngle) / 90f);
			float bodyTilt = GetBodyTiltAngle();
			float bodyLean = Mathf.InverseLerp(20f, 70f, bodyTilt); // 20° - начало, 70° - полный наклон

			sideVisibility[0] = 1f; // Левая сторона
			sideVisibility[1] = 1f; // Правая сторона

			if (normalizedHeadAngle > 10f) // Голова вправо
			{
				sideVisibility[0] = Mathf.Lerp(1f, 1.2f, headTurnIntensity);
				sideVisibility[1] = Mathf.Lerp(1f, 0.3f, headTurnIntensity);
			}
			else if (normalizedHeadAngle < -10f) // Голова влево
			{
				sideVisibility[1] = Mathf.Lerp(1f, 1.2f, headTurnIntensity);
				sideVisibility[0] = Mathf.Lerp(1f, 0.3f, headTurnIntensity);
			}

			if (bodyLean > 0.1f)
			{
				float bodyHideFactor = Mathf.Lerp(0f, 0.5f, bodyLean);
				sideVisibility[0] *= (1f - bodyHideFactor * 0.5f);
				sideVisibility[1] *= (1f - bodyHideFactor * 0.5f);
			}

			bool isCrawling = GetPoseInfluence() > 0.5f;
			if (isCrawling)
			{
				if (normalizedHeadAngle > 10f) sideVisibility[1] *= 0.4f;
				else if (normalizedHeadAngle < -10f) sideVisibility[0] *= 0.4f;

				float crawlHideFactor = 0.6f;
				sideVisibility[0] *= crawlHideFactor;
				sideVisibility[1] *= crawlHideFactor;
			}

			sideVisibility[0] = Mathf.Clamp(sideVisibility[0], 0.1f, 1.2f);
			sideVisibility[1] = Mathf.Clamp(sideVisibility[1], 0.1f, 1.2f);
		}
		private void UpdateQuillSag(Player player)
		{
			if (player == null) return;

			float currentSpeed = player.bodyChunks[1].vel.magnitude;
			float targetSag = Mathf.Lerp(0.8f, 0f, Mathf.Clamp01(currentSpeed / 8f));
			if (lastPlayerSpeed > 5f && currentSpeed < 1f) stopTime = Time.time;

			if (player.exhausted || player.lungsExhausted || player.gourmandExhausted) targetSag = Mathf.Max(targetSag, 0.6f);
			if (player.Wounded || player.Malnourished) targetSag = Mathf.Max(targetSag, 0.7f);
			if (player.saintWeakness > 0) targetSag = Mathf.Max(targetSag, 0.5f + player.saintWeakness / 40f);
			if (player.mushroomEffect > 0f) targetSag = Mathf.Max(targetSag, 0.4f + player.mushroomEffect * 0.3f);

			for (int i = 0; i < quillCount; i++)
			{
				float individualFactor = 0.5f + (i % 3) * 0.25f;
				float individualTarget = targetSag * individualFactor;

				quillSagTarget[i] = individualTarget;
				quillSagSpeed[i] = Mathf.Lerp(quillSagSpeed[i], (individualTarget - quillSagAmount[i]) * 0.1f, 0.2f);
				quillSagAmount[i] += quillSagSpeed[i];
				quillSagAmount[i] = Mathf.Clamp01(quillSagAmount[i]);
			}

			lastPlayerSpeed = currentSpeed;
		}
		private void AddStopSwing(Player player, int quillIndex, int segmentIndex, float sagIntensity)
		{
			if (player == null) return;

			float currentSpeed = player.bodyChunks[1].vel.magnitude;

			if (lastPlayerSpeed > 5f && currentSpeed < 1f && sagIntensity > 0.5f)
			{
				float swingStrength = Mathf.Lerp(0f, 2f, (lastPlayerSpeed - 5f) / 5f) * sagIntensity;
				float swingPhase = Time.time * 5f + quillIndex;
				float swing = Mathf.Sin(swingPhase) * swingStrength * Mathf.Exp(-(Time.time - stopTime) * 3f);

				quills[quillIndex][segmentIndex, 2] += new Vector2(swing, swing * 0.5f);
			}
		}

		private void CheckIfGrabbed(Player player)
		{
			if (player == null) return;

			var cat = player.GetCat();
			if (cat == null) return;

			cat.isGrabbed = false;
			cat.grabbingCreature = null;

			if (player.grabbedBy.Count > 0)
			{
				cat.isGrabbed = true;
				cat.grabbingCreature = player.grabbedBy[0].grabber;
			}

			if (!cat.isGrabbed)
			{
				foreach (var absCreature in player.room.abstractRoom.creatures)
				{
					if (absCreature?.realizedCreature is Creature creature && creature.grasps != null)
					{
						foreach (var grasp in creature.grasps)
						{
							if (grasp?.grabbed == player)
							{
								cat.isGrabbed = true;
								cat.grabbingCreature = creature;
								break;
							}
						}
					}
					if (cat.isGrabbed) break;
				}
			}

			if (cat.isGrabbed && cat.stunCooldown <= 0f) cat.struggleTimer += Time.deltaTime * 2f;
			else cat.struggleTimer = 0f;
		}
		private void Struggle(Player player, int quillIndex, int segmentIndex, Vector2 segmentPos, Vector2 segmentVel)
		{
			var cat = player.GetCat();
			if (cat == null) return;

			if (!cat.isGrabbed || cat.grabbingCreature == null || cat.stunCooldown > 0f) return;

			float struggleIntensity = Mathf.Lerp(0.5f, 1.5f, Mathf.Sin(cat.struggleTimer * 10f + quillIndex) * 0.5f + 0.5f);
			float segmentFactor = segmentIndex / (float)(segmentsPerQuill - 1);

			Vector2 struggleForce = new Vector2(
				Mathf.Sin(cat.struggleTimer * 15f + quillIndex * 3f + segmentIndex) * 2f,
				Mathf.Cos(cat.struggleTimer * 12f + quillIndex * 5f + segmentIndex) * 2f) * struggleIntensity * Mathf.Lerp(0.3f, 1f, segmentFactor);

			quills[quillIndex][segmentIndex, 2] += struggleForce;

			if (segmentIndex > segmentsPerQuill * 0.5f && Random.value < 0.1f)
			{
				float distanceToGrabber = Vector2.Distance(segmentPos, cat.grabbingCreature.mainBodyChunk.pos);

				if (distanceToGrabber < 40f && segmentVel.magnitude > 2f)
				{
					if (Random.value < 0.2f)
					{
						cat.grabbingCreature.Stun(40);

						for (int g = player.grabbedBy.Count - 1; g >= 0; g--)
						{
							if (player.grabbedBy[g].grabber == cat.grabbingCreature)
							{
								player.grabbedBy[g].Release();
								break;
							}
						}

						if (Random.value < 0.3f)
						{
							cat.grabbingCreature.Violence(player.mainBodyChunk, new Vector2?(segmentVel.normalized * 2f), player.mainBodyChunk, null, Creature.DamageType.Stab, 0.1f, 0f);
						}

						cat.stunCooldown = 80f;
						Plugin.Logger?.LogDebug($"[SparklerQuills] Stunned {cat.grabbingCreature} with quill!");
					}
				}
			}
		}

		private void CheckWallProximity(Player player)
		{
			if (player == null || player.room == null) return;

			isNearWall = false;
			wallDirection = 0;

			if (player.bodyChunks[0].ContactPoint.x != 0)
			{
				isNearWall = true;
				wallDirection = player.bodyChunks[0].ContactPoint.x; // -1 слева, 1 справа
				return;
			}

			Vector2[] checkOffsets = new Vector2[]
			{
				new Vector2(20f, 0f),   // прямо справа
				new Vector2(-20f, 0f),  // прямо слева
				new Vector2(20f, 10f),  // справа вверх
				new Vector2(-20f, 10f), // слева вверх
				new Vector2(20f, -10f), // справа вниз
				new Vector2(-20f, -10f) // слева вниз
			};

			foreach (var offset in checkOffsets)
			{
				Vector2 checkPos = player.bodyChunks[1].pos + offset;
				IntVector2 tilePos = player.room.GetTilePosition(checkPos);

				if (player.room.GetTile(tilePos).Solid)
				{
					isNearWall = true;
					wallDirection = (int)Mathf.Sign(offset.x);
					break;
				}
			}
		}
		private void ApplyWallAttraction(Player player, int quillIndex, int segmentIndex, ref Vector2 targetPos)
		{
			if (!isNearWall || wallDirection == 0) return;

			float segmentProgress = segmentIndex / (float)(segmentsPerQuill - 1);
			if (segmentProgress < 0.5f) return;

			bool isRightWall = wallDirection > 0;
			float sideMatch = (quillOnRightSide[quillIndex] == isRightWall) ? 1f : 0.3f;

			Vector2 bodyPos = player.bodyChunks[1].pos;
			IntVector2 tilePos = player.room.GetTilePosition(bodyPos);
			Vector2 wallPos;

			if (isRightWall)
			{
				tilePos.x += 2;
				wallPos = player.room.MiddleOfTile(tilePos);
				wallPos.x -= 10f;
			}
			else
			{
				tilePos.x -= 2;
				wallPos = player.room.MiddleOfTile(tilePos);
				wallPos.x += 10f;
			}

			wallPos.y = player.bodyChunks[1].pos.y + Mathf.Lerp(10f, 30f, quillVerticalPosition[quillIndex]) + segmentProgress * 20f;

			if (segmentIndex == segmentsPerQuill - 1) wallAttachPoints[quillIndex] = wallPos;

			float attractionStrength = Mathf.Lerp(0.1f, 0.3f, segmentProgress) * sideMatch;
			IntVector2 checkTilePos = player.room.GetTilePosition(targetPos);
			if (player.room.GetTile(checkTilePos).Solid)
			{
				if (isRightWall) targetPos.x -= 15f;
				else targetPos.x += 15f;
			}

			Vector2 toWall = wallPos - targetPos;
			targetPos += toWall * attractionStrength;
		}

		public void Update()
		{
			if (pGraphics.owner == null || !(pGraphics.owner is Player player) || player.room == null) return;

			var cat = player.GetCat();
			if (cat == null) return;

			CheckWallProximity(player);
			CheckIfGrabbed(player);
			UpdateThreatResponse(player);
			UpdateSideVisibility(player);
			UpdateWindForce(player);
			UpdateQuillSag(player);

			float poseInfluence = GetPoseInfluence();
			bool isCrawling = poseInfluence > 0.5f;
			float gravityStrength = player.room.gravity;

			for (int i = 0; i < quillCount; i++)
			{
				if (quills[i] == null) continue;

				UpdateQuillDrift(player, i, gravityStrength);

				float sideVis = quillOnRightSide[i] ? sideVisibility[1] : sideVisibility[0];
				float physicsMultiplier = Mathf.Lerp(0.3f, 1f, sideVis);
				Vector2 baseDir = QuillDirection(i, 1f);
				Vector2 basePos = GetQuillBasePosition(i, 1f);

				float floatiness = Mathf.InverseLerp(0.8f, 0.2f, gravityStrength);
				if (floatiness > 0.1f && !isNearWall)
				{
					Vector2 driftDir = quillDrift[i];

					float verticalFactor = quillVerticalPosition[i];
					float driftInfluence = floatiness * Mathf.Lerp(0.3f, 1f, verticalFactor);

					baseDir = Vector2.Lerp(baseDir, driftDir, driftInfluence * 0.3f).normalized;
				}

				float quillLength = quillLengths[i] * quillLengthMultiplier[i];
				if (!isCrawling) quillLength *= 1.5f;

				for (int j = 0; j < segmentsPerQuill; j++)
				{
					quills[i][j, 1] = quills[i][j, 0];
					quills[i][j, 0] += quills[i][j, 2];

					if (isCrawling)
					{
						quills[i][j, 2].x -= 1.2f * (quillOnRightSide[i] ? -1f : 1f) * physicsMultiplier * gravityStrength;
						quills[i][j, 2].y -= 0.5f * physicsMultiplier * gravityStrength;
					}
					else quills[i][j, 2].x -= 0.35f * physicsMultiplier * gravityStrength;

					if (floatiness > 0.3f && Random.value < 0.1f * floatiness && !isNearWall)
					{
						float segmentProgress = j / (float)(segmentsPerQuill - 1);
						float waveForce = floatiness * 0.5f * Mathf.Lerp(0.3f, 1f, segmentProgress);
						Vector2 waveDir = new Vector2(Mathf.Sin(Time.time * 2f + i + j) * 0.5f, Mathf.Cos(Time.time * 1.5f + i * 2 + j) * 0.5f).normalized;

						quills[i][j, 2] += waveDir * waveForce;
					}
					if (threatIntensity > 0.05f)
					{
						float shakeAmount = threatIntensity * 0.5f * Mathf.Lerp(0.3f, 1f, j / (float)(segmentsPerQuill - 1));
						Vector2 shake = new Vector2(Mathf.Sin(threatShakeTimer * 2f + i * 5f + j) * shakeAmount, Mathf.Cos(threatShakeTimer * 2.3f + i * 3f + j) * shakeAmount);
						quills[i][j, 2] += shake;
					}
					quills[i][j, 2] *= 0.98f;

					if (cat.isGrabbed && cat.stunCooldown <= 0f) Struggle(player, i, j, quills[i][j, 0], quills[i][j, 2]);

					float windEffect = windIntensity * 0.8f;
					quills[i][j, 2] += windForce * (0.01f + 0.04f * windEffect) * Mathf.Lerp(0.3f, 1f, j / (float)(segmentsPerQuill - 1)) * physicsMultiplier * gravityStrength;

					if (j == 0)
					{
						quills[i][j, 0] = basePos;
						quills[i][j, 2] = Vector2.zero;
					}
					else
					{
						Vector2 toPrev = quills[i][j - 1, 0] - quills[i][j, 0];
						float desiredDist = quillLength / (segmentsPerQuill - 1);

						if (toPrev.magnitude > 0f)
						{
							// Must be less than 2 but bigger than 1
							float stretchiness = Mathf.Lerp(1.8f, 1.5f, quillVerticalPosition[i]);
							//stretchiness *= Mathf.Lerp(1f, 0.7f, floatiness); // Suspicios, might delete later

							Vector2 correction = toPrev.normalized * (toPrev.magnitude - desiredDist) * stretchiness;
							quills[i][j, 0] += correction * 0.5f;
							quills[i][j, 2] += correction * 0.5f;
						} // Elasticity settings (NEVER CHANGE WITH PHYSICS PARAMETERS)

						float sagIntensity = quillSagAmount[i];
						AddStopSwing(player, i, j, sagIntensity);

						float segmentProgress = j / (float)(segmentsPerQuill - 1);
						Vector2 targetPos = basePos + baseDir * quillLength * segmentProgress;

						if (isNearWall) ApplyWallAttraction(player, i, j, ref targetPos);

						float sagAmount = Mathf.Sin(segmentProgress * Mathf.PI) * (isCrawling ? 12f : 5f) * quillBendMultiplier[i] * physicsMultiplier/* * Mathf.Lerp(1f, 0.3f, floatiness)*/; // Suspicios, might delete later
						Vector2 sagVector;

						if (isCrawling) sagVector = new Vector2(sagAmount * 0.5f * (quillOnRightSide[i] ? -1f : 1f), sagAmount * 0.3f);
						else sagVector = new Vector2(0f, sagAmount);

						targetPos += sagVector;
						Vector2 toTarget = targetPos - quills[i][j, 0];

						float currentSpeed = player.bodyChunks[1].vel.magnitude;
						float speedFactor = Mathf.InverseLerp(3f, 0f, currentSpeed); // 1 при скорости 0, 0 при скорости 3+
						float baseStrength = isCrawling ? Mathf.Lerp(0.3f, 0.12f, quillVerticalPosition[i]) : Mathf.Lerp(0.12f, 0.08f, quillVerticalPosition[i]);
						float targetStrength = baseStrength * (1f + speedFactor * 15.5f);
						/*targetStrength *= Mathf.Lerp(1f, 0.6f, floatiness);*/ // Suspicios, might delete later
						if (isNearWall) targetStrength *= 1.5f;
						quills[i][j, 2] += toTarget * targetStrength * physicsMultiplier;

						if (j == 1)
						{
							float speedInfluence = (isCrawling ? 0f : 0.005f) * physicsMultiplier;
							quills[i][j, 2] += isCrawling ? Vector2.zero : player.bodyChunks[1].vel * speedInfluence;
						}

						if (player.room != null && j > segmentsPerQuill * 0.7f) ApplyTerrainCollision(i, j, player);
					}

					if (quills[i][j, 2].magnitude > 0.8f) quills[i][j, 2] = quills[i][j, 2].normalized * 0.8f;
				}
			}
		}

		private bool ShouldCollideWithFloor(Vector2 segmentPos, Vector2 lastPos, Player player)
		{
			if (player == null || player.room == null) return true;

			IntVector2 tilePos = player.room.GetTilePosition(segmentPos);

			if (player.room.GetTile(tilePos).Terrain == Room.Tile.TerrainType.Floor)
			{
				float tileY = player.room.MiddleOfTile(tilePos).y;
				Vector2 bodyPos = player.bodyChunks[1].pos;

				if (bodyPos.y < tileY) return false;

				IntVector2 lastTilePos = player.room.GetTilePosition(lastPos);
				if (lastTilePos.y > tilePos.y) return false;
			}

			return true;
		}
		private void ApplyTerrainCollision(int quillIndex, int segmentIndex, Player player)
		{
			if (player.room == null || segmentIndex <= segmentsPerQuill * 0.7f) return;

			Vector2 segmentPos = quills[quillIndex][segmentIndex, 0];
			Vector2 lastPos = quills[quillIndex][segmentIndex, 1];
			Vector2 segmentVel = quills[quillIndex][segmentIndex, 2];

			if (!ShouldCollideWithFloor(segmentPos, lastPos, player)) return;

			SharedPhysics.TerrainCollisionData scratchTerrainCollisionData = new SharedPhysics.TerrainCollisionData();
			SharedPhysics.TerrainCollisionData cd = scratchTerrainCollisionData.Set(segmentPos, lastPos, segmentVel, 0.4f, new IntVector2(0, 0), false);

			cd = SharedPhysics.HorizontalCollision(player.room, cd);

			IntVector2 tilePos = player.room.GetTilePosition(cd.pos);
			Room.Tile tile = player.room.GetTile(tilePos);

			if (tile.Terrain == Room.Tile.TerrainType.Floor)
			{
				float tileY = player.room.MiddleOfTile(tilePos).y;
				if (player.bodyChunks[1].pos.y < tileY) { }
				else cd = SharedPhysics.VerticalCollision(player.room, cd);
			}
			else cd = SharedPhysics.VerticalCollision(player.room, cd);

			quills[quillIndex][segmentIndex, 0] = cd.pos;
			quills[quillIndex][segmentIndex, 2] = cd.vel;
		}
		private void UpdateWindForce(Player player)
		{
			if (player.room == null) return;

			windForce = Vector2.zero;
			windIntensity = 0f;

			if (hasRegionKitWind == null) hasRegionKitWind = HelpingHand.HelperMethods.IsModAvailable("RegionKit");
			if (hasWatcherWind == null) hasWatcherWind = HelpingHand.HelperMethods.IsModAvailable("Watcher");

			windTime += 0.05f;

			if (hasRegionKitWind == true)
			{
				try
				{
					foreach (var obj in player.room.updateList)
					{
						if (obj.GetType().FullName?.Contains("RegionKit.WindSystem+Wind") == true)
						{
							var dataField = obj.GetType().GetField("Data", BindingFlags.NonPublic | BindingFlags.Instance);
							if (dataField != null)
							{
								var data = dataField.GetValue(obj);
								var velocityField = data.GetType().GetField("velocity");
								var vertGroupField = data.GetType().GetField("vertGroup");

								if (velocityField != null && vertGroupField != null)
								{
									float velocity = (float)velocityField.GetValue(data);
									byte vertGroup = (byte)vertGroupField.GetValue(data);

									var posField = obj.GetType().GetField("_placedObj", BindingFlags.NonPublic | BindingFlags.Instance);
									if (posField != null)
									{
										var placedObj = posField.GetValue(obj);
										if (placedObj != null)
										{
											var posProp = placedObj.GetType().GetProperty("pos");
											if (posProp != null)
											{
												Vector2 windPos = (Vector2)posProp.GetValue(placedObj);

												if (Vector2.Distance(player.mainBodyChunk.pos, windPos) < 400f)
												{
													windIntensity = Mathf.Abs(velocity);
													if (vertGroup == 0) windForce.x = velocity * 40f;
													else windForce.y = velocity * 40f;
													break;
												}
											}
										}
									}
								}
							}
						}
					}
				}
				catch { }
			}

			if (hasWatcherWind == true && windIntensity < 0.1f)
			{
				try
				{
					foreach (var obj in player.room.updateList)
					{
						if (obj.GetType() == typeof(WindRect) || obj.GetType().FullName?.Contains("WindRect") == true)
						{
							var placedObjField = obj.GetType().GetField("placedObj", BindingFlags.Public | BindingFlags.Instance);
							if (placedObjField != null)
							{
								var placedObj = placedObjField.GetValue(obj);
								var dataProperty = placedObj.GetType().GetProperty("data");
								if (dataProperty != null)
								{
									var data = dataProperty.GetValue(placedObj);
									if (data != null && data.GetType().FullName?.Contains("WindData") == true)
									{
										var velocityField = data.GetType().GetField("velocity");
										if (velocityField != null)
										{
											float velocity = (float)velocityField.GetValue(data);
											windIntensity = Mathf.Abs(velocity);
											windForce.x = velocity * 40f;
											break;
										}
									}
								}
							}
						}
					}
				}
				catch { }
			}

			if (windIntensity < 0.1f)
			{
				windIntensity = 0.05f;
				windForce = new Vector2(Mathf.Sin(windTime * 0.3f) * 2f, Mathf.Cos(windTime * 0.2f) * 1f);
			}
		}
		private void UpdateQuillDrift(Player player, int quillIndex, float gravityStrength)
		{
			if (player == null || player.room == null) return;

			float floatiness = Mathf.InverseLerp(0.8f, 0.2f, gravityStrength);

			quillDriftTimer[quillIndex] += Time.deltaTime * quillDriftSpeed[quillIndex] * floatiness;

			if (quillDriftTimer[quillIndex] > 100f)
			{
				quillDrift[quillIndex] = Vector2.Lerp(quillDrift[quillIndex], Custom.RNV(), 0.1f).normalized;
				quillDriftTimer[quillIndex] = 0f;
			}

			quillDrift[quillIndex] = Custom.RotateAroundOrigo(quillDrift[quillIndex], Mathf.Sin(Time.time * 0.5f + quillIndex) * 0.5f * floatiness);
		}
		private void UpdateThreatResponse(Player player)
		{
			if (player == null || player.room == null) return;

			threatIntensity = 0f;

			if (player.room.abstractRoom.creatures != null)
			{
				foreach (var absCreature in player.room.abstractRoom.creatures)
				{
					if (absCreature?.realizedCreature == null || absCreature.realizedCreature == player) continue;

					Creature creature = absCreature.realizedCreature;
					float distance = Vector2.Distance(player.mainBodyChunk.pos, creature.mainBodyChunk.pos);

					if (creature.Template.dangerousToPlayer > 0f)
					{
						float aggression = 0f;
						if (creature.abstractCreature.abstractAI?.RealAI != null)
						{
							aggression = creature.abstractCreature.abstractAI.RealAI.CurrentPlayerAggression(player.abstractCreature);
						}

						float distanceFactor = Mathf.InverseLerp(400f, 100f, distance);
						threatIntensity = Mathf.Max(threatIntensity, distanceFactor * aggression);
					}
				}
			}
			threatShakeTimer += Time.deltaTime * 20f * threatIntensity;
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (firstSprite < 0 || firstSprite + SpriteCount > sLeaser.sprites.Length)
			{
				Plugin.Logger?.LogError($"Invalid firstSprite index: {firstSprite}");
				return;
			}

			for (int i = 0; i < quillCount; i++)
			{
				for (int j = 0; j < segmentsPerQuill; j++)
				{
					sLeaser.sprites[QuillSprite(i, j)] = new FSprite("LizardScaleA1", true)
					{
						anchorY = 0f,
						scaleX = 1.2f * quillThickness[i],
						shader = rCam.room.game.rainWorld.Shaders["Basic"]
					};
				}
			}
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (pGraphics.owner is not Player player || player.slatedForDeletetion || player.room == null)
			{
				SetSpritesVisible(sLeaser, false);
				return;
			}
			if (sLeaser?.sprites == null)
			{
				Plugin.Logger?.LogDebug("[SparklerQuills] Sprites array is null");
				return;
			}

			var cat = player.GetCat();
			if (cat == null) return;

			UpdateSideVisibility(player);

			RoomPalette palette = rCam.currentPalette;
			Color playerColor = player.ShortCutColor();
			Color quillBaseColor = Color.Lerp(playerColor, Color.red, 0.5f); /*new Color(0.7f, 0.9f, 1f)*/
			Color quillTipColor = palette.blackColor;

			for (int i = 0; i < quillCount; i++)
			{
				if (quills[i] == null) continue;

				Vector2 currentBasePos = GetQuillBasePosition(i, timeStacker);
				Vector2 currentSegmentPos = currentBasePos;

				for (int j = 0; j < segmentsPerQuill; j++)
				{
					int spriteIndex = QuillSprite(i, j);
					if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

					Vector2 segmentPos = Vector2.Lerp(quills[i][j, 1], quills[i][j, 0], timeStacker);

					sLeaser.sprites[spriteIndex].x = currentSegmentPos.x - camPos.x;
					sLeaser.sprites[spriteIndex].y = currentSegmentPos.y - camPos.y;
					sLeaser.sprites[spriteIndex].rotation = Custom.AimFromOneVectorToAnother(currentSegmentPos, segmentPos);
					sLeaser.sprites[spriteIndex].scaleY = Vector2.Distance(currentSegmentPos, segmentPos) / sLeaser.sprites[spriteIndex].element.sourcePixelSize.y;

					float thicknessProgress = j / (float)(segmentsPerQuill - 1);
					float thickness = Mathf.Lerp(2.2f * quillThickness[i], 0.6f * quillThickness[i], Mathf.Pow(thicknessProgress, 0.7f));
					sLeaser.sprites[spriteIndex].scaleX = thickness;

					float[] colorPositions = new float[] { 0f, 0.4f, 0.6f, 0.8f, 1f };
					Color[] colors = new Color[] { playerColor, Color.Lerp(playerColor, quillBaseColor, 0.5f),
						quillBaseColor, Color.Lerp(quillBaseColor, quillTipColor, 0.5f), quillTipColor };

					float colorLength = j / (float)(segmentsPerQuill - 1);
					Color segmentColor = playerColor;

					for (int k = 0; k < colorPositions.Length - 1; k++)
					{
						if (colorLength >= colorPositions[k] && colorLength <= colorPositions[k + 1])
						{
							float t = Mathf.InverseLerp(colorPositions[k], colorPositions[k + 1], colorLength);
							segmentColor = Color.Lerp(colors[k], colors[k + 1], t);
							break;
						}
					}

					if (cat.burningCat > 0f)
					{
						float burnPulse = Mathf.Sin(Time.time * 30f) * 0.5f + 0.5f;
						segmentColor = Color.Lerp(segmentColor, Color.Lerp(Color.white, Color.magenta, burnPulse), 0.7f);
					}
					else segmentColor = Color.Lerp(segmentColor, palette.blackColor, rCam.room.Darkness(segmentPos) * 0.5f);

					sLeaser.sprites[spriteIndex].color = segmentColor;
					currentSegmentPos = segmentPos;
				}
			}
		}
		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
		{
			Player player = pGraphics.owner as Player;

			if (newContainer == null) newContainer = rCam.ReturnFContainer("Background");

			for (int i = 0; i < SpriteCount; i++)
			{
				int spriteIndex = firstSprite + i;
				if (spriteIndex >= 0 && spriteIndex < sLeaser.sprites.Length && sLeaser.sprites[spriteIndex] != null)
				{
					if (sLeaser.sprites[spriteIndex].container != null) sLeaser.sprites[spriteIndex].RemoveFromContainer();
					newContainer.AddChild(sLeaser.sprites[spriteIndex]);
				}
			}
		}
		public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) { }

		private void SetSpritesVisible(RoomCamera.SpriteLeaser sLeaser, bool visible)
		{
			if (sLeaser?.sprites == null) return;

			for (int i = 0; i < SpriteCount; i++)
			{
				int spriteIndex = firstSprite + i;
				if (spriteIndex >= 0 && spriteIndex < sLeaser.sprites.Length && sLeaser.sprites[spriteIndex] != null) sLeaser.sprites[spriteIndex].isVisible = visible;
			}
		}
	}
}