using BepInEx.Logging;
using Menu;
using RWCustom;
using SlugBase.SaveData;
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using static Creature;
using static PhysicalObject;

namespace Diversity
{
	public static class PlayerEx
	{
		public static PlayerEx.Cat GetCat(this Player player)
		{
			if (player == null) return null;
			try
			{
				return PlayerEx.Slugcat.GetValue(player, _ => new PlayerEx.Cat());
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error getting cat for player: {ex.Message}");
				return null;
			}
		}

		internal static readonly ConditionalWeakTable<Player, PlayerEx.Cat> Slugcat = new();
		internal static readonly ConditionalWeakTable<Player, StrongBox<int>> rightLeft = new ConditionalWeakTable<Player, StrongBox<int>>();
		public class Cat
		{
			public Cat() { this.burningCat = Mathf.Pow(Mathf.Sin(this.burningCat * 3.1415927f), 0.4f); }

			public Player player;
			public PlayerGraphics pGraphics;

			public LightsTail tailGlow;
			public LightsCheeks cheekGlow;
			public SparklerQuills quills;
			public SparklerTentacles tentacles;
			public SparklerTentaclesManager tentacleManager;
			public SilkNeedle silkNeedle;

			public LightSource flareLight;
			public LightSource holyExtraLight;
			public LightSource holyGlow;
			public LightSource waterLight;
			public LightSource ghostLight;
			public LightSource impressLight;

			public ChunkDynamicSoundLoop attuneLoop;
			public ChunkDynamicSoundLoop VoidSpaceAmbienceLoop;
			public ChunkDynamicSoundLoop thrusterJetSoundLoop;
			public ShockWave Wave;
			public GhostRipple Ripple;
			public MartyrGlowGraphics martyrGlowGraphics;
			public EnergyBulb energyBulb;

			public Creature grabbingCreature = null;
			public SilkNeedle needle;

			public SmokeSystems.KillerGas activeGas;
			public SmokeSystems.SlowDownSmoke ClnSlowFallSmoke;

			public Vector2 flickerDir;
			public Vector2 lastFlickerDir;

			public Color LightColor;
			public Color NullColor;
			public Color bodyColor;
			public Color speckleColor;
			public Color glowColor;

			public int ghostSoundCooldown;
			public int ChargesAvailable;
			public int CheekRingStart;
			public int TailFlareStart;
			public int TailGlowStart;
			public int numberOfSprites;
			public int startSprite;
			public int endSprite;
			public int timesSaved;
			public int ClnOverheatSmokeCounter;
			public int JumpAttempts;
			public int MaxJumpAttempts = 4;
			public const int ticksToFlip = 10;
			public int[] switchTimer = new int[32];
			public readonly int[] flipTimer = new int[32];
			public int needleAmount = 5;
			public int maxNeedleAmount = 5;
			public int needleRegenTimer = 0;

			public float ghostAmbientVolume;
			public float burningCat;
			public float deliciousness;
			public float lastFlashAlpha;
			public float flashAplha;
			public float flashRad;
			public float holyLightAlpha;
			public float holyLightRad;
			public float holyExtraLightAlpha;
			public float holyExtraLightRad;
			public float ghostLightAlpha;
			public float ghostLightRad;
			public float holyGlowAlpha;
			public float holyGlowRad;
			public float waterLightAlpha;
			public float waterLightRad;
			public float lastFlashRad;
			public float MaxPyroCharges = 5f;
			public float MaxPoisonCharges = 6f;
			public float MaxBlowCharges = 10f;
			public float blowCharges;
			public float gasCharges;
			public float pyroCharges;
			public float poisonCharges;
			public float MaxGasCharges = 20f;
			public float ClnSuperjumpCountdown;
			public float ClnChompCountdown;
			public float ClnGasCountdown;
			public float ClnHungerCountdown;
			public float ClnBoostHeat;
			public float ClnOverheatCounter;
			public float ClnElectricFieldTimer;
			public float ClnSlowFallTimer;
			public float ClnLastBoostTime;
			public float PyrojumpCountdown;
			public float TnkAllergyCount;
			public float TnkCraftCountdown;
			public float MrtFreezeCountdown;
			public float MrtAttunementCountdown;
			public float MrtBiteCountdown;
			public float MrtAttunementDuration;
			public float MtrSwimForce;
			public float MrtGlideDuration;
			public float MrtShockTimer;
			public float MtrJumpCooldown;
			public float currentTimeWall = 0f;
			public readonly float CeilCrawlDuration = 0.2f;
			public float CeilCrawlStartTime { get; set; } = 0f;
			public float struggleTimer = 0f;
			public float stunCooldown = 0f;
			public float[] needleCooldowns = new float[5];
			public float throwHoldTimer = 0f;
			public float impressDuration;

