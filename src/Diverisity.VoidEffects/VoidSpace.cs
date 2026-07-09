using BepInEx.Logging;
using MoreSlugcats;
using RWCustom;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Watcher;

namespace Diversity
{
	public static class VoidSpace
	{
		private static Sound.DisembodiedSoundLoop VoidSoundLoop;
		internal static int echoesVisited;
		private static int lastCleanupFrame = 0;
		private static bool soundLoopActive = false;
		private static string currentVoidRegion = null;
		private const float voidspawnSwarmRadius = 200f;

		internal static Dictionary<Player, float> VoidTimers = new();
		private static Dictionary<Player, float> lastSpawnTime = new();
		private static Dictionary<Room, float> roomVoidIntensity = new();
		private static Dictionary<Player, Vector2> swarmDirections = new();
		private static Dictionary<Player, VoidGlow> VoidGlowEffects = new();
		private static Dictionary<Player, VoidSpaceStats> VoidStats = new();
		private static Dictionary<Player, VoidSpaceState> VoidStates = new();
		private static Dictionary<Player, VoidSpaceEffect> VoidEffects = new();
		private static Dictionary<Player, List<VoidSpawn>> VoidVoidSpawns = new();
		private static Dictionary<Player, Sound.DreamLoopSound> dreamLoopSounds = new();
		private static Dictionary<Player, VoidPaletteShifter> paletteTransitions = new();
		private static Dictionary<PhysicalObject, VoidGlow> activeGlows = new();
		private static Dictionary<Room, Sound.VoidRoomData> roomData = new();
		private static Dictionary<Room, Dictionary<AmbientSound, float>> allOriginalAmbientVolumes = new();
		public static List<VoidSpawnMinion> minions = new();

		public static class Sound
		{
			internal class VoidRoomData
			{
				public Dictionary<AmbientSound, float> originalVolumes;
				public int lastAccessFrame;
			}

			public class DreamLoopSound
			{
				private Room room;
				private float volume = 0f;
				private float targetVolume = 0f;
				private float fadeSpeed = 0.02f;
				private bool active = false;
				private float pitch;
				private int soundCounter;
				private int soundInterval = 40;

				public DreamLoopSound(Room room)
				{
					this.room = room;
				}

				public void Activate()
				{
					active = true;
					targetVolume = 0.8f;
				}

				public void Deactivate()
				{
					active = false;
					targetVolume = 0f;
				}

				public void Update()
				{
					float previousVolume = volume;
					volume = Mathf.Lerp(volume, targetVolume, fadeSpeed);

					if (active || volume > 0.01f)
					{
						float pulse = Mathf.PerlinNoise(Time.time * 0.75f, 1f);
						pitch = Mathf.Clamp(pulse, 0.4f, 0.65f);

						soundCounter++;
						if (soundCounter >= soundInterval)
						{
							if (room != null && volume > 0.1f)
							{
								room.PlaySound(SoundID.MENU_Dream_LOOP, 0f, volume, pitch);
							}
							soundCounter = 0;
							soundInterval = UnityEngine.Random.Range(100, 130);
						}
					}

					if (!active && volume < 0.01f)
					{
						volume = 0f;
						soundCounter = 0;
					}
				}

				public void ForceStop()
				{
					volume = 0f;
					targetVolume = 0f;
					active = false;
					soundCounter = 0;
				}

				public bool IsActive => active || volume > 0.01f;
			}
			public class DisembodiedSoundLoop
			{
				private RainWorldGame game;
				private int soundCounter;
				private int nextSoundDelay;
				private bool active;
				private float volume = 1f;
				private DisembodiedLoopEmitter currentEmitter;
				private int soundDuration;
				private int soundTimer;
				private float fadeOutTimer;
				private bool isFadingOut;

				public DisembodiedSoundLoop(RainWorldGame game)
				{
					this.game = game;
					active = true;
					nextSoundDelay = UnityEngine.Random.Range(80, 200);
				}

				public void Update()
				{
					if (!active || game.cameras == null || game.cameras.Length == 0) return;

					if (isFadingOut)
					{
						fadeOutTimer--;
						volume = Mathf.Lerp(volume, 0f, 0.1f);
						if (currentEmitter != null) currentEmitter.volume = volume;
						if (fadeOutTimer <= 0 || volume < 0.01f)
						{
							active = false;
							if (currentEmitter != null) currentEmitter.slatedForDeletetion = true;
							return;
						}
					}

					if (currentEmitter != null && currentEmitter.slatedForDeletetion)
					{
						currentEmitter = null;
						soundTimer = 0;
					}

					if (soundTimer > 0)
					{
						soundTimer--;
						if (soundTimer < 30 && currentEmitter != null)
						{
							currentEmitter.volume = volume * ((float)soundTimer / 30f);
						}
						if (soundTimer <= 0 && currentEmitter != null)
						{
							currentEmitter.slatedForDeletetion = true;
						}
					}
					else
					{
						soundCounter++;
						if (soundCounter >= nextSoundDelay)
						{
							PlayRandomVoidSound();
							soundCounter = 0;
							nextSoundDelay = UnityEngine.Random.Range(120, 300);
						}
					}
				}

