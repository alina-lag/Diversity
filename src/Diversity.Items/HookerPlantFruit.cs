using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class HookerPlantFruit : Rock, IPlayerEdible, Explosion.IReactToExplosions
	{
		private LightSource light;
		public float flashRad;
		public float lastFlashRad;
		public float swallowed;
		public AbstractConsumable AbstrConsumable => abstractPhysicalObject as AbstractConsumable;
		public float LightIntensity => Mathf.Pow(Mathf.Sin(0.001f * (float)Math.PI), 0.4f);
		public int BitesLeft { get; private set; } = 3;
		public int FoodPoints => 1;
		public bool AutomaticPickUp => true;
		public bool Edible => true;
		internal bool hasBlueFire = false;
		internal float fireCharge = 0f;
		private int spriteLureCounter;
		private int lureCooldown = 0;
		private float maxFireCharge = 400f;
		public HookerPlantVine.HookerPlantVineGraphic.GraphicStalk attachedStalk;
		private List<SmokeSystems.FruitFire> activeFires = new List<SmokeSystems.FruitFire>();
		private Dictionary<AbstractCreature, bool> spriteInterest = new Dictionary<AbstractCreature, bool>();
		private List<AbstractCreature> luredSprites = new List<AbstractCreature>();
		private List<FireSprite> interestedSprites = new List<FireSprite>();
		private LightSource fireLight;
		private float lastFireSpriteInteractionTime;
		private float spriteAggroRadius = 500f;
		private float spriteChargeRadius = 40f;
		private float spriteMaxChargeDistance = 150f;
		public float fireLightChargeBonus = 0f;
		private bool isCompletelyAlone = false;

		public HookerPlantFruit(AbstractPhysicalObject abstractPhysicalObject, World world) : base(abstractPhysicalObject, world)
		{
			bodyChunks = new[] { new BodyChunk(this, 0, Vector2.zero, 6f, 0.2f) };
			bodyChunkConnections = new BodyChunkConnection[0];
			airFriction = 0.999f;
			bounce = 0.2f;
			surfaceFriction = 0.7f;
			waterFriction = 0.95f;
			base.gravity = 0.8f;
			buoyancy = 1.5f;
			collisionLayer = 1;
			color = new Color(0.878f, 0.690f, 1f);
			spriteLureCounter = Random.Range(120, 240);
			spriteInterest = new Dictionary<AbstractCreature, bool>();
			interestedSprites = new List<FireSprite>();
			luredSprites = new List<AbstractCreature>();
			activeFires = new List<SmokeSystems.FruitFire>();
			if (abstractPhysicalObject is HookerPlantFruitAbstract abs)
			{
				fireCharge = abs.fireCharge;
				hasBlueFire = abs.hasBlueFire;
			}
		}

		public void Explosion(Explosion explosion)
		{
			if (attachedStalk == null || attachedStalk.fruit == null || attachedStalk.fruit != this) return;

			float num = Mathf.Lerp(explosion.rad, Mathf.Min(explosion.rad, 90f), 0.5f);
			if (Custom.DistLess(base.firstChunk.pos, explosion.pos, num * 3f))
			{
				float distance = Vector2.Distance(base.firstChunk.pos, explosion.pos);
				if (!room.VisualContact(base.firstChunk.pos, explosion.pos)) distance *= 4f;
				if (distance < explosion.rad * 0.5f && explosion.force >= 1.5f) FullyDetach(false);
			}
		}

		public override void PlaceInRoom(Room placeRoom)
		{
			base.PlaceInRoom(placeRoom);

			if (abstractPhysicalObject is not HookerPlantFruitAbstract abs) return;
			if (!abs.shouldBeAttached) return;
			if (room == null) return;

			foreach (var obj in room.updateList)
			{
				if (obj is not HookerPlantVine vine) continue;
				if (vine.graphic == null || vine.graphic.stalks == null) continue;

				for (int i = 0; i < vine.graphic.stalks.Length; i++)
				{
					ref var stalk = ref vine.graphic.stalks[i];

					if (stalk.fruit != null) continue;

					stalk.fruit = this;
					attachedStalk = stalk;
					firstChunk.pos = vine.graphic.GetStalkTipPos(stalk, 1f);
					firstChunk.vel = Vector2.zero;
					return;
				}
			}
		}

		public void BitByPlayer(Creature.Grasp grasp, bool eu)
		{
			if (slatedForDeletetion || this == null) return;
			if (firstChunk == null) return;
			BitesLeft--;
			room.PlaySound(BitesLeft <= 0 ? SoundID.Slugcat_Eat_Dangle_Fruit : SoundID.Slugcat_Bite_Dangle_Fruit, firstChunk);
			firstChunk.MoveFromOutsideMyUpdate(eu, grasp.grabber.mainBodyChunk.pos);

			if (BitesLeft <= 0)
			{
				FullyDetach(true);
				(grasp.grabber as Player)?.ObjectEaten(this);

				grasp.Release();
				Destroy();
			}
			else if (BitesLeft < 3 && BitesLeft > 0) FullyDetach(false);
		}

		public void BitByCreature(Creature.Grasp grasp, bool eu)
		{
			if (slatedForDeletetion || this == null) return;
			if (firstChunk == null) return;
			BitesLeft--;
			room.PlaySound(BitesLeft <= 0 ? SoundID.Slugcat_Eat_Dangle_Fruit : SoundID.Slugcat_Bite_Dangle_Fruit, firstChunk);

			if (grasp?.grabber != null) firstChunk.MoveFromOutsideMyUpdate(eu, grasp.grabber.mainBodyChunk.pos);

			if (BitesLeft <= 0)
			{
				FullyDetach(true);
				grasp?.Release();
				Destroy();
			}
			else if (BitesLeft < 3 && BitesLeft > 0) FullyDetach(false);
		}

		public override void Thrown(Creature thrownBy, Vector2 thrownPos, Vector2? firstFrameTraceFromPos, IntVector2 throwDir, float frc, bool eu)
		{
			base.Thrown(thrownBy, thrownPos, firstFrameTraceFromPos, throwDir, frc, eu);
			room?.PlaySound(SoundID.Slugcat_Throw_Flare_Bomb, base.firstChunk);
		}

		public override void PickedUp(Creature upPicker)
		{
			room.PlaySound(SoundID.Slugcat_Pick_Up_Flare_Bomb, base.firstChunk);
			if (upPicker.grabbedBy != null && this.firstChunk.vel.magnitude > 4f) FullyDetach(false);
		}

		public override void HitWall()
		{
			if (this.firstChunk.vel.magnitude > 8f)
			{
				for (int i = 0; i < UnityEngine.Random.Range(2, 6); i++)
				{
					room.AddObject(new MouseSpark(base.firstChunk.pos, base.firstChunk.vel +
						Custom.DegToVec(360f * UnityEngine.Random.value) * this.firstChunk.vel.magnitude * UnityEngine.Random.value, 40f, base.color));
				}
				FullyDetach(false);
			}
			room.PlaySound(SoundID.Slime_Mold_Terrain_Impact, base.firstChunk);
			SetRandomSpin();
			ChangeMode(Mode.Free);
			base.forbiddenToPlayer = 10;
		}

		public override void HitByWeapon(Weapon weapon)
		{
			base.HitByWeapon(weapon);
			if (attachedStalk != null && attachedStalk.fruit == this && weapon.firstChunk.vel.magnitude > 6f)
			{
				for (int i = 0; i < UnityEngine.Random.Range(2, 6); i++)
				{
					room.AddObject(new MouseSpark(base.firstChunk.pos, base.firstChunk.vel +
						Custom.DegToVec(360f * UnityEngine.Random.value) * this.firstChunk.vel.magnitude * UnityEngine.Random.value, 40f, base.color));
				}
				FullyDetach(false);
			}
		}

		public void ThrowByPlayer() { }

		public override bool HitSomething(SharedPhysics.CollisionResult result, bool eu)
		{
			if (result.chunk == null) return false;

			if (this.firstChunk.vel.magnitude > 8f)
			{
				for (int i = 0; i < UnityEngine.Random.Range(2, 6); i++)
				{
					room.AddObject(new MouseSpark(base.firstChunk.pos, base.firstChunk.vel +
						Custom.DegToVec(360f * UnityEngine.Random.value) * this.firstChunk.vel.magnitude * UnityEngine.Random.value, 40f, base.color));
				}
				FullyDetach(false);
			}

			room.PlaySound(SoundID.Flare_Bomb_Hit_Creature, base.firstChunk);
			return true;
		}

		public override void Update(bool eu)
		{
			base.Update(eu);
			if (room == null)
			{
				Plugin.Logger?.LogDebug($"Fruit {abstractPhysicalObject?.ID} has no room yet");
				return;
			}

			lastFlashRad = flashRad;
			flashRad = Mathf.Pow(UnityEngine.Random.value, 0.3f) * LightIntensity * 50f * 12f;

			if (ModManager.Watcher)
			{
				LureFireSprites();
				UpdateFireSystem();
			}

			ScareDarkCreatures();

			bool beingSwallowedOrEaten = base.mode == Mode.Carried && grabbedBy.Count > 0 && grabbedBy[0].grabber is Player player1
				&& player1.swallowAndRegurgitateCounter > 50 && player1.objectInStomach == null && player1.input[0].pckp;

			if (beingSwallowedOrEaten) if (attachedStalk != null) { FullyDetach(false); }

			if (!AbstrConsumable.isConsumed && Random.value < 0.05f && Submersion > 0.5f && grabbedBy.Count == 0)
			{
				foreach (var absC in room.abstractRoom.creatures)
				{
					if (absC.creatureTemplate.type == CreatureTemplate.Type.JetFish &&
						absC.realizedCreature is JetFish jf && !jf.dead)
					{
						WorldCoordinate fruitCoord = room.GetWorldCoordinate(firstChunk.pos);
						bool isReachable = jf.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord) ||
										   jf.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord + new IntVector2(0, -1)) ||
										   jf.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord + new IntVector2(0, -2));
						float threatLevel = jf.abstractCreature.abstractAI.RealAI.threatTracker.ThreatOfArea(fruitCoord, true);

						if (isReachable && threatLevel < 0.55f)
						{
							if (jf.AI.goToFood == null)
							{
								jf.AI.goToFood = this;
								break;
							}
						}
					}
				}
			}

			if (base.firstChunk.ContactPoint.y != 0) rotationSpeed = (rotationSpeed * 2f + base.firstChunk.vel.x * 5f) / 3f;
			if (attachedStalk != null && attachedStalk.fruit == this && grabbedBy.Count == 0)
			{
				foreach (var obj in room.updateList)
				{
					if (obj is not HookerPlantVine vine) continue;
					if (vine.graphic == null) continue;

					foreach (var stalk in vine.graphic.stalks)
					{
						if (stalk.fruit != this) continue;

						float maxSwingDistance = attachedStalk.length * 0.8f;
						Vector2 toAttach = vine.graphic.GetStalkTipPos(stalk, 1f) - firstChunk.pos;
						float currentDistance = toAttach.magnitude;

						if (currentDistance > maxSwingDistance)
						{
							Vector2 pullDir = toAttach.normalized;
							float pullStrength = (currentDistance - maxSwingDistance) * 0.2f;
							firstChunk.vel += pullDir * pullStrength;
							firstChunk.vel *= 0.95f;
						}

						firstChunk.vel += Custom.RNV() * 0.05f;
						firstChunk.vel *= 0.98f;
						rotation = Custom.DirVec(firstChunk.pos, vine.graphic.GetStalkTipPos(stalk, 1f));
						break;
					}
				}
			}

			if (firstChunk.ContactPoint.y < 0)
			{
				rotation = (rotation - Custom.PerpendicularVector(rotation) * 0.1f * firstChunk.vel.x).normalized;
				firstChunk.vel.x *= 0.5f;
			}
			if (grabbedBy.Count == 0 && firstChunk.ContactPoint.y != 0)
			{
				firstChunk.vel *= 0.4f;
				if (firstChunk.vel.magnitude < 1f) firstChunk.vel = Vector2.zero;
			}

			if (light != null)
			{
				float moveMultiplier = 1f;
				if (firstChunk.vel.magnitude > 6f && grabbedBy == null)
				{
					moveMultiplier = Mathf.Lerp(1f, 3f, firstChunk.vel.magnitude / 6f);
				}

				light.setAlpha = (mode == Mode.Thrown ? Mathf.Lerp(0.7f, 1f, UnityEngine.Random.value) : 0.5f) * (1f - 0.6f * LightIntensity) * moveMultiplier;
				light.setRad = Mathf.Max(flashRad, (mode == Mode.Thrown ? Mathf.Lerp(50f, 150f, UnityEngine.Random.value) : 60f) * (1f + LightIntensity * 2f)) * moveMultiplier;
				light.color = color;
				light.setPos = firstChunk.pos;

				if (light.slatedForDeletetion || light.room != room) light = null;
			}
			else if (room.Darkness(firstChunk.pos) > 0.3f || mode == Mode.Thrown)
			{
				float minDarkness = (mode == Mode.Thrown) ? 0.1f : 0.5f;
				if (room.Darkness(firstChunk.pos) > minDarkness)
				{
					light = new LightSource(firstChunk.pos, environmentalLight: false, color, this);
					room.AddObject(light);
				}
			}

			bool flag = false;
			if (beingSwallowedOrEaten && grabbedBy[0].grabber is Player player)
			{
				int num3 = -1;
				for (int k = 0; k < 2; k++)
				{
					if (player.grasps[k] != null && player.grasps[k].grabbed is HookerPlantFruit)
					{
						num3 = k;
						break;
					}
				}

				if (num3 > -1 && player.grasps[num3] != null && player.grasps[num3].grabbed == this)
				{
					flag = true;
				}
			}

			swallowed = Custom.LerpAndTick(swallowed, flag ? 1f : 0f, 0.5f, 0.05f);
		}

		public void FullyDetach(bool consumed)
		{
			if (attachedStalk != null)
			{
				attachedStalk.fruit = null;
				attachedStalk.regenCyclesLeft = Random.Range(2, 5);
				attachedStalk = null;
			}
			if (abstractPhysicalObject is HookerPlantFruitAbstract abs)
			{
				abs.shouldBeAttached = false;
				if (consumed) abs.Consume();
			}
		}

		private void UpdateFireSystem()
		{
			CheckIfAlone();
			EnsureFireLight();

			if (firstChunk.vel.magnitude > 3f)
			{
				float movementPenalty = firstChunk.vel.magnitude / 5f;
				fireCharge = Mathf.Max(0f, fireCharge - movementPenalty);
			}
			else fireCharge = Mathf.Max(0f, fireCharge - 0.15f);

			string regionName = room?.game?.world?.region?.name;
			string subregionName = room?.abstractRoom?.subregionName;
			string roomName = room?.abstractRoom?.name;
			var campaign = room?.game?.StoryCharacter;
			var blizzard = room?.roomSettings?.DangerType == DLCSharedEnums.RoomRainDangerType.Blizzard;
			bool underCeiling = false;
			IntVector2 tilePos = room.GetTilePosition(firstChunk.pos);
			for (int y = tilePos.y; y < room.TileHeight; y++) if (room.GetTile(tilePos.x, y).Solid) underCeiling = true;

			if (room != null && attachedStalk != null && attachedStalk.fruit == this && !underCeiling && room.Darkness(firstChunk.pos) < 0.375f)
			{
				float sunlightBonus = 0.2f;
				fireCharge = Mathf.Min(maxFireCharge, fireCharge + sunlightBonus);
			}

			if (((regionName == "CC" && subregionName == "Forgotten Conduit") || regionName == "OE"
			 || (regionName == "LF" && (campaign == MoreSlugcatsEnums.SlugcatStatsName.Saint && campaign == DiversityEnums.SlugcatStatsName.Descendant))
			 || (regionName == "GW" && SlugBase.Features.GameFeatures.WorldState.Equals(SlugcatStats.Timeline.Saint))
			 || regionName == "HR" || (regionName == "SS" && subregionName == "Recursive Transform Array")
			 || regionName == "MS" || regionName == "MS_HEART"
			 || regionName == "WARA" || regionName == "WARE" || regionName == "WBLA"
			 || regionName == "WORA" || regionName == "WSKB" || regionName == "WTDA") && !blizzard)
			{
				fireLightChargeBonus = 1f;
			}

			if (abstractPhysicalObject is HookerPlantFruitAbstract abs)
			{
				abs.fireCharge = fireCharge;
				abs.hasBlueFire = hasBlueFire;
			}

			if (fireLight != null)
			{
				float chargeFactor = fireCharge / maxFireCharge;
				fireLight.setPos = firstChunk.pos;
				fireLight.setRad = Mathf.Lerp(50f, 200f, chargeFactor);
				fireLight.setAlpha = Mathf.Lerp(0.2f, 0.9f, chargeFactor);
				float pulseSpeed = Mathf.Lerp(0.01f, 2f, chargeFactor);
				float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.15f;
				fireLight.setRad *= pulse;
				fireLight.setAlpha *= pulse * 0.5f;
			}

			for (int i = activeFires.Count - 1; i >= 0; i--)
			{
				if (activeFires[i].slatedForDeletetion || activeFires[i].room != room)
				{
					activeFires.RemoveAt(i);
				}
			}
		}

		private Color GetFireSpriteColor()
		{
			if (room != null && room.abstractRoom != null) return BoxWormGraphics.BaseColor(room);
			return new Color(0.3f, 0.6f, 1f);
		}

		private void LureFireSprites()
		{
			spriteLureCounter--;
			lureCooldown = Mathf.Max(0, lureCooldown - 1);

			if (spriteLureCounter <= 0 && room != null && room.abstractRoom?.creatures != null)
			{
				bool foundSprite = false;
				bool anySpritesAttracted = false;

				foreach (var abstractCreature in room.abstractRoom.creatures)
				{
					var fireSprite = abstractCreature.realizedCreature as FireSprite;
					if (fireSprite == null) continue;
					if (!CanBeAttractedToFruit(fireSprite, this)) continue;

					float distance = Vector2.Distance(fireSprite.firstChunk.pos, firstChunk.pos);
					float actualAggroRadius = isCompletelyAlone ? spriteAggroRadius * 1.5f : spriteAggroRadius;

					if (distance > actualAggroRadius) continue;
					if (!room.VisualContact(fireSprite.firstChunk.pos, firstChunk.pos)) continue;

					SetSpriteInterest(abstractCreature, true);
					anySpritesAttracted = true;

					if (isCompletelyAlone)
					{
						AggressivelyAttractFireSprite(fireSprite);
					}
					else
					{
						Vector2 targetPos = firstChunk.pos;
						AttractToPosition(fireSprite, targetPos);
					}

					if (distance < spriteChargeRadius)
					{
						ChargeFromFireSprite(fireSprite, distance);
						foundSprite = true;

						if (distance < spriteMaxChargeDistance)
						{
							AddFireCharge(30f);
							CreateChargingEffects(fireSprite.firstChunk.pos);
							lureCooldown = Random.Range(20, 60);
						}
					}
				}

				UpdateInterestedSpritesList();

				if (isCompletelyAlone && anySpritesAttracted)
				{
					spriteLureCounter = Random.Range(20, 40);
				}
				else if (foundSprite)
				{
					spriteLureCounter = Random.Range(40, 80);
				}
				else
				{
					spriteLureCounter = Random.Range(120, 240);
				}
			}
		}

		private void CheckIfAlone()
		{
			if (room == null || room.abstractRoom?.creatures == null)
			{
				isCompletelyAlone = false;
				return;
			}

			bool foundOtherCreatures = false;
			foreach (var absC in room.abstractRoom.creatures)
			{
				var creature = absC.realizedCreature;
				if (creature == null || creature.dead || creature.slatedForDeletetion) continue;
				if (creature is FireSprite) continue;

				float distance = Vector2.Distance(firstChunk.pos, creature.mainBodyChunk.pos);
				if (distance < spriteAggroRadius)
				{
					foundOtherCreatures = true;
					break;
				}
			}

			if (!foundOtherCreatures && room.game.Players != null)
			{
				foreach (var player in room.game.Players)
				{
					if (player != null && player.realizedCreature != null && !player.realizedCreature.dead && !player.realizedCreature.slatedForDeletetion)
					{
						float distance = Vector2.Distance(firstChunk.pos, player.realizedCreature.mainBodyChunk.pos);
						if (distance < spriteAggroRadius)
						{
							foundOtherCreatures = true;
							break;
						}
					}
				}
			}

			isCompletelyAlone = !foundOtherCreatures && grabbedBy.Count == 0;
		}

		private void AggressivelyAttractFireSprite(FireSprite fireSprite)
		{
			Vector2 toFruit = firstChunk.pos - fireSprite.firstChunk.pos;
			float distance = toFruit.magnitude;

			if (distance > 100f)
			{
				Vector2 targetPos = firstChunk.pos;
				AttractToPosition(fireSprite, targetPos);
				float pullStrength = Mathf.Lerp(0.5f, 2f, Mathf.InverseLerp(500f, 100f, distance));
				fireSprite.firstChunk.vel += toFruit.normalized * pullStrength * 0.1f;
			}
			else if (distance > spriteMaxChargeDistance)
			{
				Vector2 orbitPos = firstChunk.pos + Custom.RotateAroundOrigo(toFruit, 45f);
				AttractToPosition(fireSprite, orbitPos);
				float pullStrength = Mathf.Lerp(1f, 3f, Mathf.InverseLerp(100f, spriteMaxChargeDistance, distance));
				fireSprite.firstChunk.vel += toFruit.normalized * pullStrength * 0.15f;
			}
			else
			{
				Vector2 closePos = firstChunk.pos + Custom.RNV() * spriteMaxChargeDistance * 0.5f;
				AttractToPosition(fireSprite, closePos);
			}

			if (fireSprite.abstractCreature?.abstractAI?.RealAI?.threatTracker != null)
			{
				WorldCoordinate fruitCoord = room.GetWorldCoordinate(firstChunk.pos);
				fireSprite.abstractCreature.abstractAI.RealAI.threatTracker.AddThreatPoint(null, fruitCoord, -1f);
			}
		}

		private void ChargeFromFireSprite(FireSprite fireSprite, float distance)
		{
			float chargeMultiplier = 1f - (distance / spriteChargeRadius);
			float chargeAmount = 10f * chargeMultiplier;

			if (distance < spriteMaxChargeDistance)
			{
				chargeAmount += 20f;
				if (Random.value < 0.3f) CreateChargingEffects(fireSprite.firstChunk.pos);
			}

			AddFireCharge(chargeAmount);
			lastFireSpriteInteractionTime = Time.time;
		}

		private void CreateChargingEffects(Vector2 spritePos)
		{
			if (room == null) return;

			Vector2 midPoint = Vector2.Lerp(firstChunk.pos, spritePos, 0.5f);

			for (int i = 0; i < 3; i++)
			{
				room.AddObject(new Spark(midPoint + Custom.RNV() * Random.value * 10f, Custom.RNV() * Random.value * 5f, GetFireSpriteColor(), null, 5, 20));
			}

			room.AddObject(new Explosion.ExplosionLight(midPoint, 100f, 0.7f, 5, GetFireSpriteColor()));

			if (Random.value < 0.5f) room.AddObject(new ShockWave(midPoint, 30f, 0.05f, 3));

			room.PlaySound(SoundID.MENU_Error_Ping, firstChunk.pos, 0.5f, 2.5f);
		}

		public void AddFireCharge(float amount)
		{
			float oldCharge = fireCharge;
			fireCharge = Mathf.Min(maxFireCharge, fireCharge + amount + fireLightChargeBonus);

			if (fireCharge > 50f && !hasBlueFire)
			{
				hasBlueFire = true;
				fireLight = new LightSource(firstChunk.pos, false, GetFireSpriteColor(), this);
				fireLight.affectedByPaletteDarkness = 0f;
				fireLight.flat = true;
				room.AddObject(fireLight);

				Plugin.Logger?.LogDebug($"FireLight created! Charge: {fireCharge}");
			}

			if (fireLight != null)
			{
				float chargeFactor = fireCharge / maxFireCharge;
				fireLight.setPos = firstChunk.pos;
				fireLight.setRad = Mathf.Lerp(50f, 250f, chargeFactor);
				fireLight.setAlpha = Mathf.Lerp(0.1f, 0.6f, chargeFactor);
			}
		}

		public static bool CanBeAttractedToFruit(FireSprite fireSprite, HookerPlantFruit fruit)
		{
			if (fireSprite == null || fireSprite.dead || fireSprite.slatedForDeletetion || fireSprite.room == null)
			{
				if (Time.frameCount % 120 == 0) Plugin.Logger?.LogDebug("CanBeAttracted: fireSprite is null or dead");
				return false;
			}

			WorldCoordinate fruitCoord = fireSprite.room.GetWorldCoordinate(fruit.firstChunk.pos);

			if (fireSprite.abstractCreature?.abstractAI?.RealAI is FireSpriteAI ai)
			{
				if (ai.behavior == FireSpriteAI.Behavior.Helping) return false;
				if (ai.behavior == FireSpriteAI.Behavior.AvoidDanger) return false;

				if (ai.threatTracker != null)
				{
					float threatLevel = ai.threatTracker.ThreatOfArea(fruitCoord, true);
					if (threatLevel > 0.95f) return false;
					return true;
				}

				return true;
			}

			return false;
		}

		public static void AttractToPosition(FireSprite fireSprite, Vector2 position)
		{
			if (fireSprite.abstractCreature?.abstractAI?.RealAI is FireSpriteAI ai)
			{
				var threatPos = new WorldCoordinate(fireSprite.room.abstractRoom.index, (int)(position.x / 20f), (int)(position.y / 20f), -1);
				ai.SetDestination(threatPos);
			}
		}

		private void SetSpriteInterest(AbstractCreature sprite, bool interested)
		{
			if (spriteInterest.ContainsKey(sprite)) spriteInterest[sprite] = interested;
			else spriteInterest.Add(sprite, interested);
		}

		private void UpdateInterestedSpritesList()
		{
			interestedSprites.Clear();

			if (spriteInterest == null) return;

			foreach (var kvp in spriteInterest)
			{
				if (kvp.Key?.realizedCreature is FireSprite fireSprite && fireSprite != null && !fireSprite.dead && !fireSprite.slatedForDeletetion && kvp.Value)
				{
					interestedSprites.Add(fireSprite);
				}
			}

			var keysToRemove = new List<AbstractCreature>();
			foreach (var kvp in spriteInterest) if (kvp.Key?.realizedCreature == null || kvp.Key.realizedCreature.slatedForDeletetion) keysToRemove.Add(kvp.Key);
			foreach (var key in keysToRemove) if (key != null) spriteInterest.Remove(key);
		}

		private void ScareDarkCreatures()
		{
			if (room == null || room.abstractRoom?.creatures == null) return;
			foreach (var absC in room.abstractRoom.creatures)
			{
				var crit = absC.realizedCreature;
				if (crit == null || crit.dead || crit.slatedForDeletetion) continue;
				if (!HelpingHand.HelperMethods.ThreatAsesser.IsDark(absC)) continue;
				if (crit.mainBodyChunk == null) continue;
				if (firstChunk == null) continue;

				float dist = Vector2.Distance(firstChunk.pos, crit.mainBodyChunk.pos);
				float scareRadius = hasBlueFire ? 200f : 100f;
				float scareMultiplier = hasBlueFire ? 2f : 1f;

				if (dist < scareRadius)
				{
					Vector2 fleeDir = Custom.DirVec(firstChunk.pos, crit.mainBodyChunk.pos);
					float proximityFactor = Mathf.InverseLerp(scareRadius, scareRadius * 0.3f, dist);
					float fireBonus = hasBlueFire ? Mathf.Lerp(1f, 3f, fireCharge / maxFireCharge) : 1f;
					float scareStrength = proximityFactor * scareMultiplier * fireBonus * 8f;

					if (crit.mainBodyChunk != null) crit.mainBodyChunk.vel += fleeDir * scareStrength;

					if (hasBlueFire && absC.abstractAI.RealAI != null && absC.abstractAI.RealAI.threatTracker != null)
					{
						WorldCoordinate fruitCoord = new WorldCoordinate(room.abstractRoom.index, (int)(firstChunk.pos.x / 20f), (int)(firstChunk.pos.y / 20f), -1);
						absC.abstractAI.RealAI.threatTracker.AddThreatPoint(null, fruitCoord, 2f * fireBonus);
					}
				}
			}
		}

		private void EnsureFireLight()
		{
			if (!hasBlueFire || fireCharge <= 50f || room == null)
			{
				fireLight?.Destroy();
				fireLight = null;
				return;
			}

			if (fireLight == null)
			{
				fireLight = new LightSource(firstChunk.pos, false, GetFireSpriteColor(), this);
				fireLight.affectedByPaletteDarkness = 0f;
				fireLight.flat = true;
				room.AddObject(fireLight);
			}
		}

		public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			sLeaser.sprites = new FSprite[3];
			sLeaser.sprites[0] = new FSprite("Pebble5");
			TriangleMesh.Triangle[] tris = new TriangleMesh.Triangle[1] { new TriangleMesh.Triangle(0, 1, 2) };
			TriangleMesh triangleMesh = new TriangleMesh("Futile_White", tris, customColor: true);
			sLeaser.sprites[1] = triangleMesh;
			sLeaser.sprites[2] = new FSprite("Futile_White");
			sLeaser.sprites[2].scale = 2.5f;
			AddToContainer(sLeaser, rCam, null);
		}

		public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			Vector2 fruitPositionDynamic = Vector2.Lerp(firstChunk.lastPos, firstChunk.pos, timeStacker);
			float degAng = Custom.VecToDeg(Vector3.Slerp(lastRotation, rotation, timeStacker));
			if (vibrate > 0) fruitPositionDynamic += Custom.DegToVec(UnityEngine.Random.value * 360f) * 2f * UnityEngine.Random.value;

			sLeaser.sprites[0].x = fruitPositionDynamic.x - camPos.x;
			sLeaser.sprites[0].y = fruitPositionDynamic.y - camPos.y;
			sLeaser.sprites[0].rotation = degAng;
			sLeaser.sprites[2].shader = rCam.room.game.rainWorld.Shaders["FlatLightBehindTerrain"];
			sLeaser.sprites[2].x = fruitPositionDynamic.x - camPos.x;
			sLeaser.sprites[2].y = fruitPositionDynamic.y - camPos.y;
			float num = 1f;
			if (swallowed > 0f) num = 1f - swallowed * 0.25f;
			sLeaser.sprites[2].scaleX = 1.1f * num;
			sLeaser.sprites[2].scaleY = 1.1f * num;

			switch (BitesLeft)
			{
				case 3:
					sLeaser.sprites[0].scaleX = 1.2f * num;
					sLeaser.sprites[0].scaleY = 0.85f * num;
					sLeaser.sprites[0].element = Futile.atlasManager.GetElementWithName("DangleFruit0A");
					break;
				case 2:
					sLeaser.sprites[0].scaleX = 1.2f * num;
					sLeaser.sprites[0].scaleY = 0.85f * num;
					sLeaser.sprites[0].element = Futile.atlasManager.GetElementWithName("DangleFruit1A");
					break;
				case 1:
					sLeaser.sprites[0].scaleX = 1.2f * num;
					sLeaser.sprites[0].scaleY = 0.85f * num;
					sLeaser.sprites[0].element = Futile.atlasManager.GetElementWithName("DangleFruit2A");
					break;
			}

			if (mode == Mode.Thrown)
			{
				sLeaser.sprites[2].scale = 3.0f + Mathf.Sin(Time.time * 10f) * 0.5f;
				sLeaser.sprites[2].alpha = 0.7f;

				sLeaser.sprites[1].isVisible = true;
				Vector2 tailPositionDynamic = Vector2.Lerp(tailPos, firstChunk.lastPos, timeStacker);
				Vector2 distBetwTailFruit = Custom.PerpendicularVector((fruitPositionDynamic - tailPositionDynamic).normalized);
				(sLeaser.sprites[1] as TriangleMesh).MoveVertice(0, fruitPositionDynamic + distBetwTailFruit * 3f - camPos);
				(sLeaser.sprites[1] as TriangleMesh).MoveVertice(1, fruitPositionDynamic - distBetwTailFruit * 3f - camPos);
				(sLeaser.sprites[1] as TriangleMesh).MoveVertice(2, tailPositionDynamic - camPos);
				(sLeaser.sprites[1] as TriangleMesh).verticeColors[2] = color;
			}
			else
			{
				sLeaser.sprites[2].scale = 2.5f;
				sLeaser.sprites[2].alpha = 0.5f;
				sLeaser.sprites[1].isVisible = false;
			}

			if (slatedForDeletetion || room != rCam.room) sLeaser.CleanSpritesAndRemove();
		}

		public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			sLeaser.sprites[0].color = new Color(1f, 1f, 1f);
			sLeaser.sprites[2].color = color;
		}

		public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			if (newContatiner == null) newContatiner = rCam.ReturnFContainer("Items");
			newContatiner.AddChild(sLeaser.sprites[1]);
			newContatiner.AddChild(sLeaser.sprites[0]);
			rCam.ReturnFContainer("Water").AddChild(sLeaser.sprites[2]);
		}

		public override void Destroy()
		{
			interestedSprites?.Clear();
			spriteInterest?.Clear();

			if (fireLight != null)
			{
				fireLight.Destroy();
				fireLight = null;
			}

			foreach (var fireSprite in activeFires) if (fireSprite != null && !fireSprite.slatedForDeletetion) fireSprite.Destroy();
			activeFires?.Clear();

			base.Destroy();
		}
	}
}