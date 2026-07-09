using Menu;
using SlugBase.Assets;
using SlugBase.SaveData;

namespace Diversity
{
	public static class EndingDescendant
	{
		public class Ending
		{
			private static bool pyroIsInOE = false;
			public static void Init()
			{
				On.MoreSlugcats.MSCRoomSpecificScript.AddRoomSpecificScript += MSCRoomSpecificScript_AddRoomSpecificScript;
				On.RainWorldGame.BeatGameMode += RainWorldGame_BeatGameMode;
				On.SaveState.LoadGame += SaveState_LoadGame;
				On.RainWorldGame.GoToRedsGameOver += RainWorldGame_GoToRedsGameOver;
				On.Menu.SlugcatSelectMenu.SlugcatPage.AddAltEndingImage += AddAltEndingImage;
			}

			private static void MSCRoomSpecificScript_AddRoomSpecificScript(On.MoreSlugcats.MSCRoomSpecificScript.orig_AddRoomSpecificScript orig, Room room)
			{
				bool isPyrocatInOEFinal = room.abstractRoom.name == "OE_FINAL03" && room.game.IsStorySession &&
					room.game.GetStorySession.saveState.saveStateNumber == DiversityEnums.SlugcatStatsName.Descendant;
				if (isPyrocatInOEFinal)
				{
					pyroIsInOE = true;
					room.AddObject(new MoreSlugcats.MSCRoomSpecificScript.OE_GourmandEnding(room));
				}

				orig(room);
			}

			private static void RainWorldGame_BeatGameMode(On.RainWorldGame.orig_BeatGameMode orig, RainWorldGame game, bool standardVoidSea)
			{
				orig(game, standardVoidSea);
				if (game.GetStorySession.saveState.saveStateNumber == DiversityEnums.SlugcatStatsName.Descendant)
				{
					if (pyroIsInOE)
					{
						var miscProg = game.rainWorld.progression.miscProgressionData.GetMiscProgressionDescendant();
						miscProg.HasOEEnding = true;
						game.rainWorld.progression.miscProgressionData.GetSlugBaseData().Set<string>("JustBeatAltEnd", "true");
						RainWorldGame.ForceSaveNewDenLocation(game, "OE_SEXTRA", false);
					}
					else
					{
						game.rainWorld.progression.miscProgressionData.GetSlugBaseData().Set<string>("JustBeatAltEnd", "false");
					}
				}
			}

			private static void SaveState_LoadGame(On.SaveState.orig_LoadGame orig, SaveState self, string str, RainWorldGame game)
			{
				orig(self, str, game);
				var miscWorld = self.miscWorldSaveData.GetMiscWorldDescendant();
				var miscProg = self.progression.miscProgressionData.GetMiscProgressionDescendant();
				miscProg.IsNewPyrocatSave = miscWorld.IsNewGame;
				if (self.saveStateNumber == DiversityEnums.SlugcatStatsName.Descendant && miscWorld.IsNewGame)
				{
					miscWorld.JustBeatAltEnd = false;
					miscProg.HasOEEnding = false;
					pyroIsInOE = false;
				}
			}

			private static void RainWorldGame_GoToRedsGameOver(On.RainWorldGame.orig_GoToRedsGameOver orig, RainWorldGame self)
			{
				var miscWorld = self.GetStorySession.saveState.miscWorldSaveData.GetMiscWorldDescendant();
				var miscProg = self.manager.rainWorld.progression.miscProgressionData.GetMiscProgressionDescendant();

				if (self.GetStorySession.saveState.saveStateNumber == DiversityEnums.SlugcatStatsName.Descendant && pyroIsInOE && miscWorld.JustBeatAltEnd)
				{
					var slideshowID = new SlideShow.SlideShowID("Descendant_AltOutro", true);

					if (CustomSlideshow.Registry.TryGet(slideshowID, out var slideshow))
					{
						miscProg.HasOEEnding = true;
						self.manager.statsAfterCredits = true;
						self.manager.nextSlideshow = slideshowID;
						self.manager.RequestMainProcessSwitch(ProcessManager.ProcessID.SlideShow);

						return;
					}
				}

				orig(self);
			}

			private static void AddAltEndingImage(On.Menu.SlugcatSelectMenu.SlugcatPage.orig_AddAltEndingImage orig, Menu.SlugcatSelectMenu.SlugcatPage self)
			{
				if (self.slugcatNumber == DiversityEnums.SlugcatStatsName.Descendant)
				{
					var miscWorld = (self.menu.manager.currentMainLoop as RainWorldGame).GetStorySession.saveState.miscWorldSaveData.GetMiscWorldDescendant();
					var miscProg = self.menu.manager.rainWorld.progression.miscProgressionData.GetMiscProgressionDescendant();
					if (miscProg.HasOEEnding)
					{
						var sceneID = new MenuScene.SceneID("Descendant_AltPage", false);

						if (CustomScene.Registry.TryGet(sceneID, out var customScene))
						{
							self.slugcatImage = new InteractiveMenuScene(self.menu, self, sceneID);
							self.subObjects.Add(self.slugcatImage);
							return;
						}
					}
				}

				orig(self);
			}
		}

		public static EndingDescendant.SaveMiscWorld GetMiscWorldDescendant(this RainWorldGame game)
		{
			if (!game.IsStorySession) return null;
			return game.GetStorySession.saveState.miscWorldSaveData.GetMiscWorldDescendant();
		}

		public static EndingDescendant.SaveMiscWorld GetMiscWorldDescendant(this MiscWorldSaveData data)
		{
			if (!data.GetSlugBaseData().TryGet<EndingDescendant.SaveMiscWorld>("Pyrocat", out SaveMiscWorld save))
			{
				data.GetSlugBaseData().Set<EndingDescendant.SaveMiscWorld>("Pyrocat", save = new EndingDescendant.SaveMiscWorld());
			}
			return save;
		}

		public static EndingDescendant.SaveMiscProgression GetMiscProgressionDescendant(this RainWorld rainWorld) => rainWorld.progression.miscProgressionData.GetMiscProgressionDescendant();
		public static EndingDescendant.SaveMiscProgression GetMiscProgressionDescendant(this RainWorldGame game) => game.rainWorld.progression.miscProgressionData.GetMiscProgressionDescendant();

		public static EndingDescendant.SaveMiscProgression GetMiscProgressionDescendant(this PlayerProgression.MiscProgressionData data)
		{
			EndingDescendant.SaveMiscProgression save;
			if (!data.GetSlugBaseData().TryGet<EndingDescendant.SaveMiscProgression>("Pyrocat", out save))
			{
				data.GetSlugBaseData().Set<EndingDescendant.SaveMiscProgression>("Pyrocat", save = new EndingDescendant.SaveMiscProgression());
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