				private void PlayRandomVoidSound()
				{
					if (game.cameras[0]?.room == null) return;
					var room = game.cameras[0].room;

					float chance = UnityEngine.Random.value;
					currentEmitter = new DisembodiedLoopEmitter(room, Vector2.zero);
					room.AddObject(currentEmitter);

					if (chance < 0.95f)
					{
						room.PlaySound(SoundID.MENU_Switch_Page_In, 0f, volume * 0.6f, UnityEngine.Random.Range(0.25f, 0.3f));
						soundDuration = 40;
					}
					else if (chance < 0.92f)
					{
						room.PlaySound(SoundID.MENU_Switch_Page_In, 0f, volume * 0.6f, UnityEngine.Random.Range(0.2f, 0.25f));
						soundDuration = 60;
					}
					else if (chance < 0.89f)
					{
						room.PlaySound(SoundID.MENU_Switch_Page_In, 0f, volume * 0.6f, UnityEngine.Random.Range(0.15f, 0.2f));
						soundDuration = 80;
					}
					else if (chance < 0.8f)
					{
						room.PlaySound(SoundID.Ghost_Hunch_LOOP, 0f, volume, UnityEngine.Random.Range(0.2f, 0.3f));
						soundDuration = 120;
					}

					soundTimer = soundDuration;
					currentEmitter.volume = volume;
				}

				public void Stop()
				{
					isFadingOut = true;
					fadeOutTimer = 20;
				}
			}
			public class DisembodiedLoopEmitter : UpdatableAndDeletable
			{
				public float volume;
				public float pitch;
				public float pan;
				public int volumeGroup;
				public int lastSoundPlayingFrame;
				public bool soundStillPlaying;

				public DisembodiedLoopEmitter(Room room, Vector2 pos)
				{
					this.room = room;
					volume = 1f;
					pitch = 1f;
					pan = 0f;
					volumeGroup = 0;
					soundStillPlaying = true;
					lastSoundPlayingFrame = Time.frameCount;
				}

				public override void Update(bool eu)
				{
					base.Update(eu);
					lastSoundPlayingFrame = Time.frameCount;
				}
			}
			public class SoundMuffler
			{
				private static Dictionary<Water, float> originalWaterVolumes = new();
				private static Dictionary<DrippingSound, float> originalDripVolumes = new();

				public static void Water_Update(On.Water.orig_Update orig, Water self)
				{
					orig(self);

					if (IsAnyPlayerVoided)
					{
						if (!originalWaterVolumes.ContainsKey(self))
						{
							originalWaterVolumes[self] = self.waterSounds.Volume;
						}
						self.waterSounds.Volume = originalWaterVolumes[self] * 0.1f;
					}
					else if (originalWaterVolumes.ContainsKey(self))
					{
						self.waterSounds.Volume = originalWaterVolumes[self];
						originalWaterVolumes.Remove(self);
					}
				}

				public static void Water_ThroughSurfaceSound(On.Water.orig_ThroughSurfaceSound orig, Water self, BodyChunk chunk)
				{
					if (IsAnyPlayerVoided) return;

					orig(self, chunk);
				}

				public static void DrippingSound_Update(On.DrippingSound.orig_Update orig, DrippingSound self, bool eu)
				{
					orig(self, eu);

					if (IsAnyPlayerVoided)
					{
						if (!originalDripVolumes.ContainsKey(self))
						{
							originalDripVolumes[self] = self.soundLoop.Volume;
						}
						self.soundLoop.Volume = originalDripVolumes[self] * 0.1f;
					}
					else if (originalDripVolumes.ContainsKey(self))
					{
						self.soundLoop.Volume = originalDripVolumes[self];
						originalDripVolumes.Remove(self);
					}
				}

				public static void Water_Destroy(On.Water.orig_Destroy orig, Water self)
				{
					originalWaterVolumes.Remove(self);
					orig(self);
				}
			}

			internal static void CleanupStaleRooms()
			{
				if (Time.frameCount - lastCleanupFrame < 40) return;
				lastCleanupFrame = Time.frameCount;

				var roomsToRemove = new List<Room>();
				foreach (var kv in roomData)
				{
					var room = kv.Key;
					var data = kv.Value;
					if (room == null || room.abstractRoom == null || room.world == null || room.world.region?.name != currentVoidRegion
						|| Time.frameCount - data.lastAccessFrame > 400)
					{
						RestoreRoomAmbientSounds(room);
						roomsToRemove.Add(room);
					}
					else data.lastAccessFrame = Time.frameCount;
				}

				foreach (var room in roomsToRemove) roomData.Remove(room);
			}

			internal static void RegisterRegionAmbientSounds(World world)
			{
				if (world == null) return;
				currentVoidRegion = world.region?.name;
				foreach (var room in world.activeRooms)
				{
					if (room?.roomSettings?.ambientSounds != null)
					{
						RegisterRoomAmbientSounds(room);
					}
				}
			}

			internal static void RegisterRoomAmbientSounds(Room room)
			{
				if (room?.roomSettings?.ambientSounds == null) return;

				if (!allOriginalAmbientVolumes.ContainsKey(room))
				{
					var roomVolumes = new Dictionary<AmbientSound, float>();
					foreach (var sound in room.roomSettings.ambientSounds)
					{
						if (sound != null)
						{
							roomVolumes[sound] = sound.volume;
							sound.volume *= 0.1f;
						}
					}
					allOriginalAmbientVolumes[room] = roomVolumes;
					roomVoidIntensity[room] = 1f;
				}
			}

			internal static void ForceRestoreAllAmbientSounds()
			{
				foreach (var roomEntry in allOriginalAmbientVolumes.ToList())
				{
					var room = roomEntry.Key;
					var originalVolumes = roomEntry.Value;

					if (room?.roomSettings?.ambientSounds != null)
					{
						foreach (var soundEntry in originalVolumes)
						{
							var sound = soundEntry.Key;
							var originalVolume = soundEntry.Value;
							if (sound != null)
							{
								sound.volume = originalVolume;
							}
						}
					}
				}
				allOriginalAmbientVolumes.Clear();
				roomVoidIntensity.Clear();
			}

