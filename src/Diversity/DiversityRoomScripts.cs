using MoreSlugcats;
using RWCustom;
using SlugBase.SaveData;
using UnityEngine;

namespace Diversity
{
	public static class DiversityRoomScripts
	{
		public static void Init()
		{
			On.RoomSpecificScript.AddRoomSpecificScript += (orig, self) =>
			{
				orig?.Invoke(self);
				if (!self.game.IsStorySession) return;

				if (!Savedata.GetTakenMemoryNeuron && self.abstractRoom.name == "SW_AI") self.AddObject(new SW_MEMORYSWARMER(self));
				if (self.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (!Savedata.GetBeatExtraEnding && self.abstractRoom.name == "SW_B06") self.AddObject(new SW_CHILDFINAL_SCRIPT(self));
				}
			};
		}

		public class SW_CHILDFINAL_SCRIPT : UpdatableAndDeletable
		{
			public class FinalController : Player.PlayerController
			{
				public override Player.InputPackage GetInput()
				{
					var pkg = new Player.InputPackage { x = 1 };
					return pkg;
				}
			}

			public bool ReachedBeatGameThreshold;
			public FadeOut fadeOut;
			public int OVERRIDE_PLAYER_X => 77;
			public int BEAT_GAME_X => 100;
			public SW_CHILDFINAL_SCRIPT(Room room)
			{
				base.room = room;
				fadeOut = null;
				ReachedBeatGameThreshold = false;
			}
			public override void Update(bool eu)
			{
				base.Update(eu);
				Player player = null;
				for (int i = 0; i < room.game.Players.Count; i++)
				{
					Player player2 = null;
					if (room.game.Players[i].realizedCreature != null && room.game.Players[i].realizedCreature.room == room && !room.game.Players[i].realizedCreature.dead)
					{
						player2 = room.game.Players[i].realizedCreature as Player;
					}
					if (player2 != null) if (player == null) player = player2;
				}

				if (player == null) return;
				var x = player.abstractCreature.pos.Tile.x;
				room.world.rainCycle.timer = 0;
				if (x >= OVERRIDE_PLAYER_X)
				{
					if (x >= BEAT_GAME_X && !ReachedBeatGameThreshold)
					{
						ReachedBeatGameThreshold = true;
						player.controller = new Player.NullController();
						fadeOut = new FadeOut(room, Color.black, 325f, false);
						room.AddObject(fadeOut);
					}
					else if (!ReachedBeatGameThreshold) player.controller = new FinalController();
				}
				if (fadeOut != null && ReachedBeatGameThreshold && fadeOut.IsDoneFading() && room.game.manager.upcomingProcess == null)
				{
					room.game.manager.musicPlayer?.FadeOutAllSongs(20f);
					room.game.manager.rainWorld.progression.SaveWorldStateAndProgression(false);
					room.game.manager.statsAfterCredits = true;
					room.game.manager.RequestMainProcessSwitch(ProcessManager.ProcessID.Statistics, 10f);
					Savedata.SetBeatExtraEnding(true);
					RainWorldGame.BeatGameMode(room.game, false);
					RainWorldGame.ForceSaveNewDenLocation(room.game, "SW_S01", true);
					new EndingCleaner().SceneSetup(player);
					this.Destroy();
				}
			}
		}
		public class SW_MEMORYSWARMER : UpdatableAndDeletable
		{
			private LUTSSwarmer myMemoryNeuron;

			public SW_MEMORYSWARMER(Room room) { base.room = room; }