			public bool ghostAmbienceFadingOut;
			public bool didSuperjump = false;
			public bool didFeelhunger = false;
			public bool didEmitgas = false;
			public bool didPyrojump = false;
			public bool CanSuperjump = false;
			public bool CanPyrojump = false;
			public bool CanEmitgas = false;
			public bool CanUseThrusters = false;
			public bool ClnIsSlowingFall = false;
			public bool ClnShouldEmitEffects = false;
			public bool ClnIsElectricFieldActive = false;
			public bool ClnCriticalReached = false;
			public bool CanFreeze = false;
			public bool tailinit = false;
			public bool tinkererExhausted = false;
			public bool useFuelInsteadOfSwallow = true;
			public bool charged = false;
			public bool biting = false;
			public bool poisonBiting = false;
			public bool attuned = false;
			public bool readyToAttune = false;
			public bool jumpPressed = false;
			public bool IsCeilCrawling = false;
			public bool IsWallCrawling = false;
			public bool[] switchMode = new bool[32];
			public bool isGrabbed = false;
			public bool canProduceNeedles => CanProduceNeedles();

			private bool CanProduceNeedles()
			{
				for (int i = 0; i < needleCooldowns.Length; i++) if (needleCooldowns[i] <= 0f) return true;
				return false;
			}
		}
	}

	public static class LanternMouseEatFruitPatches
	{
		public static void Apply()
		{
			try
			{
				On.MouseAI.Update += (orig, self) =>
				{
					orig(self);

					if (self.mouse?.room == null) return;

					var data = GetMouseData(self.mouse);
					if (self.mouse.Consious && !self.mouse.carried && !self.mouse.Sleeping && self.mouse.room != null)
					{
						HandleFruitBehavior(self.mouse, data);
					}

					if (data.eatCooldown > 0)
					{
						data.eatCooldown--;
						return;
					}

					if (data.targetFruit == null || data.targetFruit.slatedForDeletetion)
					{
						data.targetFruit = FindNearestFruit(self.mouse);
						return;
					}
				};
				On.LanternMouse.Act += LanternMouse_Act;
				On.LanternMouse.Grabbed += LanternMouse_Grabbed;
				On.LanternMouse.Violence += LanternMouse_Violence;

				Plugin.Logger?.LogDebug("LanternMouse fruit eating patches applied");
			}
			catch (Exception ex)
			{
				Plugin.Logger?.LogError($"Failed to apply patches: {ex}");
			}
		}

		private static ConditionalWeakTable<LanternMouse, MouseFruitData> mouseFruitData = new();

		private class MouseFruitData
		{
			public HookerPlantFruit targetFruit;
			public int eatCooldown;
			public int eatCounter;
			public int biteDelay;
			public int biteAnimationCounter;
			public bool isHoldingFruit;
			public bool wasInterrupted;
		}