			internal static void RestoreRoomAmbientSounds(Room room)
			{
				if (room == null || !roomData.TryGetValue(room, out var data)) return;
				foreach (var soundEntry in data.originalVolumes)
				{
					var sound = soundEntry.Key;
					var originalVolume = soundEntry.Value;
					if (sound != null) sound.volume = originalVolume;
				}
			}

			internal static void StartVoidSoundLoop(RainWorldGame game)
			{
				if (soundLoopActive) return;
				VoidSoundLoop = new DisembodiedSoundLoop(game);
				soundLoopActive = true;
			}

			internal static void StopVoidSoundLoop()
			{
				if (VoidSoundLoop != null)
				{
					VoidSoundLoop.Stop();
					VoidSoundLoop = null;
				}
				soundLoopActive = false;
			}

			internal static void UpdateAllAmbientSounds()
			{
				var roomsToRemove = new List<Room>();
				bool hasVoidedPlayerInWorld = IsAnyPlayerVoided;

				foreach (var roomEntry in allOriginalAmbientVolumes.ToList())
				{
					var room = roomEntry.Key;
					var originalVolumes = roomEntry.Value;

					if (room == null || room.abstractRoom == null || room.world == null)
					{
						roomsToRemove.Add(room);
						continue;
					}

					float intensity = hasVoidedPlayerInWorld ? 1f : 0f;
					if (!roomVoidIntensity.ContainsKey(room))
						roomVoidIntensity[room] = intensity;
					else
						roomVoidIntensity[room] = Mathf.Lerp(roomVoidIntensity[room], intensity, 0.2f);

					foreach (var soundEntry in originalVolumes)
					{
						var sound = soundEntry.Key;
						var originalVolume = soundEntry.Value;
						if (sound != null)
						{
							float targetVolume = originalVolume * (1f - roomVoidIntensity[room] * 0.9f);
							sound.volume = Mathf.Lerp(sound.volume, targetVolume, 0.3f);
						}
					}

					if (!hasVoidedPlayerInWorld && roomVoidIntensity[room] < 0.01f)
					{
						roomsToRemove.Add(room);
					}
				}

				foreach (var room in roomsToRemove)
				{
					RestoreRoomAmbientSounds(room);
					allOriginalAmbientVolumes.Remove(room);
					roomVoidIntensity.Remove(room);
				}
			}

			internal static void UpdateExitAmbientSounds(float exitProgress)
			{
				foreach (var roomEntry in allOriginalAmbientVolumes.ToList())
				{
					var room = roomEntry.Key;
					var originalVolumes = roomEntry.Value;

					if (room == null || room.abstractRoom == null || room.world == null)
						continue;

					foreach (var soundEntry in originalVolumes)
					{
						var sound = soundEntry.Key;
						var originalVolume = soundEntry.Value;
						if (sound != null)
						{
							float targetVolume = Mathf.Lerp(sound.volume, originalVolume, exitProgress);
							sound.volume = targetVolume;
						}
					}

					if (exitProgress >= 0.99f)
					{
						RestoreRoomAmbientSounds(room);
						allOriginalAmbientVolumes.Remove(room);
						roomVoidIntensity.Remove(room);
					}
				}
			}
		}

		public static class Decorations
		{
			public static class VoidSpaceEffects
			{
				private static Dictionary<PhysicalObject, int> effectCooldowns = new Dictionary<PhysicalObject, int>();

				public static void CreatePeriodicAbsorptionEffect(PhysicalObject obj, Color color)
				{
					if (obj == null || obj.room == null) return;

					if (effectCooldowns.ContainsKey(obj))
					{
						effectCooldowns[obj]--;
						if (effectCooldowns[obj] > 0) return;
						effectCooldowns.Remove(obj);
					}

					var absorptionCircle = new EnhancedVoidSpawnAbsorptionCircle(obj.firstChunk.pos, CalculateEffectSize(obj), 40f, color, color, 1.2f, false);

					obj.room.AddObject(absorptionCircle);
					effectCooldowns[obj] = UnityEngine.Random.Range(30, 60);
				}

				private static float CalculateEffectSize(PhysicalObject obj)
				{
					float baseSize = 20f;

					if (obj is Creature creature)
					{
						float totalSize = 0f;
						foreach (var chunk in creature.bodyChunks) totalSize += chunk.rad;
						baseSize = Mathf.Clamp(totalSize * 0.5f, 15f, 80f);
					}

					return baseSize;
				}

				public static void UpdateCooldowns()
				{
					var objectsToRemove = new List<PhysicalObject>();
					foreach (var kv in effectCooldowns)
					{
						if (kv.Key == null || kv.Key.slatedForDeletetion)
						{
							objectsToRemove.Add(kv.Key);
						}
					}
					foreach (var obj in objectsToRemove)
					{
						effectCooldowns.Remove(obj);
					}
				}
			}

			internal static void InitializeEffectsForAllCameras(Player self)
			{
				if (self.room?.game?.cameras == null)
				{
					Plugin.Logger?.LogError("InitializeEffectsForAllCameras: cameras is null!");
					return;
				}

				foreach (var cam in self.room.game.cameras)
				{
					if (cam == null)
					{
						Plugin.Logger?.LogError("Camera is null!");
						continue;
					}

					if (!VoidEffects.ContainsKey(self))
					{
						VoidEffects[self] = new VoidSpaceEffect(cam);
					}

					if (!paletteTransitions.ContainsKey(self))
					{
						var paletteManager = new VoidPaletteShifter(cam);
						if (paletteManager != null)
						{
							paletteTransitions[self] = paletteManager;
							paletteManager.StartPaletteTransition(1f);
						}
					}
				}

				if (VoidEffects.TryGetValue(self, out var effect)) effect.Activate();
				if (paletteTransitions.TryGetValue(self, out var paletteManager2)) paletteManager2.MaintainPalette(0.8f);
			}