			public override void Update(bool eu)
			{
				if (Savedata.GetTakenMemoryNeuron) return;

				base.Update(eu);
				Vector2 vector = new Vector2(490f, 90f);
				_ = room.game.FirstAlivePlayer;
				if (room.game.session is StoryGameSession && myMemoryNeuron == null)
				{
					AbstractPhysicalObject abstractPhysicalObject = new AbstractPhysicalObject(room.world, DiversityEnums.AbstractObjectType.LUTSSwarmer, null, room.GetWorldCoordinate(vector), room.game.GetNewID());
					abstractPhysicalObject.destroyOnAbstraction = true;
					room.abstractRoom.AddEntity(abstractPhysicalObject);
					abstractPhysicalObject.RealizeInRoom();
					myMemoryNeuron = abstractPhysicalObject.realizedObject as LUTSSwarmer;
				}

				if (myMemoryNeuron != null)
				{
					Player player = null;
					float num = 0f;
					for (int i = 0; i < room.game.Players.Count; i++)
					{
						Player player2 = null;
						if (room.game.Players[i].realizedCreature != null && room.game.Players[i].realizedCreature.room == room && !room.game.Players[i].realizedCreature.dead)
						{
							player2 = room.game.Players[i].realizedCreature as Player;
						}
						if (player2 != null)
						{
							float num2 = Custom.Dist(player2.firstChunk.pos, myMemoryNeuron.firstChunk.pos);
							if (player == null || num2 < num)
							{
								num = num2;
								player = player2;
							}
						}
					}

					if (player != null)
					{
						if (myMemoryNeuron.grabbedBy.Count > 0)
						{
							room.game.rainWorld.progression.miscProgressionData.GetSlugBaseData().Set<string>("TakenMemoryNeuron", "true");
							room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Core_Removed, 0f, 0.25f, 1f);
							room.PlaySound(SoundID.Zapper_Zap, 0f, 0.25f, 1f);
							room.AddObject(new ShockWave(myMemoryNeuron.firstChunk.pos, 150f, 0.025f, 60));
							for (int j = 0; j < 10; j++)
							{
								room.AddObject(new Spark(myMemoryNeuron.firstChunk.pos + Custom.RNV() * UnityEngine.Random.value * 40f, Custom.RNV() * Mathf.Lerp(4f, 30f, UnityEngine.Random.value), Color.white, null, 4, 18));
							}
							room.AddObject(new ElectricDeath.SparkFlash(myMemoryNeuron.firstChunk.pos, 1.5f));

							for (int m = 0; m < myMemoryNeuron.grabbedBy.Count; m++)
							{
								if (myMemoryNeuron.grabbedBy[m].grabber != null)
								{
									myMemoryNeuron.grabbedBy[m].grabber.bodyChunks[0].vel = new Vector2(UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-10f, 10f));
									myMemoryNeuron.grabbedBy[m].grabber.bodyChunks[1].vel = myMemoryNeuron.grabbedBy[m].grabber.bodyChunks[0].vel;
									myMemoryNeuron.grabbedBy[m].grabber.Stun(150);
									break;
								}
							}

							room.RemoveObject(myMemoryNeuron);
							AbstractPhysicalObject abstractPhysicalObject2 = new AbstractPhysicalObject(room.world, DiversityEnums.AbstractObjectType.LUTSSwarmer, null, room.GetWorldCoordinate(Vector2.zero), room.game.GetNewID());
							room.abstractRoom.AddEntity(abstractPhysicalObject2);
							abstractPhysicalObject2.RealizeInRoom();
							if (AbstractPhysicalObject.UsesAPersistantTracker(abstractPhysicalObject2)) room.game.GetStorySession.AddNewPersistentTracker(abstractPhysicalObject2, room.world);

							myMemoryNeuron = abstractPhysicalObject2.realizedObject as LUTSSwarmer;
							myMemoryNeuron.firstChunk.pos = vector;
							myMemoryNeuron.bodyChunks[0].vel = new Vector2(UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-10f, 10f));
							ReloadRooms();
							if (room.game.cameras[0].hud != null)
							{
								HelpingHand.HelperMethods.TranslateOracle(player, "Creature, you now wield all of my essence. Please do not lose it.", 300, 160, true, true);
							}

							this.Destroy();
							return;
						}
					}
				}
			}

			public void ReloadRooms()
			{
				for (int num = room.world.activeRooms.Count - 1; num >= 0; num--)
				{
					if (room.world.activeRooms[num] != room.game.cameras[0].room)
					{
						if (room.game.roomRealizer != null) room.game.roomRealizer.KillRoom(room.world.activeRooms[num].abstractRoom);
						else room.world.activeRooms[num].abstractRoom.Abstractize();
					}
				}
			}
		}

		public static DiversityRoomScripts.SaveMiscWorld GetMiscWorld(this MiscWorldSaveData data)
		{
			if (!data.GetSlugBaseData().TryGet<DiversityRoomScripts.SaveMiscWorld>("Pyrocat", out SaveMiscWorld save))
			{
				data.GetSlugBaseData().Set<DiversityRoomScripts.SaveMiscWorld>("Pyrocat", save = new DiversityRoomScripts.SaveMiscWorld());
			}
			return save;
		}
		public static DiversityRoomScripts.SaveMiscProgression GetMiscProgression(this RainWorld rainWorld) => rainWorld.progression.miscProgressionData.GetMiscProgression();
		public static DiversityRoomScripts.SaveMiscProgression GetMiscProgression(this RainWorldGame game) => game.rainWorld.progression.miscProgressionData.GetMiscProgression();
		public static DiversityRoomScripts.SaveMiscProgression GetMiscProgression(this PlayerProgression.MiscProgressionData data)
		{
			DiversityRoomScripts.SaveMiscProgression save;
			if (!data.GetSlugBaseData().TryGet<DiversityRoomScripts.SaveMiscProgression>("Pyrocat", out save))
			{
				data.GetSlugBaseData().Set<DiversityRoomScripts.SaveMiscProgression>("Pyrocat", save = new DiversityRoomScripts.SaveMiscProgression());
			}
			return save;
		}

		public class SaveMiscWorld
		{
			public bool IsNewGame { get; set; } = true;
			public bool JustBeatAltEnd { get; set; }
		}
		public class SaveMiscProgression
		{
			public bool IsNewPyrocatSave { get; set; } = true;
			public bool HasOEEnding { get; set; }
		}
	}
}