		private static void LanternMouse_Act(On.LanternMouse.orig_Act orig, LanternMouse self)
		{
			var data = GetMouseData(self);

			if (data.isHoldingFruit && data.targetFruit != null)
			{
				HoldFruitBehavior(self, data);
				return;
			}

			orig(self);

			if (self.Consious && !self.carried && !self.Sleeping && self.AI != null &&
				self.AI.behavior != MouseAI.Behavior.Flee && self.AI.behavior != MouseAI.Behavior.EscapeRain) TryFindFruit(self, data);
		}

		private static void LanternMouse_Grabbed(On.LanternMouse.orig_Grabbed orig, LanternMouse self, Grasp grasp)
		{
			var data = GetMouseData(self);
			ReleaseFruit(self, data);
			orig(self, grasp);
		}

		private static void LanternMouse_Violence(On.LanternMouse.orig_Violence orig, LanternMouse self, BodyChunk source,
			Vector2? directionAndMomentum, BodyChunk hitChunk, Appendage.Pos hitAppendage, DamageType type, float damage, float stunBonus)
		{
			var data = GetMouseData(self);
			ReleaseFruit(self, data);
			orig(self, source, directionAndMomentum, hitChunk, hitAppendage, type, damage, stunBonus);
		}

		private static MouseFruitData GetMouseData(LanternMouse mouse)
		{
			if (!mouseFruitData.TryGetValue(mouse, out var data))
			{
				data = new MouseFruitData();
				mouseFruitData.Add(mouse, data);
			}
			return data;
		}

		private static void HandleFruitBehavior(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null || data.targetFruit.slatedForDeletetion || data.targetFruit.room != mouse.room)
			{
				TryFindFruit(mouse, data);
				if (data.targetFruit == null) return;
			}

			float distanceToFruit = Vector2.Distance(mouse.mainBodyChunk.pos, data.targetFruit.firstChunk.pos);

			if (!data.isHoldingFruit)
			{
				if (distanceToFruit < 40f && mouse.room.VisualContact(mouse.mainBodyChunk.pos, data.targetFruit.firstChunk.pos))
				{
					GrabFruit(mouse, data);
				}
				else if (distanceToFruit > 30f)
				{
					MoveTowardsFruit(mouse, data);
				}
			}
			else
			{
				HoldFruitBehavior(mouse, data);

				if (data.biteAnimationCounter <= 0) BiteFruit(mouse, data);
				else data.biteAnimationCounter--;
			}
		}

		private static void TryFindFruit(LanternMouse mouse, MouseFruitData data)
		{
			if (mouse.room == null || mouse.AI?.threatTracker == null) return;

			float closestDistance = float.MaxValue;
			HookerPlantFruit closestFruit = null;
			WorldCoordinate mouseCoord = mouse.room.GetWorldCoordinate(mouse.mainBodyChunk.pos);
			float threatLevel = mouse.AI.threatTracker.ThreatOfArea(mouseCoord, true);

			if (threatLevel > 0.7f) return;

			for (int i = 0; i < mouse.room.physicalObjects.Length; i++)
			{
				foreach (PhysicalObject obj in mouse.room.physicalObjects[i])
				{
					if (obj is HookerPlantFruit fruit && fruit.BitesLeft > 0 && !fruit.grabbedBy.Any() && fruit.room == mouse.room)
					{
						WorldCoordinate fruitCoord = mouse.room.GetWorldCoordinate(fruit.firstChunk.pos);
						float fruitThreat = mouse.AI.threatTracker.ThreatOfArea(fruitCoord, true);

						if (fruitThreat < 0.3f)
						{
							float dist = Vector2.Distance(mouse.mainBodyChunk.pos, fruit.firstChunk.pos);
							if (dist < closestDistance && dist < 400f)
							{
								closestDistance = dist;
								closestFruit = fruit;
							}
						}
					}
				}
			}

			if (closestFruit != null)
			{
				data.targetFruit = closestFruit;
				data.wasInterrupted = false;
				mouse.specialMoveCounter = 0;
				mouse.sitting = false;
			}
		}