			internal static void UpdatePaletteTransitions()
			{
				var toRemove = new List<Player>();
				foreach (var kv in paletteTransitions)
				{
					var player = kv.Key;
					var manager = kv.Value;

					if (player == null || player.room == null)
					{
						toRemove.Add(player);
						continue;
					}

					manager.Update(true);

					if (!IsVoided(player) && !manager.IsActive && !manager.IsRestoring)
					{
						toRemove.Add(player);
					}
				}

				foreach (var player in toRemove)
				{
					paletteTransitions.Remove(player);
				}
			}

			internal static void UpdateVisualEffectsForAllCameras(Player self, VoidSpaceState state, float effectSpeed, bool eu)
			{
				if (self.room?.game?.cameras == null) return;

				foreach (var cam in self.room.game.cameras)
				{
					if (cam == null) continue;

					if (VoidEffects.TryGetValue(self, out var effect))
					{
						effect.alpha = state.CurrentEffectAlpha;
						effect.Update();
					}

					if (paletteTransitions.TryGetValue(self, out var paletteManager)) if (!paletteManager.IsRestoring) paletteManager.UpdateIntensity(state.CurrentPaletteIntensity);
				}

				if (VoidGlowEffects.TryGetValue(self, out var playerGlow))
				{
					playerGlow.alpha = Mathf.Lerp(playerGlow.alpha, effectSpeed, 0.1f);
					playerGlow.Update(eu);
				}
			}

			internal static void CleanupAllEffects(Player self)
			{
				VoidTimers.Remove(self);
				VoidStats.Remove(self);

				if (VoidEffects.TryGetValue(self, out var effect))
				{
					effect.Deactivate();
					effect.Destroy();
					VoidEffects.Remove(self);
				}

				if (VoidGlowEffects.TryGetValue(self, out var effect2))
				{
					effect2.Deactivate();
					effect2.Destroy();
					effect2.StartFadeOut(0.3f);
					VoidGlowEffects.Remove(self);
				}

				foreach (var glow in activeGlows.Values.ToList())
				{
					glow.StartFadeOut(0.1f);
				}
				activeGlows.Clear();

				if (paletteTransitions.TryGetValue(self, out var paletteManager) && !paletteManager.IsExiting)
				{
					paletteManager.StopTransition();
					paletteTransitions.Remove(self);
				}
				if (dreamLoopSounds.TryGetValue(self, out var dreamLoop))
				{
					dreamLoop.ForceStop();
					dreamLoopSounds.Remove(self);
				}
			}
		}

		internal static float MaxVoidDuration(Player player)
		{
			if (player?.room?.game?.GetStorySession?.saveState?.deathPersistentSaveData == null) return 800f;
			return player.room.game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma ? 940f : 800f;
		}

		public static bool IsAnyPlayerVoided
		{
			get
			{
				var expired = VoidTimers.Where(kv => kv.Value <= 0f).ToList();
				foreach (var kv in expired) VoidTimers.Remove(kv.Key);
				return VoidTimers.Count > 0;
			}
		}

		internal class VoidSpaceState
		{
			public float VoidTimer;
			public float ExitTransitionTimer;
			public bool IsExiting;
			public float CurrentPaletteIntensity;
			public float CurrentEffectAlpha;
			public float CurrentSoundIntensity;
		}

		private static VoidSpaceState GetOrCreateState(Player player)
		{
			if (!VoidStates.ContainsKey(player))
			{
				VoidStates[player] = new VoidSpaceState();
			}
			return VoidStates[player];
		}

		public static bool IsVoided(Player self) => self != null && VoidTimers.ContainsKey(self) || (VoidStates.ContainsKey(self) && VoidStates[self].IsExiting);

		public static void TryEnterVoidSpace(Player self)
		{
			if (self?.slugcatStats?.name != DiversityEnums.SlugcatStatsName.Martyr) return;
			if (self.room?.game.session is not StoryGameSession story) return;
			VoidTimers ??= new Dictionary<Player, float>();
			VoidStates ??= new Dictionary<Player, VoidSpaceState>();

			echoesVisited = 0;
			foreach (var kv in story.saveState.deathPersistentSaveData.ghostsTalkedTo) if (kv.Value >= 2) echoesVisited++;

			if (self.KarmaCap == 9 && echoesVisited >= 1 && !IsVoided(self)) EnterVoidSpace(self);
		}

