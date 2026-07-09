using Mono.Cecil.Cil;
using MonoMod.Cil;
using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Diversity
{
	public static class OracleSpeech
	{
		public static void Init()
		{
			On.MoreSlugcats.CLOracleBehavior.InitateConversation += BrokenPebbles_Speech;
			On.MoreSlugcats.CLOracleBehavior.InterruptRain += BrokenPebbles_InterruptRain;
			On.MoreSlugcats.CLOracleBehavior.TalkToDeadPlayer += BrokenPebbles_TalkToDeadPlayer;
			IL.MoreSlugcats.CLOracleBehavior.Update += Patch_Update;
			On.SSOracleBehavior.PebblesConversation.AddEvents += (orig, self) =>
			{
				if (self.id == DiversityEnums.ConversationID.Pebbles_Cleaner)
				{
					HelpingHand.HelperMethods.LoadEventsFromFile(250, DiversityEnums.SlugcatStatsName.Cleaner, false, 0);
					return;
				}
				orig(self);
			};
			On.SSOracleBehavior.ThrowOutBehavior.Update += (orig, self) =>
			{
				if (self.oracle.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (self.action == SSOracleBehavior.Action.ThrowOut_ThrowOut)
					{
						self.movementBehavior = SSOracleBehavior.MovementBehavior.KeepDistance;
						if (self.owner.inspectPearl != null)
						{
							self.owner.NewAction(MoreSlugcatsEnums.SSOracleBehaviorAction.Pebbles_SlumberParty);
							self.owner.getToWorking = 1f;
							return;
						}

						if (self.owner.throwOutCounter == 700)
						{
							self.dialogBox.Interrupt(self.owner.Translate("Please leave."), 60);
							self.dialogBox.NewMessage(self.owner.Translate("This is not a request. I have important work to do."), 0);
						}
						else if (self.owner.throwOutCounter == 1300)
						{
							self.dialogBox.Interrupt(self.owner.Translate("Unfortunately, my operations are encoded with a restriction that prevents<LINE>me from carrying out violent actions against my own citizens."), 0);
							self.dialogBox.NewMessage(self.owner.Translate("Please do not take advantage of this. I do not have the patience for your continued presence here."), 0);
						}
						else if (self.owner.throwOutCounter == 2100)
						{
							self.dialogBox.Interrupt(self.owner.Translate("Did you not register what I've said to you?"), 60);
							self.dialogBox.NewMessage(self.owner.Translate("LEAVE."), 0);
						}
						else if (self.owner.throwOutCounter == 2900)
						{
							self.dialogBox.Interrupt(self.owner.Translate("I'm returning to my work. Unless you have anything productive<LINE>for me, I have nothing further to say to you."), 0);
						}
					}
					return;
				}
				orig(self);
			};
			//On.SSOracleBehavior.NewAction += (orig, self, nextAction) =>
			//{
			//	if (self.oracle.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
			//	{
			//		SSOracleBehavior.SubBehavior subBehavior = null;
			//		if (subBehavior == null)
			//		{
			//			SSOracleBehavior.SubBehavior.SubBehavID general = SSOracleBehavior.SubBehavior.SubBehavID.General;
			//			if (general == DiversityEnums.SSOracleBehaviorSubBehavID.MeetCleaner)
			//			{
			//				subBehavior = new SSOracleMeetCleaner(self);
			//			}

			//			self.allSubBehaviors.Add(subBehavior);
			//		}

			//		return;
			//	}

			//	orig(self, nextAction);
			//};
			//On.SSOracleBehavior.SeePlayer += (orig, self) =>
			//{
			//	if (self.oracle.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
			//	{
			//		if (self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiConversationsHad == 0 || self.oracle.ID == MoreSlugcatsEnums.OracleID.DM)
			//		{
			//			if (self.oracle.ID == MoreSlugcatsEnums.OracleID.DM)
			//			{
			//				self.NewAction(MoreSlugcatsEnums.SSOracleBehaviorAction.Moon_SlumberParty);
			//			}
			//			else
			//			{
			//				self.NewAction(DiversityEnums.SSOracleBehaviorAction.MeetCleaner_Init);
			//			}
			//		}
			//		else
			//		{
			//			self.NewAction(MoreSlugcatsEnums.SSOracleBehaviorAction.Pebbles_SlumberParty);
			//		}
			//		return;
			//	}

			//	orig(self);
			//};
			//On.SSOracleBehavior.Update += (orig, self, eu) =>
			//{
			//	orig(self, eu);
			//	if (self.oracle.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
			//	{
			//		typeof(SSOracleBehavior).GetProperty("pearlPickupReaction",
			//		System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(self, false);

			//		if ((self.oracle.ID == MoreSlugcatsEnums.OracleID.DM || self.oracle.ID == Oracle.OracleID.SS) && self.player != null && self.player.room == self.oracle.room)
			//		{
			//			List<PhysicalObject>[] physicalObjects = self.oracle.room.physicalObjects;
			//			for (int num8 = 0; num8 < physicalObjects.Length; num8++)
			//			{
			//				for (int num9 = 0; num9 < physicalObjects[num8].Count; num9++)
			//				{
			//					PhysicalObject physicalObject = physicalObjects[num8][num9];
			//					if (physicalObject is Weapon)
			//					{
			//						Weapon weapon = physicalObject as Weapon;
			//						if (weapon.mode == Weapon.Mode.Thrown && Custom.Dist(weapon.firstChunk.pos, self.oracle.firstChunk.pos) < 100f)
			//						{
			//							weapon.ChangeMode(Weapon.Mode.Free);
			//							weapon.SetRandomSpin();
			//							weapon.firstChunk.vel *= -0.2f;
			//							for (int num10 = 0; num10 < 5; num10++)
			//							{
			//								self.oracle.room.AddObject(new Spark(weapon.firstChunk.pos, Custom.RNV(), Color.white, null, 16, 24));
			//							}

			//							self.oracle.room.AddObject(new Explosion.ExplosionLight(weapon.firstChunk.pos, 150f, 1f, 8, Color.white));
			//							self.oracle.room.AddObject(new ShockWave(weapon.firstChunk.pos, 60f, 0.1f, 8));
			//							self.oracle.room.PlaySound(SoundID.SS_AI_Give_The_Mark_Boom, weapon.firstChunk, loop: false, 1f, 1.5f + UnityEngine.Random.value * 0.5f);
			//						}
			//					}

			//					bool calm = (self.action == MoreSlugcatsEnums.SSOracleBehaviorAction.Pebbles_SlumberParty
			//							   || self.action == MoreSlugcatsEnums.SSOracleBehaviorAction.Moon_SlumberParty
			//							   || self.action == SSOracleBehavior.Action.General_Idle) && self.currSubBehavior is SSOracleBehavior.SSSleepoverBehavior
			//							   && (self.currSubBehavior as SSOracleBehavior.SSSleepoverBehavior).panicObject == null;
			//					var pearl = physicalObject as DataPearl;

			//					if (!(self.inspectPearl == null && (self.conversation == null || self.oracle.ID == Oracle.OracleID.SS && self.currSubBehavior is SSOracleBehavior.ThrowOutBehavior)
			//					&& pearl.grabbedBy.Count == 0 && (pearl.AbstractPearl.dataPearlType != DataPearl.AbstractDataPearl.DataPearlType.PebblesPearl
			//					|| (self.oracle.ID == MoreSlugcatsEnums.OracleID.DM && (pearl.AbstractPearl as PebblesPearl.AbstractPebblesPearl).color >= 0))
			//					&& !self.readDataPearlOrbits.Contains(pearl.AbstractPearl) && calm)
			//					|| !self.oracle.room.game.GetStorySession.saveState.deathPersistentSaveData.theMark
			//					|| self.talkedAboutThisSession.Contains(physicalObject.abstractPhysicalObject.ID))
			//					{
			//						self.inspectPearl = null;
			//					}

			//					self.inspectPearl = pearl;
			//				}
			//			}
			//		}
			//	}
			//};
			On.SSOracleBehavior.storedPearlOrbitLocation += (orig, self, index) =>
			{
				var sc = self.oracle.room.game.StoryCharacter;

				if (sc == DiversityEnums.SlugcatStatsName.Cleaner && self.oracle.ID == Oracle.OracleID.SS)
				{
					float row = index % 5;
					float col = Mathf.Floor(index / 5);
					return new Vector2(615f, 100f) + new Vector2(row * 26f, col * 18f);
				}

				return orig(self, index);
			};
		}

		public class SSOracleMeetCleaner : SSOracleBehavior.ConversationBehavior
		{
			private bool startedConversation;
			private new Player player;
			private float[] playerAngs;
			private bool finishedFlag;

			public override bool CurrentlyCommunicating => false;

			public SSOracleMeetCleaner(SSOracleBehavior owner) : base(owner, MoreSlugcatsEnums.SSOracleBehaviorSubBehavID.MeetArty, Conversation.ID.None)
			{
				Plugin.Logger.LogDebug("Cleaner conversation made!");
				owner.TurnOffSSMusic(abruptEnd: true);
			}

			public override void Update()
			{
				base.Update();
				if (finishedFlag)
				{
					HelpingHand.HelperMethods.UnlockShortcuts();
					return;
				}

				HelpingHand.HelperMethods.LockShortcuts();
				base.oracle.marbleOrbiting = true;
				Player player = OracleBotResync.PlayerWithRobot(base.oracle.room);
				if (player != null)
				{
					if (player.room != base.oracle.room)
					{
						return;
					}

					player.enteringShortCut = null;
					if (!base.oracle.room.game.GetStorySession.saveState.deathPersistentSaveData.theMark)
					{
						if (base.inActionCounter == 0)
						{
							owner.movementBehavior = SSOracleBehavior.MovementBehavior.KeepDistance;
						}

						if (base.inActionCounter == 40)
						{
							owner.NewAction(SSOracleBehavior.Action.General_GiveMark);
							owner.afterGiveMarkAction = MoreSlugcatsEnums.SSOracleBehaviorAction.MeetArty_Talking;
						}

						return;
					}

					for (int i = 0; i < base.oracle.room.game.Players.Count; i++)
					{
						Player player2 = null;
						if (base.oracle.room.game.Players[i].realizedCreature != null && base.oracle.room.game.Players[i].realizedCreature.room == base.oracle.room)
						{
							player2 = base.oracle.room.game.Players[i].realizedCreature as Player;
						}

						if (playerAngs == null)
						{
							playerAngs = new float[base.oracle.room.game.Players.Count];
							for (int j = 0; j < base.oracle.room.game.Players.Count; j++)
							{
								if (j == 0)
								{
									if (player2 == null)
									{
										playerAngs[j] = 0f;
									}
									else
									{
										playerAngs[j] = Custom.Angle(player2.firstChunk.pos, new Vector2(base.oracle.room.PixelWidth / 2f, base.oracle.room.PixelHeight / 2f));
									}
								}
								else
								{
									playerAngs[j] = (playerAngs[j - 1] + 90f) % 360f;
								}
							}
						}
						else
						{
							playerAngs[i] += 0.4f;
						}

						Vector2 b = new Vector2(base.oracle.room.PixelWidth / 2f, base.oracle.room.PixelHeight / 2f) + Custom.DegToVec(playerAngs[i]) * 140f;
						if (player2 != null)
						{
							player2.firstChunk.pos = Vector2.Lerp(player2.firstChunk.pos, b, 0.16f);
						}
					}

					if (startedConversation && owner.conversation.slatedForDeletion)
					{
						owner.NewAction(SSOracleBehavior.Action.ThrowOut_ThrowOut);
						base.oracle.marbleOrbiting = false;
						Deactivate();
					}

					if (!startedConversation && base.inActionCounter == 10)
					{
						owner.movementBehavior = SSOracleBehavior.MovementBehavior.Talk;
						HelpingHand.HelperMethods.InitateConversation(MoreSlugcatsEnums.ConversationID.Pebbles_Arty, this);
						startedConversation = true;
					}
				}
			}

			public override void Deactivate()
			{
				HelpingHand.HelperMethods.UnlockShortcuts();
				finishedFlag = true;
			}
		}

		public static void BrokenPebbles_Speech(On.MoreSlugcats.CLOracleBehavior.orig_InitateConversation orig, CLOracleBehavior self)
		{
			if (!self.oracle.room.game.IsStorySession || self.oracle.room.game.StoryCharacter != DiversityEnums.SlugcatStatsName.Cleaner) return;

			self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("..."), 200);

			if (self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.halcyonStolen)
			{
				if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Why would you take all that I have..."), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Give it back..."), 60);
				else self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Bring it back, the music."), 60);
			}
			else if (self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiThrowOuts > 0)
			{
				if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Go away, felon."), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Leave me alone!"), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("So little left of me. Why hurt me more?"), 60);
				if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("I don't understand... First you come here, then you steal... Why?..."), 80);
				else self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Leave me alone."), 60);
			}
			else if (self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiConversationsHad == 0)
			{
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Ah, little creature... You made it here."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("This place is not for your kind... But still, you came."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("What a peculiar companion you have."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("It was a surprise that I managed to establish connection with it at all."), 100);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("As you can see from my state..."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("I am not in the best shape. Nor is the machinery around me."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("So the best I can offer is my music."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Here, listen."), 60);
				self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiConversationsHad++;
			}
			else if (!MessageSecret1 && self.player.sleepCurlUp > 2f)
			{
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Good night, little friend."), 80);
				MessageSecret1 = true;
			}
			else if (!MessageSecret2 && MessageSecret1 == true && Custom.InRange(self.player.sleepCurlUp, 0.1f, 1f))
			{
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Waking up?... I hope I was warm for you."), 60);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate(". . ."), 200);
				self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Thank you... For this company."), 60);
				MessageSecret2 = true;
			}
			else if (self.oracle.room.world.rainCycle.TimeUntilRain < 1600)
			{
				if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("You should find heat, you are cold..."), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Go find shelter, you are freezing!"), 60);
				else self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Friend, please... find shelter."), 60);
			}
			else
			{
				if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Why did you come back?"), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("It is... slightly warmer today."), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Little red friend, you are here. Hello."), 60);
				else if (UnityEngine.Random.value < 0.15f) self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("It is nice to see you..."), 60);
				else self.dialogBox.NewMessage(self.oracle.room.game.rainWorld.inGameTranslator.Translate("Thank you... for your company."), 60);
			}
		}

		public static void BrokenPebbles_InterruptRain(On.MoreSlugcats.CLOracleBehavior.orig_InterruptRain orig, CLOracleBehavior self)
		{
			if (!self.oracle.room.game.IsStorySession || self.oracle.room.game.StoryCharacter != DiversityEnums.SlugcatStatsName.Cleaner) return;

			if (!self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.halcyonStolen && self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiThrowOuts <= 0)
			{
				if (UnityEngine.Random.value < 0.3f) self.dialogBox.Interrupt("The cold is coming...", 5);
				else if (UnityEngine.Random.value < 0.3f) self.dialogBox.Interrupt("Please, find warmth.", 5);
				else if (UnityEngine.Random.value < 0.3f) self.dialogBox.Interrupt("It is too cold, find shelter.", 5);
				else self.dialogBox.Interrupt("Seek heat... the cold is dangerous.", 5);
			}
		}

		public static void BrokenPebbles_TalkToDeadPlayer(On.MoreSlugcats.CLOracleBehavior.orig_TalkToDeadPlayer orig, CLOracleBehavior self)
		{
			if (!self.oracle.room.game.IsStorySession || self.oracle.room.game.StoryCharacter != DiversityEnums.SlugcatStatsName.Cleaner) return;
			if (!self.oracle.room.ViewedByAnyCamera(self.oracle.firstChunk.pos, 0f)) return;

			if (self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.halcyonStolen || self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.SSaiThrowOuts > 0)
			{
				self.dialogBox.Interrupt(("..."), 60);
				return;
			}

			float value = UnityEngine.Random.value;
			if (value <= 0.33f) self.dialogBox.Interrupt(("Why did you stay... I warned you..."), 60);
			else if (value <= 0.67f) self.dialogBox.Interrupt(("It is too cold... And I am all alone again."), 60);
			else self.dialogBox.Interrupt(("..."), 60);
		}

		private static void Patch_Update(ILContext il)
		{
			var c = new ILCursor(il);

			if (c.TryGotoNext(MoveType.After, i => i.MatchLdstr("...No, don't... take!")))
			{
				c.Emit(OpCodes.Ldarg_0);
				c.EmitDelegate<Action<CLOracleBehavior>>(self =>
				{
					if (!self.oracle.room.game.IsStorySession || self.oracle.room.game.StoryCharacter != DiversityEnums.SlugcatStatsName.Cleaner)
					{
						return;
					}
					if (self.dialogBox != null)
					{
						float value = UnityEngine.Random.value;
						if (value < 0.25f) self.dialogBox.Interrupt("Please... don't take it...", 60);
						else if (value < 0.5f) self.dialogBox.Interrupt("It's all I have left...", 60);
						else if (value < 0.75f) self.dialogBox.Interrupt("Not that... please...", 60);
						else self.dialogBox.Interrupt("You don't understand... it's part of me.", 80);
					}
					self.oracle.room.game.GetStorySession.saveState.miscWorldSaveData.halcyonStolen = true;
				});

				var field = typeof(SaveState).GetField("halcyonStolen", BindingFlags.Public | BindingFlags.Instance);
				if (field != null) c.GotoNext(i => i.MatchStfld(field));
				else UnityEngine.Debug.LogError("Could not find field halcyonStolen!");
			}
			else UnityEngine.Debug.LogError("CLOracleBehavior.Update ILPatch failed: couldn't find halcyon theft block!");
		}

		public static bool MessageSecret1;
		public static bool MessageSecret2;
		public static bool IsCleaner(SlugcatStats.Name name) => name == DiversityEnums.SlugcatStatsName.Cleaner;
	}
}