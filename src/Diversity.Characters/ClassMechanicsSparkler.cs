using MoreSlugcats;
using RWCustom;
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using Color = UnityEngine.Color;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class ClassMechanicsSparkler
	{
		public static RoomCamera _currentRoomCamera;
		public static void Init()
		{
			On.RoomCamera.ctor += (orig, camera, game, cameraNumber) =>
			{
				orig(camera, game, cameraNumber);
				_currentRoomCamera = camera;
			};
			On.Player.CanIPickThisUp += (orig, self, obj) =>
			{
				var originalGraspLogic = orig(self, obj);
				if (obj.abstractPhysicalObject.type == DiversityEnums.AbstractObjectType.SilkNeedle) return false;
				if (self.SlugCatClass != DiversityEnums.SlugcatStatsName.Sparkler) return originalGraspLogic;
				var cat = self.GetCat();
				if (cat?.tentacles == null) return originalGraspLogic;

				for (int i = 0; i < cat.tentacles.tentacles.Length; i++) if (cat.tentacles.tentacles[i].heldObject == obj) return false;

				return originalGraspLogic;
			};
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);
				if (self.SlugCatClass != DiversityEnums.SlugcatStatsName.Sparkler) return;
				var cat = self.GetCat();
				if (cat == null) return;

				if (!DiversityOptions.No_needles.Value) NeedleLogic(self);
				UpdateImpress(self);

				if (cat?.tentacles?.tentacles != null)
				{
					for (int i = 0; i < cat.tentacles.tentacles.Length; i++)
					{
						if (Input.GetKey(KeyCode.Alpha1))
						{
							if (cat.tentacles.tentacles[i].mode == SparklerTentacles.TentacleMode.Holding && self.input[0].y >= 0.5f)
							{
								cat.tentacles.tentacles[i].ReleaseObject();
								return;
							}

							if (cat.tentacles.tentacles[i].mode != SparklerTentacles.TentacleMode.AttachedToTerrain &&
								cat.tentacles.tentacles[i].mode == SparklerTentacles.TentacleMode.Reaching) cat.tentacles.tentacles[i].SwitchToGrabbing();
						}
					}
				}
			};
			On.Player.SuperHardSetPosition += (orig, self, pos) =>
			{
				orig(self, pos);

				if (self.SlugCatClass != DiversityEnums.SlugcatStatsName.Sparkler) return;

				var cat = self.GetCat();
				if (cat?.tentacles == null || cat?.tentacles?.tentacles == null) return;

				for (int i = 0; i < cat?.tentacles?.tentacles.Length; i++)
				{
					cat?.tentacles?.tentacles[i].ReleaseObject(true);
					cat?.tentacles?.tentacles[i].Reset(pos);
				}
			};
			On.PhysicalObject.Collide += (orig, self, otherObject, myChunk, otherChunk) =>
			{
				DontMakeItemsHeldByTentaclesCollide(orig, self, otherObject, myChunk, otherChunk);

				orig(self, otherObject, myChunk, otherChunk);

				StingEnemies_WithTentacles(self, otherObject, otherChunk);
			};
			On.Player.UpdateBodyMode += (orig, self) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					Player_UpdateBodyMode(orig, self);
				}
				else orig(self);
			};
			On.Player.WallJump += (orig, self, direction) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					//self.mainBodyChunk.vel.x += 5.5f;
					//self.mainBodyChunk.vel.y += 5.5f;
					Player_UpdateWallJump(orig, self, direction);
				}
				else orig(self, direction);
			};
			On.Player.Jump += (orig, self) =>
			{
				orig(self);
				if (!DiversityOptions.Squirelling.Value) return;
				bool specialAnimation = (self.animation == Player.AnimationIndex.BellySlide || self.animation == Player.AnimationIndex.Roll) && self.input[0].jmp;
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					if (specialAnimation) self.jumpBoost += 4f;
					else if (specialAnimation && self.input[0].y == 1) self.jumpBoost += 6f;
					self.jumpBoost += 1.35f;
				}
			};
			On.Player.UpdateMSC += (orig, self) =>
			{
				orig(self);
				if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Sparkler) return;

				if (DiversityOptions.Sparkler_flash.Value)
				{
					HandleFlareActivation(self);
					HandleFlareBurning(self);
					UpdateFlareLight(self);
				}
			};
		}

		private static void UpdateImpress(Player self)
		{
			if (self.room == null) return;
			var cat = self.GetCat();

			if (cat.impressDuration > 0) cat.impressDuration -= 1;

			if (cat.impressDuration > 0)
			{
				if (cat.impressLight == null)
				{
					cat.impressLight = new LightSource(self.mainBodyChunk.pos, false, Color.white, self);
					self.room.AddObject(cat.impressLight);
				}

				if (cat.impressLight != null)
				{
					cat.impressLight.rad = 320f;
					cat.impressLight.noGameplayImpact = false;
					cat.impressLight.alpha = 1f;
					//cat.impressLight.setPos = self.mainBodyChunk.pos;
					//cat.impressLight.color = Color.Lerp(Color.white, Color.yellow, Mathf.PingPong(Time.time, 1f));
				}
			}
			else if (cat.impressLight != null)
			{
				cat.impressLight.alpha = Mathf.Lerp(cat.impressLight.alpha, 0f, 0.05f);
				if (cat.impressLight.alpha < 0.01f)
				{
					cat.impressLight.Destroy();
					cat.impressLight = null;
				}
			}
		}

		private static void NeedleLogic(Player self)
		{
			if (self.SlugCatClass != DiversityEnums.SlugcatStatsName.Sparkler) return;
			var cat = self.GetCat();
			if (cat == null) return;

			for (int i = 0; i < cat.needleCooldowns?.Length; i++) if (cat.needleCooldowns[i] > 0f) cat.needleCooldowns[i]--;
			if (cat.canProduceNeedles && cat.needleAmount < cat.maxNeedleAmount)
			{
				cat.needleRegenTimer++;
				if (cat.needleRegenTimer >= 100)
				{
					cat.needleAmount++;
					cat.needleRegenTimer = 0;
				}
			}

			for (int i = 0; i < self.grasps.Length; i++) if (self.grasps[i] != null) return;
			if (DiversityOptions.Legacy_shooting.Value ? self.input[0].thrw : Input.GetMouseButton(0)) cat.throwHoldTimer++;
			else
			{
				if (cat.throwHoldTimer > 0)
				{
					if (cat.throwHoldTimer >= 120)
					{
						self.Blink(5);
						ShootAllNeedles(self);
					}
					else ShootSingleNeedle(self);
					self.room.PlaySound(SoundID.Big_Spider_Spit, self.mainBodyChunk);
					cat.throwHoldTimer = 0f;
				}
			}
		}
		private static void ShootSingleNeedle(Player self)
		{
			var cat = self.GetCat();
			if (cat == null) return;
			if (cat.needleAmount <= 0) return;

			for (int i = 0; i < cat.needleCooldowns.Length; i++)
			{
				if (cat.needleCooldowns[i] <= 0f)
				{
					CreateAndShootNeedle(self, i);
					cat.needleAmount--;
					cat.needleCooldowns[i] = 80f;
					break;
				}
			}
		}
		private static void ShootAllNeedles(Player self)
		{
			var cat = self.GetCat();
			if (cat == null) return;
			if (cat.needleAmount <= 0) return;

			int shotsFired = 0;
			for (int i = 0; i < cat.needleCooldowns.Length && cat.needleAmount > 0; i++)
			{
				if (cat.needleCooldowns[i] <= 0f)
				{
					CreateAndShootNeedle(self, i);
					cat.needleAmount--;
					cat.needleCooldowns[i] = 160f;
					shotsFired++;
				}
			}
		}
		private static void CreateAndShootNeedle(Player self, int needleIndex)
		{
			if (!DiversityOptions.No_recoil.Value)
			{
				Vector2 a;
				a.y = 0f;
				a.x = (float)self.flipDirection;

				self.mainBodyChunk.pos += a * 12f;
				self.mainBodyChunk.vel += a * 2f;
			}

			AbstractPhysicalObject needle = new AbstractPhysicalObject(self.room.world, DiversityEnums.AbstractObjectType.SilkNeedle, null, self.abstractCreature.pos, self.room.game.GetNewID());
			needle.RealizeInRoom();

			Vector2 direction = Vector2.zero;
			if (DiversityOptions.Legacy_shooting.Value)
			{
				if (self.input[0].x == 1) direction.x = 1f;
				else if (self.input[0].x == -1) direction.x = -1f;
				if (self.input[0].y == 1) direction.y = 1f;
				else if (self.input[0].y == -1) direction.y = -1f;
				if (direction == Vector2.zero) direction = new Vector2(self.flipDirection, 0f);
			}
			else
			{
				Vector2 vector = new Vector2(Futile.mousePosition.x + _currentRoomCamera.room.game.cameras[0].pos.x, Futile.mousePosition.y + _currentRoomCamera.room.game.cameras[0].pos.y) - self.mainBodyChunk.pos;
				vector = Vector2.ClampMagnitude(vector, 0.03f) * 10f;
				direction = vector;
			}
			direction.Normalize();

			(needle.realizedObject as SilkNeedle).Shoot(self.mainBodyChunk.pos, direction, self);
		}

		private static void DontMakeItemsHeldByTentaclesCollide(On.PhysicalObject.orig_Collide orig, PhysicalObject self, PhysicalObject otherObject, int myChunk, int otherChunk)
		{
			if (otherObject is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Sparkler)
			{
				var cat = player.GetCat();
				if (cat?.tentacles?.tentacles != null) foreach (var tentacle in cat.tentacles.tentacles) if (tentacle?.heldObject == self) return;
			}

			orig(self, otherObject, myChunk, otherChunk);
		}
		private static void StingEnemies_WithTentacles(PhysicalObject self, PhysicalObject otherObject, int otherChunk)
		{
			if (self.room == null) return;
			if (self is not Player player) return;
			if (player.SlugCatClass != DiversityEnums.SlugcatStatsName.Sparkler) return;

			var cat = player.GetCat();
			if (cat?.tentacles == null) return;
			if (cat.burningCat <= 0f) return;

			var room = player.room;

			(otherObject as Creature).Violence(player.firstChunk, Custom.DirVec(player.firstChunk.pos, otherObject.bodyChunks[otherChunk].pos) * 5f, otherObject.bodyChunks[otherChunk],
				null, Creature.DamageType.Electric, 0.1f, (otherObject is Player) ? 140f : (320f * Mathf.Lerp((otherObject as Creature).Template.baseStunResistance, 1f, 0.5f)));

			if (otherObject is Player && (otherObject as Player).SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Saint) (otherObject as Player).SaintStagger(520);
			room.AddObject(new CreatureSpasmer(otherObject as Creature, allowDead: false, (otherObject as Creature).stun));
			room.PlaySound(SoundID.Jelly_Fish_Tentacle_Stun, player.firstChunk);
			room.AddObject(new Explosion.ExplosionLight(player.firstChunk.pos, 200f, 1f, 4, new Color(0.7f, 1f, 1f)));

			for (int i = 0; i < 15; i++)
			{
				Vector2 vector = Custom.DegToVec(360f * UnityEngine.Random.value);
				room.AddObject(new MouseSpark(player.firstChunk.pos + vector * 9f, player.firstChunk.vel + vector * 36f * UnityEngine.Random.value, 20f, new Color(0.7f, 1f, 1f)));
			}
		}

		private static void Player_UpdateWallJump(On.Player.orig_WallJump orig, Player self, int direction)
		{
			if (self == null)
			{
				orig?.Invoke(self, direction);
				return;
			}
			var cat = self.GetCat();
			if (cat == null)
			{
				orig?.Invoke(self, direction);
				return;
			}
			if (self.bodyChunks == null || self.bodyChunks.Length < 2)
			{
				orig?.Invoke(self, direction);
				return;
			}

			BodyChunk bodyChunk = self.bodyChunks[0];
			BodyChunk bodyChunk2 = self.bodyChunks[1];
			if (self.bodyChunks[0].ContactPoint.x != 0 && self.input[0].y > 0 && self.input[0].jmp)
			{
				self.bodyChunks[0].vel.y = 10.5f;
				self.bodyChunks[1].vel.y = 10.5f;
				self.bodyChunks[0].vel.x = 8f * (float)(-self.input[0].x);
				self.bodyChunks[1].vel.x = 8f * (float)(-self.input[0].x);
				self.room.PlaySound(SoundID.Slugcat_Wall_Jump, self.mainBodyChunk, loop: false, 1f, 1f);
				self.standing = true;
				self.jumpBoost = 8f;
				self.jumpStun = 0;
				self.canWallJump = 0;
				return;
			}

			if (self.bodyChunks[0].ContactPoint.x != 0 && self.input[0].y < 0 && self.input[0].jmp && bodyChunk.pos.y > bodyChunk2.pos.y)
			{
				self.standing = true;
				self.jumpBoost = 0f;
				self.jumpStun = 0;
				self.canWallJump = 0;
				return;
			}

			if (self.bodyChunks[0].ContactPoint.x != 0 && !self.input[0].spec && self.input[1].spec && bodyChunk.pos.y > bodyChunk2.pos.y
				/*&& MovementUpdate.superWallJump[self.playerState.playerNumber] >= 40*/)
			{
				//MovementUpdate.superWallJump[self.playerState.playerNumber] = 20;
				self.animation = Player.AnimationIndex.Flip;
				self.bodyChunks[0].vel.y = 10f;
				self.bodyChunks[1].vel.y = 10f;
				self.bodyChunks[0].vel.x = 8f * (float)(-self.input[0].x);
				self.bodyChunks[1].vel.x = 8f * (float)(-self.input[0].x);
				self.room.PlaySound(SoundID.Slugcat_Wall_Jump, self.mainBodyChunk, loop: false, 1f, 1f);
				self.standing = true;
				self.jumpBoost = 0f;
				self.jumpStun = 0;
				self.canWallJump = 0;
				return;
			}

			if (self.bodyChunks[0].ContactPoint.x != 0 && self.input[0].y == 0 && self.input[0].jmp && bodyChunk.pos.y > bodyChunk2.pos.y)
			{
				orig(self, direction);
				return;
			}

			orig(self, direction);
		}
		private static void Player_UpdateBodyMode(On.Player.orig_UpdateBodyMode orig, Player player)
		{
			try
			{
				if (player == null)
				{
					orig?.Invoke(player);
					return;
				}
				var cat = player.GetCat();
				if (cat == null)
				{
					orig?.Invoke(player);
					return;
				}
				if (player.bodyChunks == null || player.bodyChunks.Length < 2)
				{
					orig?.Invoke(player);
					return;
				}
				if (player.playerState == null)
				{
					orig?.Invoke(player);
					return;
				}
				if (player.playerState.playerNumber < 0)
				{
					orig?.Invoke(player);
					return;
				}
				if (cat.flipTimer == null || player.playerState.playerNumber >= cat.flipTimer.Length)
				{
					orig?.Invoke(player);
					return;
				}

				bool hasRoom = player.room != null;
				player.diveForce = Mathf.Max(0f, player.diveForce - 0.05f);
				player.waterRetardationImmunity = Mathf.InverseLerp(0f, 0.3f, player.diveForce) * 0.85f;
				if (player.dropGrabTile.HasValue && player.bodyMode != Player.BodyModeIndex.Default && player.bodyMode != Player.BodyModeIndex.CorridorClimb)
				{
					player.dropGrabTile = null;
				}

				if (player.bodyChunks[0].ContactPoint.y < 0)
				{
					player.upperBodyFramesOnGround++;
					player.upperBodyFramesOffGround = 0;
				}
				else
				{
					player.upperBodyFramesOnGround = 0;
					player.upperBodyFramesOffGround++;
				}

				if (player.bodyChunks[1].ContactPoint.y < 0)
				{
					player.lowerBodyFramesOnGround++;
					player.lowerBodyFramesOffGround = 0;
				}
				else
				{
					player.lowerBodyFramesOnGround = 0;
					player.lowerBodyFramesOffGround++;
				}

				if (player.bodyMode == Player.BodyModeIndex.Default)
				{
					if (player.input[0].y < 0 && (player.animation != Player.AnimationIndex.Roll || player.input[0].x == 0))
					{
						player.GoThroughFloors = true;
						if (hasRoom && player.input[0].downDiagonal != 0 && player.consistentDownDiagonal > 6 && player.bodyChunks[0].ContactPoint.x == 0
							&& player.bodyChunks[0].ContactPoint.y == 0 && player.bodyChunks[1].ContactPoint.x == 0 && player.bodyChunks[1].ContactPoint.y == 0)
						{
							IntVector2 tilePosition = player.room.GetTilePosition((player.mainBodyChunk.pos.y < player.bodyChunks[1].pos.y)
								? player.mainBodyChunk.pos : player.bodyChunks[1].pos);
							for (int i = 0; i < 5; i++)
							{
								tilePosition += new IntVector2(0, -1);
								if (player.room.GetTile(tilePosition).Terrain == Room.Tile.TerrainType.Solid) break;
								if (player.room.GetTile(tilePosition).Terrain == Room.Tile.TerrainType.Floor)
								{
									if (player.room.GetTile(tilePosition + new IntVector2(player.input[0].x, 0)).Terrain == Room.Tile.TerrainType.Solid
										&& !player.room.GetTile(tilePosition + new IntVector2(player.input[0].x, 1)).Solid)
									{
										player.GoThroughFloors = false;
									}

									break;
								}
							}
						}
					}

					if (player.input[0].y < 0 && player.mainBodyChunk.ContactPoint.y == 0 && player.mainBodyChunk.ContactPoint.x == 0
						&& player.bodyChunks[1].ContactPoint.y == 0 && player.bodyChunks[1].ContactPoint.x == 0 && player.mainBodyChunk.vel.y < -6f)
					{
						player.diveForce = Mathf.Min(1f, player.diveForce + 0.09f);
						BodyChunk mainBodyChunk = player.mainBodyChunk;
						mainBodyChunk.vel.y -= 1.2f * player.diveForce;
						BodyChunk bodyChunk = player.bodyChunks[1];
						bodyChunk.vel.y += 1.2f * player.diveForce;
					}
				}

				BodyChunk bodyChunk2 = player.bodyChunks[0];
				BodyChunk bodyChunk3 = player.bodyChunks[1];
				if (player.playerState == null)
				{
					if (orig != null) orig(player);
					return;
				}
				if (!PlayerEx.rightLeft.TryGetValue(player, out var value)) PlayerEx.rightLeft.Add(player, new StrongBox<int>(0));

				if (cat.flipTimer == null || player.playerState.playerNumber < 0 || player.playerState.playerNumber >= cat.flipTimer.Length)
				{
					if (orig != null) orig(player);
					return;
				}

				if (cat.flipTimer[player.playerState.playerNumber] > -1)
				{
					if (player.input[0].x < 0) value.Value = 1;
					else value.Value = -1;

					player.bodyMode = Player.BodyModeIndex.ZeroG;
					player.bodyChunks[0].vel.y = 0.75f;
					player.bodyChunks[1].vel.y = 1.5f;
					bodyChunk2.pos = bodyChunk3.pos + Custom.DegToVec((float)cat.flipTimer[player.playerState.playerNumber] / 10f * 180f * (float)value.Value) * 17f;
					cat.flipTimer[player.playerState.playerNumber]++;
					if (cat.flipTimer[player.playerState.playerNumber] == 10) cat.flipTimer[player.playerState.playerNumber] = -1;
				}

				if (player.bodyMode == Player.BodyModeIndex.WallClimb)
				{
					UpdateBodyMode_WallClimb(player);
					typeof(Player).GetField("noGrabCounter",
						System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(player, 5);
					cat.IsWallCrawling = true;
				}
				else if ((IsTouchingCeiling(player) || IsTouchingDiagonalCeiling(player))
					&& (player.input[0].y > 0)
					&& (player.bodyMode == Player.BodyModeIndex.ClimbingOnBeam
					|| (player.bodyMode != Player.BodyModeIndex.CorridorClimb && player.bodyMode != Player.BodyModeIndex.ClimbingOnBeam
					&& player.bodyMode != Player.BodyModeIndex.Swimming && player.bodyMode != Player.BodyModeIndex.Stand
					&& player.bodyMode != Player.BodyModeIndex.ZeroG && player.bodyMode != Player.BodyModeIndex.Crawl)))
				{
					player.bodyMode = DiversityEnums.PlayerBodyModeIndex.CeilingCrawl;
					UpdateBodyMode_CeilCrawl(player);
					cat.IsCeilCrawling = true;
					cat.CeilCrawlStartTime = Time.realtimeSinceStartup - (IsTouchingCeiling(player) ? 0.05f : 0f);
				}

				player.bodyChunks[1].collideWithTerrain = true;
				if (cat.IsCeilCrawling)
				{
					if (player.input[0].y > 0)
					{
						float num = Time.realtimeSinceStartup - cat.CeilCrawlStartTime;
						if (num < cat.CeilCrawlDuration)
						{
							player.bodyMode = DiversityEnums.PlayerBodyModeIndex.CeilingCrawl;
							UpdateBodyMode_CeilCrawl(player);
						}
						else cat.IsCeilCrawling = false;
					}
					else cat.IsCeilCrawling = false;
				}

				orig?.Invoke(player);
			}
			catch (Exception ex)
			{
				Debug.LogError($"Error in Player_UpdateBodyMode: {ex.Message}\n{ex.StackTrace}");
				try { orig?.Invoke(player); }
				catch { }
			}
		}

		public static bool IsTouchingDiagonalCeiling(Player player)
		{
			if (player?.room == null || player.bodyChunks == null || player.bodyChunks.Length < 2) return false;
			if (player.bodyChunks[0] == null || player.bodyChunks[1] == null) return false;

			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];
			Vector2[] array = new Vector2[1] { new Vector2(0f, 1f) };
			Vector2[] array2 = array;
			foreach (Vector2 vector in array2)
			{
				Vector2 pos = bodyChunk.pos + vector * (bodyChunk.rad + 10f);
				Vector2 pos2 = bodyChunk2.pos + vector * (bodyChunk2.rad + 10f);
				IntVector2 tilePosition = player.room.GetTilePosition(pos);
				IntVector2 tilePosition2 = player.room.GetTilePosition(pos2);
				Room.SlopeDirection slopeDirection = player.room?.IdentifySlope(tilePosition);
				Room.SlopeDirection slopeDirection2 = player.room?.IdentifySlope(tilePosition2);
				if (slopeDirection == Room.SlopeDirection.DownLeft || slopeDirection == Room.SlopeDirection.DownRight
					|| slopeDirection2 == Room.SlopeDirection.DownLeft || slopeDirection2 == Room.SlopeDirection.DownRight) return true;
			}

			return false;
		}
		public static bool IsTouchingCeiling(Player player)
		{
			if (player?.room == null || player.bodyChunks == null || player.bodyChunks.Length < 2) return false;
			if (player.bodyChunks[0] == null || player.bodyChunks[1] == null) return false;

			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];
			Vector2 pos = bodyChunk.pos + new Vector2(0f, bodyChunk.rad + 5f);
			Vector2 pos2 = bodyChunk2.pos + new Vector2(0f, bodyChunk2.rad + 5f);
			IntVector2 tilePosition = player.room.GetTilePosition(pos);
			IntVector2 tilePosition2 = player.room.GetTilePosition(pos2);
			bool solid = player.room.GetTile(tilePosition).Solid;
			bool solid2 = player.room.GetTile(tilePosition2).Solid;

			return solid || solid2;
		}
		public static bool IsNotTouchingWall(Player player)
		{
			if (player?.room == null || player.bodyChunks == null || player.bodyChunks.Length < 2) return false;
			if (player.bodyChunks[0] == null || player.bodyChunks[1] == null) return false;

			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];

			Vector2 pos = bodyChunk.pos + new Vector2(20f, -20f);
			Vector2 pos2 = bodyChunk2.pos + new Vector2(20f, -20f);
			Vector2 pos3 = bodyChunk.pos + new Vector2(-20f, -20f);
			Vector2 pos4 = bodyChunk2.pos + new Vector2(-20f, -20f);

			IntVector2 tilePosition = player.room.GetTilePosition(pos);
			IntVector2 tilePosition2 = player.room.GetTilePosition(pos2);
			IntVector2 tilePosition3 = player.room.GetTilePosition(pos3);
			IntVector2 tilePosition4 = player.room.GetTilePosition(pos4);

			bool solid = player.room.GetTile(tilePosition).Solid;
			bool solid2 = player.room.GetTile(tilePosition2).Solid;
			bool solid3 = player.room.GetTile(tilePosition3).Solid;
			bool solid4 = player.room.GetTile(tilePosition4).Solid;

			return (solid && solid2) || (solid3 && solid4);
		}

		private static void TryApplyWallClimbOverride(Player player)
		{
			if (player?.room == null || player.bodyChunks == null || player.bodyChunks.Length < 2) return;
			if (player.bodyChunks[0] == null || player.bodyChunks[1] == null) return;
			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];
			if (player.bodyMode == DiversityEnums.PlayerBodyModeIndex.CeilingCrawl && bodyChunk2.pos.y > bodyChunk.pos.y + 10f)
			{
				player.bodyChunks[1].collideWithTerrain = false;
			}
			else player.bodyChunks[1].collideWithTerrain = true;
		}

		private static void UpdateBodyMode_CeilCrawl(Player player)
		{
			if (player == null) return;
			if (player.bodyChunks == null || player.bodyChunks.Length < 2) return;

			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];

			if (bodyChunk == null || bodyChunk2 == null) return;
			player.canJump = 1;
			player.standing = true;
			float num = 1f + 0.05f * (float)player.KarmaCap;

			if (!player.input[0].jmp)
			{
				if (bodyChunk.pos.x > bodyChunk2.pos.x && player.input[0].x < 0) num = -0.25f;
				else if (bodyChunk.pos.x < bodyChunk2.pos.x && player.input[0].x > 0) num = -0.25f;
			}

			if (player.input[0].x != 0)
			{
				bodyChunk.vel.x = (float)player.input[0].x * num;
				if (!player.input[0].jmp) bodyChunk2.vel.x = (float)player.input[0].x * num;
			}
			else
			{
				bodyChunk.vel.x = 0f;
				if (!player.input[0].jmp) bodyChunk2.vel.x = 0f;
			}

			float num2 = player.gravity * 6f;
			TryApplyWallClimbOverride(player);

			if (!player.input[0].jmp)
			{
				if (player.bodyChunks[1].collideWithTerrain) bodyChunk2.vel.y = Custom.LerpAndTick(bodyChunk2.vel.y, num2, 0.3f, 1f);
				else bodyChunk2.vel.y = Custom.LerpAndTick(bodyChunk2.vel.y, (0f - player.gravity) * 3f, 0.5f, 1f);
			}

			bodyChunk.vel.y = Custom.LerpAndTick(bodyChunk.vel.y, num2, 0.3f, 1f);
			float num3 = 0.05f * (float)player.KarmaCap;

			if (player.input[0].jmp && player.input[0].x != 0)
			{
				float to = (-3.4f + num3) * num * (float)player.input[0].x;
				bodyChunk2.vel.x = Custom.LerpAndTick(bodyChunk2.vel.x, to, 0.3f, 1f);
			}

			if (player.lowerBodyFramesOffGround > 8 && player.bodyMode != Player.BodyModeIndex.ClimbingOnBeam)
			{
				if (player.grasps[0]?.grabbed is Cicada cicada)
				{
					bodyChunk.vel.y = Custom.LerpAndTick(bodyChunk.vel.y, num2 - cicada.LiftPlayerPower * 0.5f, 0.3f, 1f);
				}
				else bodyChunk.vel.y = Custom.LerpAndTick(bodyChunk.vel.y, num2, 0.3f, 1f);
			}

			if (player.slideLoop != null && player.slideLoop.volume > 0f) player.slideLoop.volume = 0f;
			if (player.animationFrame > 20)
			{
				typeof(Player).GetField("noGrabCounter",
					System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(player, 0);
			}
		}
		public static void UpdateBodyMode_WallClimb(Player player)
		{
			if (player == null) return;

			var cat = player.GetCat();
			if (cat == null) return;

			if (player.bodyChunks == null || player.bodyChunks.Length < 2) return;

			BodyChunk bodyChunk = player.bodyChunks[0];
			BodyChunk bodyChunk2 = player.bodyChunks[1];

			if (bodyChunk == null || bodyChunk2 == null) return;
			player.canJump = 1;
			player.standing = true;
			if (player.playerState == null) return;
			cat.currentTimeWall += 1f;
			if (cat.flipTimer != null && player.playerState.playerNumber >= 0 && player.playerState.playerNumber < cat.flipTimer.Length)
			{
				if (cat.currentTimeWall > 9f && player.input[0].y < 0 && player.input[0].jmp
				&& bodyChunk.pos.y > bodyChunk2.pos.y && cat.flipTimer[player.playerState.playerNumber] == -1)
				{
					cat.flipTimer[player.playerState.playerNumber] = 0;
					cat.currentTimeWall = 0f;
				}
			}

			if (player.input[0].x != 0)
			{
				player.canWallJump = ((player.bodyMode != Player.BodyModeIndex.ClimbingOnBeam) ? (player.input[0].x * -15) : 0);
				float num = 2.4f * Mathf.Lerp(1f, 1.2f, player.Adrenaline) * player.surfaceFriction;
				if (player.slowMovementStun > 0) num *= 0.4f + 0.6f * Mathf.InverseLerp(10f, 0f, player.slowMovementStun);

				if (player.input[0].y != 0 && !player.input[0].spec)
				{
					if (player.input[0].y == 1 && !player.IsTileSolid(1, player.input[0].x, 0) && bodyChunk2.pos.x < bodyChunk.pos.x == player.input[0].x < 0)
					{
						bodyChunk.pos.y += Mathf.Abs(bodyChunk.pos.x - bodyChunk2.pos.x);
						bodyChunk2.pos.x = bodyChunk.pos.x;
						bodyChunk2.vel.x = (float)(-player.input[0].x) * num;
					}

					bodyChunk.vel.y += player.gravity;
					bodyChunk2.vel.y += player.gravity;
					float num2 = 1f + 0.025f * (float)player.KarmaCap;

					if (bodyChunk.pos.y > bodyChunk2.pos.y + 6f)
					{
						bodyChunk.vel.y = Mathf.Lerp(bodyChunk.vel.y, (float)player.input[0].y * 2.5f * num2, 0.3f);
						bodyChunk2.vel.y = Mathf.Lerp(bodyChunk2.vel.y, (float)player.input[0].y * 2.5f * num2, 0.3f);
					}
					else if (IsNotTouchingWall(player))
					{
						bodyChunk.vel.y = Mathf.Lerp(bodyChunk.vel.y, (float)(-player.input[0].y) * 2.5f * num2, 0.3f);
						bodyChunk2.vel.y = Mathf.Lerp(bodyChunk2.vel.y, (float)(-player.input[0].y) * 2.5f * num2, 0.3f);
					}
					else
					{
						bodyChunk.vel.y = Mathf.Lerp(bodyChunk.vel.y, (float)(-player.input[0].y) * 1.5f, 0.1f);
						bodyChunk2.vel.y = Mathf.Lerp(bodyChunk2.vel.y, (float)(-player.input[0].y) * 1.5f, 0.1f);
					}

					int animationFrame = player.animationFrame + 1;
					typeof(Player).GetField("noGrabCounter",
						System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
						| System.Reflection.BindingFlags.NonPublic)?.SetValue(player, animationFrame);
				}
				else if (player.lowerBodyFramesOffGround > 8 && (player.input[0].y != -1 || player.input[0].spec))
				{
					if (player.grasps[0]?.grabbed is Cicada cicada)
					{
						bodyChunk.vel.y = Custom.LerpAndTick(bodyChunk.vel.y, player.gravity - cicada.LiftPlayerPower * 0.5f, 0.3f, 1f);
					}
					else bodyChunk.vel.y = Custom.LerpAndTick(bodyChunk.vel.y, player.gravity, 0.3f, 1f);

					bodyChunk2.vel.y = Custom.LerpAndTick(bodyChunk2.vel.y, player.gravity, 0.3f, 1f);
					if (!player.IsTileSolid(1, player.input[0].x, 0) && player.input[0].x > 0 == bodyChunk2.vel.x > bodyChunk.pos.x)
					{
						bodyChunk2.vel.x = (float)(-player.input[0].x) * num;
					}
				}
			}

			if (player.slideLoop != null && player.slideLoop.volume > 0f) player.slideLoop.volume = 0f;

			bodyChunk2.vel.y += bodyChunk2.submersion * player.EffectiveRoomGravity;
			if (player.animationFrame > 20)
			{
				player.room?.PlaySound(SoundID.Slugcat_Crawling_Step, player.mainBodyChunk);
				typeof(Player).GetField("noGrabCounter",
					System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(player, 0);
			}
		}

		public static void HandleFlareActivation(Player self)
		{
			var playerEx = self.GetCat();
			bool shouldActivate = false;
			if (ModManager.Watcher) shouldActivate = self.input[0].spec;
			else if (DiversityOptions.SpecialNoWatcher.Value != KeyCode.None) shouldActivate = Input.GetKey(DiversityOptions.SpecialNoWatcher.Value);
			else shouldActivate = self.wantToJump > 0 && self.input[0].pckp;

			if (shouldActivate && playerEx.burningCat == 0f && self.FoodInStomach > 0)
			{
				self.jumpBoost = 0f;
				self.wantToJump = 0;
				if (!DiversityOptions.OP_abilities.Value) self.SubtractFood(1);
				if (self.Malnourished) self.Stun(80);
				playerEx.charged = true;
				playerEx.impressDuration = 100f;
			}
		}
		public static void HandleFlareBurning(Player self)
		{
			var playerEx = self.GetCat();
			if (playerEx.charged && playerEx.burningCat == 0f)
			{
				playerEx.burningCat = 0.01f;
				playerEx.flashRad = 10f;
				playerEx.flashAplha = 1f;
				self.room.PlaySound(SoundID.Flare_Bomb_Burn, self.bodyChunks[1]);
				self.room.PlaySound(SoundID.Zapper_Zap, self.bodyChunks[1], false, 0.6f, 0.8f + Random.value * 0.5f);
			}
			if (playerEx.burningCat > 0f)
			{
				UpdateBurningState(self);
				foreach (var creature in self.room.abstractRoom.creatures)
				{
					var realizedCreature = creature.realizedCreature;
					if (realizedCreature == null) continue;

					if (IsWithinFlareRadius(self, realizedCreature)) ApplyFlareEffects(self, realizedCreature);
				}
			}
		}
		public static void UpdateBurningState(Player self)
		{
			var playerEx = self.GetCat();
			playerEx.burningCat += 0.02f;

			if (playerEx.burningCat > 1f)
			{
				playerEx.charged = false;
				playerEx.burningCat = 0f;
				return;
			}

			playerEx.lastFlickerDir = playerEx.flickerDir;
			playerEx.flickerDir = Custom.DegToVec(UnityEngine.Random.value * 360f) * 50f * playerEx.burningCat;
			playerEx.lastFlashAlpha = playerEx.flashAplha;
			playerEx.flashAplha = Mathf.Pow(UnityEngine.Random.value, self.Malnourished ? 0.1f : 0.3f) * playerEx.burningCat;
			playerEx.lastFlashRad = playerEx.flashRad;
			float rawRadius = Mathf.Pow(UnityEngine.Random.value, 0.3f) * playerEx.burningCat * (self.Malnourished ? 75f : 150f);
			playerEx.flashRad = Mathf.Min(rawRadius, self.Malnourished ? 75f : 150f);
		}
		public static void ApplyFlareEffects(Player self, Creature realizedCreature)
		{
			if (!realizedCreature.dead)
			{
				if (realizedCreature is Spider)
				{
					realizedCreature.firstChunk.vel += Custom.DegToVec(UnityEngine.Random.value * 360f) * UnityEngine.Random.value * 7f;
					realizedCreature.Die();
				}
				else if (realizedCreature is InsectoidCreature insect)
				{
					insect.poison = 1f;
					realizedCreature.Stun(UnityEngine.Random.Range(10, 20));
					realizedCreature.SetKillTag(self.abstractCreature);
				}
				else if (realizedCreature is BigSpider bigSpider) bigSpider.State.health -= UnityEngine.Random.value * 0.3f;
			}

			float distance = Vector2.Distance(self.bodyChunks[1].pos, realizedCreature.VisionPoint) + 100f;
			int blindnessDuration = self.Malnourished ? (int)Custom.LerpMap(distance, 30f, 300f, 200f, 10f) : (int)Custom.LerpMap(distance, 60f, 600f, 400f, 20f);
			realizedCreature.Blind(blindnessDuration);
		}
		public static void UpdateFlareLight(Player self)
		{
			var playerEx = self.GetCat();

			if (playerEx.burningCat <= 0f)
			{
				if (playerEx.flareLight != null)
				{
					playerEx.flareLight.Destroy();
					self.room.RemoveObject(playerEx.flareLight);
					playerEx.flareLight = null;
				}
				return;
			}

			TailSegment tailEnd = (self.graphicsModule as PlayerGraphics)?.tail?.LastOrDefault();
			if (tailEnd == null) return;

			if (playerEx.flareLight == null)
			{
				playerEx.flareLight = new LightSource(tailEnd.pos, false, new Color(0.878f, 0.69f, 1f), self);
				self.room.AddObject(playerEx.flareLight);
				playerEx.flareLight.setRad = self.Malnourished ? 60f : 120f;
				playerEx.flashRad = self.Malnourished ? 100f : 200f;
				playerEx.flashAplha = 1f;
			}

			playerEx.flareLight.setPos = tailEnd.pos;
			playerEx.flashRad = Mathf.Max(playerEx.flashRad, playerEx.burningCat * (self.Malnourished ? 75f : 150f));
			playerEx.flareLight.setRad = Mathf.Min(playerEx.flashRad, self.Malnourished ? 75f : 150f);
			playerEx.flashAplha = Mathf.Lerp(playerEx.flashAplha, 0f, 0.1f);
			playerEx.flareLight.setAlpha = playerEx.flashAplha;
			playerEx.flashRad *= 0.9f;
			playerEx.flashAplha *= 0.9f;
		}
		public static bool IsWithinFlareRadius(Player self, Creature realizedCreature)
		{
			var playerEx = self.GetCat();
			if (playerEx == null || self.room == null) return false;

			bool inRadius = Custom.DistLess(self.bodyChunks[1].pos, realizedCreature.mainBodyChunk.pos, playerEx.burningCat * (self.Malnourished ? 200f : 400f));
			bool inVision = self.room.VisualContact(self.bodyChunks[1].pos, realizedCreature.mainBodyChunk.pos);

			return inRadius && inVision;
		}
	}
}