		private static void EnterVoidSpace(Player self)
		{
			if (self?.room == null)
			{
				Plugin.Logger?.LogError("[Martyr] EnterVoidSpace: self or self.room is null!");
				return;
			}
			if (self.room.game?.cameras == null || self.room.game.cameras.Length == 0)
			{
				Plugin.Logger?.LogError("[Martyr] EnterVoidSpace: No cameras found!");
				return;
			}
			var firstCamera = self.room.game.cameras[0];
			if (firstCamera == null || firstCamera.room == null)
			{
				Plugin.Logger?.LogError("[Martyr] EnterVoidSpace: First camera is null!");
				return;
			}

			var state = GetOrCreateState(self);
			state.VoidTimer = MaxVoidDuration(self);
			state.IsExiting = false;
			state.ExitTransitionTimer = 0f;
			state.CurrentPaletteIntensity = 0f;
			state.CurrentEffectAlpha = 0f;
			state.CurrentSoundIntensity = 1f;

			VoidTimers[self] = MaxVoidDuration(self);

			InitializeVoidSpawnSwarm(self);

			self.room.PlaySound(SoundID.Slugcat_Ghost_Appear, self.mainBodyChunk.pos);
			self.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Start, 0f, 0.6f, 1f + UnityEngine.Random.value * 0.5f);
			self.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Base, 0f, 0.8f, 1f);
			self.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Base, 0f, 0.8f, 1f);

			CleanupConflictingGlows(self);
			Decorations.InitializeEffectsForAllCameras(self);
			Sound.StartVoidSoundLoop(self.room.game);
			Sound.RegisterRegionAmbientSounds(self.room.world);

			if (!dreamLoopSounds.TryGetValue(self, out var dreamLoop))
			{
				dreamLoop = new Sound.DreamLoopSound(self.room);
				dreamLoopSounds[self] = dreamLoop;
			}
			dreamLoop.Activate();

			if (!VoidStats.ContainsKey(self))
			{
				VoidStats[self] = new VoidSpaceStats();
			}

			if (!VoidGlowEffects.TryGetValue(self, out var glow))
			{
				glow = new VoidGlow(self.room, self, Color.white, MaxVoidDuration(self));
				VoidGlowEffects[self] = glow;
				self.room.AddObject(glow);
			}
			glow?.Activate();
		}

		private static bool ShouldGlow(PhysicalObject obj)
		{
			if (obj == null) return false;
			if (obj is Creature creature)
			{
				if (creature.dead) return false;

				var abstractType = creature.abstractCreature?.type;
				if (abstractType == AbstractPhysicalObject.AbstractObjectType.VoidSpawn
				 || abstractType == AbstractPhysicalObject.AbstractObjectType.Oracle
				 || abstractType == DiversityEnums.AbstractObjectType.VoidSpawnMinion

				 || ModManager.Watcher &&
				 (abstractType == WatcherEnums.AbstractObjectType.FireSpriteLarva
				 || abstractType == WatcherEnums.AbstractObjectType.RippleSpawn
				 || abstractType == WatcherEnums.AbstractObjectType.PrinceBulb
				 || abstractType == WatcherEnums.AbstractObjectType.Prince)) return false;
			}

			return true;
		}

		private static void InitializeVoidSpawnSwarm(Player player)
		{
			if (!VoidVoidSpawns.ContainsKey(player))
			{
				VoidVoidSpawns[player] = new List<VoidSpawn>();
			}

			swarmDirections[player] = Custom.RNV().normalized;
			lastSpawnTime[player] = Time.time;

			CreateInitialVoidSpawnSwarm(player);
		}

		private static void CreateInitialVoidSpawnSwarm(Player player)
		{
			for (int i = 0; i < 5; i++) CreateVoidSpawnForPlayer(player);
		}

		private static void CreateVoidSpawnForPlayer(Player player)
		{
			if (player?.room == null) return;

			Vector2 spawnPos = player.mainBodyChunk.pos + Custom.RNV() * voidspawnSwarmRadius * UnityEngine.Random.value;

			var abstractSpawn = new AbstractPhysicalObject
				(player.room.world, AbstractPhysicalObject.AbstractObjectType.VoidSpawn, null,
				player.room.GetWorldCoordinate(spawnPos), player.room.game.GetNewID());

			var voidSpawn = new VoidSpawn(abstractSpawn, 1f, false);
			voidSpawn.behavior = new SchoolSwim(voidSpawn, player);

			player.room.abstractRoom.AddEntity(abstractSpawn);
			voidSpawn.PlaceInRoom(player.room);
			player.room.AddObject(voidSpawn);

			if (voidSpawn.graphicsModule == null) voidSpawn.InitiateGraphicsModule();
			voidSpawn.graphicsModule?.Reset();

			VoidVoidSpawns[player].Add(voidSpawn);
		}

		public class SchoolSwim : VoidSpawn.Behavior
		{
			private Player targetPlayer;
			private Vector2 personalOffset;
			private float swimPhase;

			public SchoolSwim(VoidSpawn voidSpawn, Player player) : base(voidSpawn)
			{
				targetPlayer = player;
				personalOffset = Custom.RNV() * voidspawnSwarmRadius * 0.7f;
				swimPhase = UnityEngine.Random.value * Mathf.PI * 2f;
			}

			public override Vector2 SwimTowards
			{
				get
				{
					if (targetPlayer == null || targetPlayer.room != owner.room || !IsVoided(targetPlayer))
					{
						owner.timeUntilFadeout = 1;
						return owner.mainBody[0].pos;
					}

					swimPhase += 0.1f;
					if (swimPhase > Mathf.PI * 2f) swimPhase -= Mathf.PI * 2f;

					Vector2 targetPos = targetPlayer.mainBodyChunk.pos + personalOffset;

					if (swarmDirections.ContainsKey(targetPlayer))
					{
						targetPos += Custom.PerpendicularVector(swarmDirections[targetPlayer]) * Mathf.Sin(swimPhase) * 30f;
					}

					if (UnityEngine.Random.value < 0.005f && swarmDirections.ContainsKey(targetPlayer))
					{
						swarmDirections[targetPlayer] = Custom.RNV().normalized;
					}

					return targetPos;
				}
			}
		}

		private static void CleanupVoidSpawnSwarm(Player player)
		{
			if (VoidVoidSpawns.ContainsKey(player))
			{
				foreach (var spawn in VoidVoidSpawns[player])
				{
					if (spawn != null && !spawn.slatedForDeletetion)
					{
						spawn.Destroy();
					}
				}
				VoidVoidSpawns[player].Clear();
				VoidVoidSpawns.Remove(player);
			}

			if (swarmDirections.ContainsKey(player))
			{
				swarmDirections.Remove(player);
			}

			if (lastSpawnTime.ContainsKey(player))
			{
				lastSpawnTime.Remove(player);
			}
		}
		public static void SpawnVoidSpawnMinionForPlayer(Player player)
		{
			if (player?.room == null) return;

			var abstractMinion = new AbstractPhysicalObject(
				player.room.world, DiversityEnums.AbstractObjectType.VoidSpawnMinion, null,
				player.room.GetWorldCoordinate(player.mainBodyChunk.pos + new Vector2(100f, 0f)), player.room.game.GetNewID());

			var minion = new VoidSpawnMinion(abstractMinion, 1f, false, player.abstractCreature);
			minion.behavior = new VoidSpawnMinion.FollowPlayer(minion, player.room);

			player.room.abstractRoom.AddEntity(abstractMinion);
			minion.PlaceInRoom(player.room);
			player.room.AddObject(minion);
			if (minion.graphicsModule == null)
			{
				minion.InitiateGraphicsModule();
			}

			if (minion.graphicsModule != null)
			{
				minion.graphicsModule.Reset();
			}

			if (!minions.Contains(minion)) minions.Add(minion);

			Plugin.Logger?.LogDebug("[VoidSpace] Spawned VoidSpawnMinion for player");
		}

		public static void Update(Player self, bool eu)
		{
			if (self == null || self.room?.game == null) return;

			var game = self.room.game;
			var state = GetOrCreateState(self);
			if (state == null) return;
			if (state.IsExiting && state.ExitTransitionTimer >= 60f)
			{
				if (paletteTransitions.TryGetValue(self, out var paletteManager))
				{
					paletteManager.StartExitTransition(20f);
					paletteTransitions.Remove(self);
				}
				CompleteExitVoidSpace(self);
				return;
			}

			if (Time.frameCount % 3 == 0) Sound.UpdateAllAmbientSounds();

			for (int i = minions.Count - 1; i >= 0; i--)
			{
				if (minions[i].slatedForDeletetion || minions[i].room != self.room)
				{
					minions.RemoveAt(i);
				}
			}

			UpdateVoidSpawnSwarm(self);
			VoidSpace.Decorations.UpdatePaletteTransitions();

			if (soundLoopActive && VoidSoundLoop != null) VoidSoundLoop.Update();
			if (dreamLoopSounds.TryGetValue(self, out var dreamLoop)) dreamLoop.Update();

			if (VoidTimers.TryGetValue(self, out float timer))
			{
				timer -= 1f;
				VoidTimers[self] = timer;
				state.VoidTimer = timer;
				if (Time.frameCount % 60 == 0 && minions.Count == 0)
				{
					SpawnVoidSpawnMinionForPlayer(self);
				}

				float t = Mathf.InverseLerp(0f, MaxVoidDuration(self), timer);
				float effectSpeed = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI)) * 2.5f;
				float timeScale = CalculateTimeScale(t);

				HelpingHand.HelperMethods.TimeManager.SetSlowdown(true, timeScale);

				if (timer > MaxVoidDuration(self) - 40f)
				{
					float enterProgress = 1f - (timer - (MaxVoidDuration(self) - 40f)) / 40f;
					state.CurrentPaletteIntensity = Mathf.Lerp(0f, 0.85f, enterProgress);
					state.CurrentEffectAlpha = Mathf.Lerp(0f, 0.9f, enterProgress);
				}
				else
				{
					state.CurrentPaletteIntensity = 0.85f;
					state.CurrentEffectAlpha = 0.9f;
				}

				VoidSpace.Decorations.UpdateVisualEffectsForAllCameras(self, state, effectSpeed, eu);
				VoidInteractions(self);
				VoidSpace.Decorations.VoidSpaceEffects.UpdateCooldowns();

				self.room.game.world.game.manager.musicPlayer.threatTracker.threatDetermine.currentThreat = 0f;
				self.room.game.world.game.manager.musicPlayer.threatTracker.threatDetermine.currentMusicAgnosticThreat = 0f;

				if (timer <= 0f) ExitVoidSpace(self);
			}
			else if (state.IsExiting)
			{
				state.ExitTransitionTimer += 1f;
				float exitProgress = state.ExitTransitionTimer / 120f;

				if (exitProgress < 1f)
				{
					state.CurrentPaletteIntensity = Mathf.Lerp(0.85f, 0f, exitProgress);
					state.CurrentEffectAlpha = Mathf.Lerp(0.9f, 0f, exitProgress);
					state.CurrentSoundIntensity = Mathf.Lerp(1f, 0f, exitProgress);

					VoidSpace.Decorations.UpdateVisualEffectsForAllCameras(self, state, 1f, eu);
					Sound.UpdateExitAmbientSounds(exitProgress);
					if (dreamLoopSounds.TryGetValue(self, out var exitingDreamLoop))
					{
						exitingDreamLoop.Update();
					}
				}
				else
				{
					CompleteExitVoidSpace(self);
				}
			}
			else
			{
				if (dreamLoopSounds.TryGetValue(self, out var inactiveDreamLoop))
				{
					inactiveDreamLoop.Deactivate();
					inactiveDreamLoop.Update();

					if (!inactiveDreamLoop.IsActive)
					{
						dreamLoopSounds.Remove(self);
					}
				}

				if (soundLoopActive) Sound.StopVoidSoundLoop();

				if (VoidEffects.TryGetValue(self, out var effect))
				{
					effect.alpha = Mathf.Lerp(effect.alpha, 0f, 5f);
					effect.Update();
				}
				HelpingHand.HelperMethods.TimeManager.SetSlowdown(false);
			}

			if (Time.frameCount % 120 == 0) Sound.CleanupStaleRooms();
		}

		private static float CalculateTimeScale(float progress)
		{
			if (progress > 0.9f) return Mathf.Lerp(0.6f, 1f, EaseOutCubic((progress - 0.9f) * 10f));
			else if (progress < 0.1f) return Mathf.Lerp(1f, 0.6f, EaseInCubic(progress * 10f));
			else return 0.6f;
		}
		private static float EaseInCubic(float x) => x * x * x;
		private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

		private static void UpdateVoidSpawnSwarm(Player player)
		{
			if (!VoidVoidSpawns.ContainsKey(player)) return;

			VoidVoidSpawns[player].RemoveAll(spawn => spawn == null || spawn.slatedForDeletetion || spawn.room != player.room);

			if (VoidVoidSpawns[player].Count < 15 && Time.time - lastSpawnTime[player] > 0.5f)
			{
				CreateVoidSpawnForPlayer(player);
				lastSpawnTime[player] = Time.time;
			}

			if (UnityEngine.Random.value < 0.001f) swarmDirections[player] = Custom.RNV().normalized;
		}

		private static void VoidInteractions(Player self)
		{
			Vector2 pos = self.firstChunk.pos;
			List<Weapon> weapons = new();

			foreach (var list in self.room.physicalObjects)
				foreach (var obj in list)
					if (obj is Weapon w && w.mode == Weapon.Mode.Thrown && Custom.DistLess(w.firstChunk.pos, pos, 200f))
					{
						if (w.thrownBy == self) continue;
						else weapons.Add(w);
					}

			ClassMechanicsMartyr.PushWeapons(self, pos, weapons);

			foreach (var list in self.room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is Player || obj == self) continue;

					if (!ShouldGlow(obj)) continue;

					if (!Custom.DistLess(obj.firstChunk.pos, pos, 300f))
					{
						if (activeGlows.TryGetValue(obj, out var oldGlow))
						{
							oldGlow.StartFadeOut(0.05f);
							activeGlows.Remove(obj);
						}
						continue;
					}

					if (activeGlows.ContainsKey(obj)) continue;

					if (obj.graphicsModule is GraphicsModule gm)
					{
						var glow = new VoidGlow(self.room, obj, new Color(1f, 1f, 1f), 50f, 0.4f);
						self.room.AddObject(glow);
						glow.Activate();
						activeGlows[obj] = glow;
					}
				}
			}

			List<PhysicalObject> toRemove = new List<PhysicalObject>();
			foreach (var kv in activeGlows)
			{
				var po = kv.Key;
				if (po == null || po.room != self.room || !ShouldGlow(po))
				{
					kv.Value.StartFadeOut(0.05f);
					toRemove.Add(po);
				}
			}
			foreach (var po in toRemove) activeGlows.Remove(po);
		}

		private static void CompleteExitVoidSpace(Player self)
		{
			var state = GetOrCreateState(self);
			state.IsExiting = false;

			foreach (var roomEntry in roomData) Sound.RestoreRoomAmbientSounds(roomEntry.Key);
			roomData.Clear();
			currentVoidRegion = null;

			Decorations.CleanupAllEffects(self);
			VoidStates.Remove(self);

			Plugin.Logger?.LogDebug("[Martyr] Completed Void Space exit.");
		}
		public static void ExitVoidSpace(Player self)
		{
			if (self == null || self.room == null || self.room.game == null) return;
			if (self.room?.game?.cameras != null)
			{
				foreach (var cam in self.room.game.cameras)
				{
					if (cam != null) cam.ChangeFadePalette(cam.paletteB, 0f);
				}
			}

			VoidPaletteShifter.ForceRestoreAllPalettes();
			Sound.ForceRestoreAllAmbientSounds();
			ForceCleanupAllVoidEffects(self);

			if (self.room != null)
			{
				self.room.AddObject(new ShockWave(self.firstChunk.pos, 420f, 0.025f, 80, false));
				self.room.AddObject(new Explosion.ExplosionLight(self.firstChunk.pos, 420f, 0.75f, 20, Color.yellow));
				self.room.AddObject(new Explosion.ExplosionLight(self.firstChunk.pos, 300f, 0.75f, 20, Color.black));
				self.room.PlaySound(SoundID.MENU_Switch_Page_In, self.mainBodyChunk, false, 1f, UnityEngine.Random.Range(0.1f, 0.25f));
			}
			self.Stun(40);
			if (!self.room.game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma) self.saintWeakness = 400;
		}

		public static void ForceCleanupAllVoidEffects(Player self)
		{
			if (self == null) return;

			foreach (var roomEntry in allOriginalAmbientVolumes.ToList())
			{
				var room = roomEntry.Key;
				var originalVolumes = roomEntry.Value;

				if (room?.roomSettings?.ambientSounds != null)
				{
					foreach (var soundEntry in originalVolumes)
					{
						var sound = soundEntry.Key;
						var originalVolume = soundEntry.Value;
						if (sound != null)
						{
							sound.volume = originalVolume;
						}
					}
				}
			}

			allOriginalAmbientVolumes.Clear();
			roomVoidIntensity.Clear();
			VoidTimers.Remove(self);
			Sound.StopVoidSoundLoop();

			if (dreamLoopSounds.TryGetValue(self, out var dreamLoop))
			{
				dreamLoop.ForceStop();
				dreamLoopSounds.Remove(self);
			}

			var glowsToRemove = activeGlows.ToList();
			foreach (var kv in glowsToRemove)
			{
				if (kv.Value != null && !kv.Value.slatedForDeletetion)
				{
					kv.Value.alpha = 0f;
					kv.Value.slatedForDeletetion = true;
					kv.Value.Destroy();
				}
			}
			activeGlows.Clear();

			if (VoidEffects.TryGetValue(self, out var effect))
			{
				effect.alpha = 0f;
				effect.Destroy();
				VoidEffects.Remove(self);
			}

			if (VoidGlowEffects.TryGetValue(self, out var playerGlow))
			{
				playerGlow.alpha = 0f;
				playerGlow.slatedForDeletetion = true;
				playerGlow.Destroy();
				VoidGlowEffects.Remove(self);
			}

			CleanupVoidSpawnSwarm(self);

			if (paletteTransitions.TryGetValue(self, out var paletteManager))
			{
				paletteManager.ForceFullRestore();
				paletteTransitions.Remove(self);
			}

			HelpingHand.HelperMethods.TimeManager.SetSlowdown(false);
			VoidStates.Remove(self);
			VoidStats.Remove(self);
		}
		public static void ForceFinalCleanup(Player self)
		{
			if (self == null) return;

			Plugin.Logger?.LogDebug($"[Martyr] FINAL CLEANUP for player {self}");

			if (self.room != null)
			{
				var objectsToRemove = self.room.updateList.Where(obj => obj is VoidGlow glow &&
					(glow.targetObject == self || glow.targetLeaser?.drawableObject is PlayerGraphics pg && pg.owner == self)).ToList();

				foreach (var obj in objectsToRemove)
				{
					if (!obj.slatedForDeletetion)
					{
						obj.slatedForDeletetion = true;
						obj.Destroy();
					}
				}
			}
		}
		public static void ForceCleanup(Player self)
		{
			if (self == null) return;

			VoidTimers.Remove(self);
			Sound.StopVoidSoundLoop();
			HelpingHand.HelperMethods.TimeManager.SetSlowdown(false);
			CleanupVoidSpawnSwarm(self);

			if (paletteTransitions.TryGetValue(self, out var paletteManager))
			{
				paletteManager.StopTransition();
				paletteTransitions.Remove(self);
			}
			if (VoidEffects.TryGetValue(self, out var effect))
			{
				effect.Deactivate();
				effect.Destroy();
				VoidEffects.Remove(self);
			}
			if (VoidGlowEffects.TryGetValue(self, out var effect2))
			{
				effect2.Deactivate();
				effect2.Destroy();
				VoidGlowEffects.Remove(self);
			}

			var glowsToRemove = activeGlows.Where(kv => kv.Key == self || kv.Value?.targetObject == self).ToList();
			foreach (var kv in glowsToRemove)
			{
				kv.Value?.StartFadeOut(0.1f);
				activeGlows.Remove(kv.Key);
			}
			if (dreamLoopSounds.TryGetValue(self, out var dreamLoop))
			{
				dreamLoop.ForceStop();
				dreamLoopSounds.Remove(self);
			}
		}
		public static void OnPlayerChangedRoom(Player self)
		{
			if (activeGlows.Count > 0)
			{
				Plugin.Logger?.LogDebug($"[Martyr] Cleaning {activeGlows.Count} glows on room change");
				foreach (var glow in activeGlows.Values.ToList()) glow.StartFadeOut(0.05f);
				activeGlows.Clear();
			}

			if (IsVoided(self) && self.room != null)
			{
				Sound.RegisterRoomAmbientSounds(self.room);
				InitializeVoidSpawnSwarm(self);
			}
		}
		public static void CleanupConflictingGlows(Player self)
		{
			var glowsToRemove = activeGlows.Where
				(kv => kv.Key is Player || (kv.Value?.targetLeaser?.drawableObject is PlayerGraphics pg && pg.owner == self)).ToList();

			foreach (var kv in glowsToRemove)
			{
				kv.Value?.StartFadeOut(0.1f);
				activeGlows.Remove(kv.Key);
			}
		}

		public class VoidSpaceStats
		{
			public float runSpeedMultiplier = 3f;
			public float poleClimbSpeedFac = 4f;
			public float corridorClimbSpeedFac = 4f;
			public float bodyWeightFac = 0.01f;
			public float generalVisibilityBonus = -0.5f;
			public float swimForceFac = 3f;
			public float loudnessFac = 0.001f;
			public float lungsFac = 999f;
			public float airInLungs = 999f;
			public float jumpBoost = 7f;
			public float customGravity = 0.1f;
		}

		public class ModifiedStats
		{
			public static float GetModifiedRunSpeed(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.runspeedFac * stats.runSpeedMultiplier;
				return player.slugcatStats.runspeedFac;
			}
			public static float GetModifiedClimbSpeed(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.poleClimbSpeedFac * stats.poleClimbSpeedFac;
				return player.slugcatStats.poleClimbSpeedFac;
			}
			public static float GetModifiedCrawlSpeed(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.corridorClimbSpeedFac * stats.corridorClimbSpeedFac;
				return player.slugcatStats.corridorClimbSpeedFac;
			}
			public static float GetModifiedWeight(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.bodyWeightFac * stats.bodyWeightFac;
				return player.slugcatStats.bodyWeightFac;
			}
			public static float GetModifiedVisibility(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.generalVisibilityBonus + stats.generalVisibilityBonus;
				return player.slugcatStats.generalVisibilityBonus;
			}
			public static float GetModifiedSwimBoost(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.swimForceFac * stats.swimForceFac;
				return player.slugcatStats.swimForceFac;
			}
			public static float GetModifiedLoudness(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.loudnessFac * stats.loudnessFac;
				return player.slugcatStats.loudnessFac;
			}
			public static float GetModifiedBreath(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return player.slugcatStats.lungsFac * stats.lungsFac;
				return player.slugcatStats.lungsFac;
			}
			public static float GetModifiedLungs(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return Mathf.Min(stats.airInLungs, 1f);
				return player.airInLungs;
			}
			public static float GetModifiedJumpBoost(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return stats.jumpBoost;
				return player.jumpBoost;
			}
			public static float GetModifiedGraviity(Player player)
			{
				if (VoidStats.TryGetValue(player, out var stats)) return stats.customGravity;
				return player.customPlayerGravity;
			}
		}
	}
}