		static HookerPlantFruit FindNearestFruit(LanternMouse mouse)
		{
			float bestDist = float.MaxValue;
			HookerPlantFruit best = null;

			foreach (var list in mouse.room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is HookerPlantFruit fruit && !fruit.slatedForDeletetion)
					{
						float d = Vector2.Distance(
							mouse.mainBodyChunk.pos,
							fruit.firstChunk.pos
						);

						if (d < bestDist)
						{
							bestDist = d;
							best = fruit;
						}
					}
				}
			}
			return best;
		}

		private static void MoveTowardsFruit(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null) return;

			Vector2 direction = Custom.DirVec(mouse.mainBodyChunk.pos, data.targetFruit.firstChunk.pos);

			mouse.AI.behavior = MouseAI.Behavior.Hunt;
			mouse.mainBodyChunk.vel += direction * 2.5f * mouse.runSpeed;
			mouse.bodyChunks[1].vel -= direction * 1f * mouse.runSpeed;
			mouse.profileFac = Mathf.Clamp(direction.x, -1f, 1f);
			mouse.sitting = false;
		}

		private static void GrabFruit(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null) return;

			data.isHoldingFruit = true;
			data.biteDelay = UnityEngine.Random.Range(20, 40);
			data.biteAnimationCounter = data.biteDelay;
			data.wasInterrupted = false;

			mouse.room.PlaySound(SoundID.Slugcat_Pick_Up_Flare_Bomb, mouse.mainBodyChunk, false, 0.7f, 1.2f);
			mouse.mainBodyChunk.vel *= 0.5f;
			mouse.bodyChunks[1].vel *= 0.5f;
		}

		private static void HoldFruitBehavior(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null || data.targetFruit.slatedForDeletetion)
			{
				ReleaseFruit(mouse, data);
				return;
			}

			Vector2 holdPos = mouse.mainBodyChunk.pos + new Vector2(mouse.profileFac * 12f, 8f);
			data.targetFruit.firstChunk.vel += (holdPos - data.targetFruit.firstChunk.pos) * 0.2f;
			mouse.mainBodyChunk.vel *= 0.85f;
			mouse.bodyChunks[1].vel *= 0.85f;
			// Need to make the arms hold the fruit here
			mouse.sitting = true;
		}

		private static void BiteFruit(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null || data.targetFruit.BitesLeft <= 0)
			{
				EatComplete(mouse, data);
				return;
			}

			float threatFactor = mouse.AI?.threatTracker?.Utility() ?? 0f;
			data.biteDelay = Mathf.RoundToInt(Mathf.Lerp(80f, 20f, threatFactor));
			data.biteAnimationCounter = data.biteDelay;

			if (mouse.graphicsModule is MouseGraphics graphics)
			{
				graphics.head.vel += Custom.DirVec(graphics.head.pos, data.targetFruit.firstChunk.pos) * 18f;
				graphics.head.pos += Custom.DirVec(graphics.head.pos, data.targetFruit.firstChunk.pos) * 4f;
				mouse.voiceCounter = 5;
			}

			data.targetFruit.BitByCreature(null, true);
			mouse.room.PlaySound(SoundID.Slugcat_Bite_Dangle_Fruit, mouse.mainBodyChunk);

			for (int i = 0; i < 3; i++)
			{
				mouse.room.AddObject(new Spark(data.targetFruit.firstChunk.pos + Custom.RNV() * 3f,
					Custom.RNV() * UnityEngine.Random.value * 3f, new Color(0.878f, 0.690f, 1f), null, 4, 12));
			}
			data.eatCooldown = 40;
			if (data.targetFruit.BitesLeft <= 0) EatComplete(mouse, data);
		}

		private static void EatComplete(LanternMouse mouse, MouseFruitData data)
		{
			if (data.targetFruit == null) return;

			if (mouse.State != null)
			{
				mouse.State.battery = 1000;
			}

			mouse.room.PlaySound(SoundID.Slugcat_Eat_Dangle_Fruit, mouse.mainBodyChunk);
			mouse.room.AddObject(new Explosion.ExplosionLight(data.targetFruit.firstChunk.pos, 80f, 1f, 15, new Color(0.878f, 0.690f, 1f)));

			for (int i = 0; i < 8; i++)
			{
				mouse.room.AddObject(new Spark(data.targetFruit.firstChunk.pos,
					Custom.DegToVec(UnityEngine.Random.value * 360f) * UnityEngine.Random.value * 8f, new Color(0.878f, 0.690f, 1f), null, 6, 24));
			}

			ReleaseFruit(mouse, data);
		}

		private static void ReleaseFruit(LanternMouse mouse, MouseFruitData data)
		{
			data.isHoldingFruit = false;
			data.targetFruit = null;
			data.biteAnimationCounter = 0;
			data.wasInterrupted = true;
			mouse.sitting = false;
		}
	}

	public static class CleanerGasLogic
	{
		public static void EnsureActiveGas(Player self, bool eu)
		{
			var cat = self.GetCat();

			if (cat.ClnGasCountdown > 0f)
			{
				if (cat.activeGas == null || cat.activeGas.slatedForDeletetion || cat.activeGas.room != self.room)
				{
					var killersmoke = new SmokeSystems.KillerGas(self.room, self.bodyChunks[1].pos);
					killersmoke.rippleLayer = self.abstractCreature.rippleLayer;
					self.room.AddObject(killersmoke);

					cat.activeGas = killersmoke;
				}

				cat.activeGas.MoveTo(self.bodyChunks[1].pos, eu);
				cat.activeGas.EmitSmoke(Custom.DirVec(self.bodyChunks[0].pos, self.bodyChunks[1].pos) * 20f, 1f);

				if (UnityEngine.Random.value < 0.05f)
				{
					cat.activeGas.EmitBigSmoke(1f);
				}
			}
			else
			{
				cat.activeGas = null;
			}
		}
	}

	public enum AllergyType
	{
		GooieDuck,
		PuffBall,
		SporeCloud,
		Mushroom
	}

	public static class TinkererAllergySystem
	{
		public static void ApplyAllergy(Player self, AllergyType type, float intensity = 1f)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer) return;
			if (self == null) return;

			self.GetCat().TnkAllergyCount = Mathf.Min(1f, self.GetCat().TnkAllergyCount + AllergyIncrement(type, intensity));

			switch (type)
			{
				case AllergyType.GooieDuck:
					self.SaintStagger((int)(100 * intensity));
					self.gourmandExhausted = true;
					break;

				case AllergyType.PuffBall:
					self.SaintStagger((int)(100 * intensity));
					self.Stun((int)(40 * intensity));
					self.Regurgitate();
					self.room.PlaySound(SoundID.Slugcat_Regurgitate_Item, self.mainBodyChunk);

					self.gourmandExhausted = true;
					self.exhausted = true;
					break;

				case AllergyType.SporeCloud:
					self.SaintStagger((int)(80f * intensity));
					break;

				case AllergyType.Mushroom:
					self.mushroomCounter = 100;
					self.SaintStagger((int)(100 * intensity));
					break;
			}

			if (self.GetCat().TnkAllergyCount > 0f)
			{
				self.exhausted = true;
				self.slowMovementStun = Math.Max(self.slowMovementStun, (int)Custom.LerpMap(self.GetCat().TnkAllergyCount, 0.5f, 1f, 3f, 8f));
			}

			if (self.GetCat().TnkAllergyCount >= 0.8f)
			{
				if (UnityEngine.Random.value < 0.05f) self.Stun(UnityEngine.Random.Range(20, 40));
				if (UnityEngine.Random.value < 0.1f) self.standing = false;
			}

			if (self.GetCat().TnkAllergyCount >= 1f && !self.dead)
			{
				self.Die();
				self.room.PlaySound(SoundID.MENU_Enter_Death_Screen, self.mainBodyChunk, false, 0.5f, 1f);
			}
		}

		private static float AllergyIncrement(AllergyType type, float intensity)
		{
			return type switch
			{
				AllergyType.GooieDuck => 0.2f * intensity,
				AllergyType.PuffBall => 0.4f * intensity,
				AllergyType.SporeCloud => 0.1f * intensity,
				AllergyType.Mushroom => 0.2f * intensity,
				_ => 0f
			};
		}
	}

	public static class Savedata
	{
		public static SlugBaseSaveData CleanerData = new DeathPersistentSaveData(DiversityEnums.SlugcatStatsName.Cleaner).GetSlugBaseData();
		public static SlugBaseSaveData WorldData = new MiscWorldSaveData(DiversityEnums.SlugcatStatsName.Cleaner).GetSlugBaseData();

		public static bool GetBeatExtraEnding
		{
			get => CleanerData.TryGet<bool>("BeatExtraEnding", out bool value) && value;
		}
		public static bool GetTakenMemoryNeuron
		{
			get => CleanerData.TryGet<bool>("BeatExtraEnding", out bool value) && value;
		}
		public static void ApplyHooks()
		{
			On.DeathPersistentSaveData.ctor += DeathPersistentSaveData_ctor;
			On.MiscWorldSaveData.ctor += MiscWorldSaveData_ctor;
		}
		private static void DeathPersistentSaveData_ctor(On.DeathPersistentSaveData.orig_ctor orig, DeathPersistentSaveData self, SlugcatStats.Name slugcat)
		{
			if (slugcat == DiversityEnums.SlugcatStatsName.Cleaner)
			{
				try { InitialSaveSetupCleaner(); }
				catch (Exception exception) { Debug.LogException(exception); }
			}

			orig(self, slugcat);
		}
		private static void MiscWorldSaveData_ctor(On.MiscWorldSaveData.orig_ctor orig, MiscWorldSaveData self, SlugcatStats.Name slugcat)
		{
			try { InitialWorldSetup(); }
			catch (Exception exception) { Debug.LogException(exception); }

			orig(self, slugcat);
		}
		public static void InitialSaveSetupCleaner()
		{
			if (!CleanerData.TryGet<bool>("DidSaveSetup", out bool value))
			{
				CleanerData.Set("BeatExtraEnding", value: false);
				CleanerData.Set("DidSaveSetup", value: true);
			}
		}
		public static void InitialWorldSetup()
		{
			if (!WorldData.TryGet<bool>("DidSaveSetup", out bool value))
			{
				WorldData.Set("TakenMemoryNeuron", value: false);
				WorldData.Set("DidSaveSetup", value: true);
			}
		}
		public static void SetBeatExtraEnding(bool beat) => CleanerData.Set("BeatExtraEnding", beat);
		public static void SetTakenMemoryNeuron(bool taken) => WorldData.Set("TakenMemoryNeuron", taken);
	}

	public static class Enums
	{
		public static class Scenes
		{
			public static SlideShow.SlideShowID Pyrocat_AltOutro = new("Descendant_AltOutro", false);

			public static MenuScene.SceneID Pyrocat_AltPage = new("Descendant_AltPage", false);
		}
	}

	public class MenuIllustrationModule
	{
		public WeakReference<MenuDepthIllustration> IllustrationRef { get; set; }
		public int Index { get; }
		public Vector2 InitialPos { get; }
		public MenuIllustrationModule(MenuDepthIllustration illustration, int index)
		{
			this.IllustrationRef = new WeakReference<MenuDepthIllustration>(illustration);
			this.Index = index;
			this.InitialPos = illustration.pos;
			this.setPos = illustration.pos;
		}
		public Vector2 setPos;
		public Vector2 vel;
	}
}