using MoreSlugcats;
using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
	public static class DiversityEnums
	{
		public static class AbstractObjectType
		{
			public static AbstractPhysicalObject.AbstractObjectType HookerPlantVine = new AbstractPhysicalObject.AbstractObjectType("HookerPlantVine", register: true);
			public static AbstractPhysicalObject.AbstractObjectType HookerPlantFruit = new AbstractPhysicalObject.AbstractObjectType("HookerPlantFruit", register: true);
			public static AbstractPhysicalObject.AbstractObjectType LUTSSwarmer = new AbstractPhysicalObject.AbstractObjectType("LUTSSwarmer", register: true);
			public static AbstractPhysicalObject.AbstractObjectType FireLantern = new AbstractPhysicalObject.AbstractObjectType("FireLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType GlowLantern = new AbstractPhysicalObject.AbstractObjectType("GlowLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType BlowLantern = new AbstractPhysicalObject.AbstractObjectType("BlowLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType SlimeLantern = new AbstractPhysicalObject.AbstractObjectType("SlimeLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType NeuronLantern = new AbstractPhysicalObject.AbstractObjectType("NeuronLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType HunterLantern = new AbstractPhysicalObject.AbstractObjectType("HunterLantern", register: true);
			public static AbstractPhysicalObject.AbstractObjectType GooiePuff = new AbstractPhysicalObject.AbstractObjectType("GooiePuff", register: true);
			public static AbstractPhysicalObject.AbstractObjectType SparkBomb = new AbstractPhysicalObject.AbstractObjectType("SparkBomb", register: true);
			public static AbstractPhysicalObject.AbstractObjectType VoidSpawnMinion = new AbstractPhysicalObject.AbstractObjectType("VoidSpawnMinion", register: true);
			public static AbstractPhysicalObject.AbstractObjectType Spinip = new AbstractPhysicalObject.AbstractObjectType("Spinip", register: true);
			public static AbstractPhysicalObject.AbstractObjectType SporeToken = new AbstractPhysicalObject.AbstractObjectType("SporeToken", register: true);
			public static AbstractPhysicalObject.AbstractObjectType SilkNeedle = new AbstractPhysicalObject.AbstractObjectType("SilkNeedle", register: true);
		}
		public static class CreatureTemplateType
		{
			public static CreatureTemplate.Type ForestLizard = new CreatureTemplate.Type("ForestLizard", register: true);
			public static CreatureTemplate.Type MonsterMantis = new CreatureTemplate.Type("MonsterMantis", register: true);
		}
		public static class SandboxUnlockID
		{
			public static MultiplayerUnlocks.SandboxUnlockID HookerPlantVine = new MultiplayerUnlocks.SandboxUnlockID("HookerPlantVine", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID LUTSSwarmer = new MultiplayerUnlocks.SandboxUnlockID("LUTSSwarmer", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID FireLantern = new MultiplayerUnlocks.SandboxUnlockID("FireLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID GlowLantern = new MultiplayerUnlocks.SandboxUnlockID("GlowLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID BlowLantern = new MultiplayerUnlocks.SandboxUnlockID("BlowLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID SlimeLantern = new MultiplayerUnlocks.SandboxUnlockID("SlimeLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID NeuronLantern = new MultiplayerUnlocks.SandboxUnlockID("NeuronLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID HunterLantern = new MultiplayerUnlocks.SandboxUnlockID("HunterLantern", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID GooiePuff = new MultiplayerUnlocks.SandboxUnlockID("GooiePuff", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID SparkBomb = new MultiplayerUnlocks.SandboxUnlockID("SparkBomb", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID Spinip = new MultiplayerUnlocks.SandboxUnlockID("Spinip", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID ForestLizard = new MultiplayerUnlocks.SandboxUnlockID("ForestLizard", register: true);
			public static MultiplayerUnlocks.SandboxUnlockID MonsterMantis = new MultiplayerUnlocks.SandboxUnlockID("MonsterMantis", register: true);
		}
		public static class PlacedObjectType
		{
			public static PlacedObject.Type HookerPlantVine = new PlacedObject.Type("HookerPlantVine", register: true);
			public static PlacedObject.Type HookerPlantFruit = new PlacedObject.Type("HookerPlantFruit", register: true);
			public static PlacedObject.Type LUTSSwarmer = new PlacedObject.Type("LUTSSwarmer", register: true);
			public static PlacedObject.Type FireLantern = new PlacedObject.Type("FireLantern", register: true);
			public static PlacedObject.Type GlowLantern = new PlacedObject.Type("GlowLantern", register: true);
			public static PlacedObject.Type BlowLantern = new PlacedObject.Type("BlowLantern", register: true);
			public static PlacedObject.Type SlimeLantern = new PlacedObject.Type("SlimeLantern", register: true);
			public static PlacedObject.Type NeuronLantern = new PlacedObject.Type("NeuronLantern", register: true);
			public static PlacedObject.Type HunterLantern = new PlacedObject.Type("HunterLantern", register: true);
			public static PlacedObject.Type GooiePuff = new PlacedObject.Type("GooiePuff", register: true);
			public static PlacedObject.Type SparkBomb = new PlacedObject.Type("SparkBomb", register: true);
			public static PlacedObject.Type Spinip = new PlacedObject.Type("Spinip", register: true);
			public static PlacedObject.Type SporeToken = new PlacedObject.Type("SporeToken", register: true);
		}
		public static class MiscItemType
		{
			public static SLOracleBehaviorHasMark.MiscItemType HookerPlantFruit = new SLOracleBehaviorHasMark.MiscItemType("HookerPlantFruit", register: true);
			public static SLOracleBehaviorHasMark.MiscItemType LUTSSwarmer = new SLOracleBehaviorHasMark.MiscItemType("LUTSSwarmer", register: true);
			public static SLOracleBehaviorHasMark.MiscItemType SparkBomb = new SLOracleBehaviorHasMark.MiscItemType("LUTSSwarmer", register: true);
		}
		public static class SlugFood
		{
			public static SlugNPCAI.Food HookerPlantFruit;
		}
		public static class SSOracleBehaviorAction
		{
			public static SSOracleBehavior.Action MeetCleaner_Init = new SSOracleBehavior.Action("MeetCleaner_Init", register: true);
		}
		public static class SSOracleBehaviorSubBehavID
		{
			public static SSOracleBehavior.SubBehavior.SubBehavID MeetCleaner = new SSOracleBehavior.SubBehavior.SubBehavID("MeetCleaner", register: true);
		}
		public static class ConversationID
		{
			public static Conversation.ID Pebbles_Cleaner = new Conversation.ID("Pebbles_Cleaner", register: true);
		}
		public static class SmokeTypes
		{
			public static Smoke.SmokeSystem.SmokeType SlowDownSmoke = new Smoke.SmokeSystem.SmokeType("SlowDownSmoke", register: true);
			public static Smoke.SmokeSystem.SmokeType KillerHaze = new Smoke.SmokeSystem.SmokeType("KillerHaze", register: true);
		}
		public static class SlugcatStatsName
		{
			public static SlugcatStats.Name Cleaner = new SlugcatStats.Name("Watercat", register: false);
			public static SlugcatStats.Name Descendant = new SlugcatStats.Name("Pyrocat", register: false);
			public static SlugcatStats.Name Martyr = new SlugcatStats.Name("Suffercat", register: false);
			public static SlugcatStats.Name Sparkler = new SlugcatStats.Name("Flashcat", register: false);
			public static SlugcatStats.Name Tinkerer = new SlugcatStats.Name("Craftcat", register: false);
		}
		public static class OracleOracleID
		{
			public static Oracle.OracleID SW = new Oracle.OracleID("SW", register: false);
		}
		static DiversityEnums()
		{
			AllDiversityCats = new HashSet<SlugcatStats.Name>
			{
				SlugcatStatsName.Cleaner,
				SlugcatStatsName.Descendant,
				SlugcatStatsName.Martyr,
				SlugcatStatsName.Sparkler,
				SlugcatStatsName.Tinkerer
			};
		}
		public static readonly HashSet<SlugcatStats.Name> AllDiversityCats;
		public static bool IsDiversityCat(SlugcatStats.Name slugcatName) => AllDiversityCats.Contains(slugcatName);
		public static bool IsDiversityCat(Player player) => player != null && IsDiversityCat(player.SlugCatClass);
		public static bool AnyDiversityCat => AllDiversityCats.Count > 0;
		public static class PlayerBodyModeIndex
		{
			public static Player.BodyModeIndex CeilingCrawl = new Player.BodyModeIndex("CeilingCrawl", register: true);
		}
		public class RotWormSceneWormOnly : BackgroundScene
		{
			public RoomSettings.RoomEffect effect;
			private static float fogDepth = 100f;
			private static float sceneScale = 1f;
			private static float depthScale = 1f;
			private Vector2 perspectiveCenter;

			public RotWormSceneWormOnly(Room room) : base(room)
			{
				UnityEngine.Random.State state = UnityEngine.Random.state;
				UnityEngine.Random.InitState(123);
				AddElement(new RotWorm(this, default(Vector2), 1f));
				Shader.SetGlobalVector(RainWorld.ShadPropAboveCloudsAtmosphereColor, Color.black);
				perspectiveCenter = new Vector2(room.game.rainWorld.screenSize.x / 2f, room.game.rainWorld.screenSize.y / 2f);
				sceneOrigo = new Vector2(10f, -10f) * room.abstractRoom.size.ToVector2();
				sceneScale = 160f;
				depthScale = 1.5f;
				UnityEngine.Random.state = state;
			}

			private Vector2 DrawPos(BackgroundSceneElement element, Vector2 camPos)
			{
				float num = DrawScale(element);
				float num2 = element.pos.x - (camPos.x + sceneOrigo.x);
				return new Vector2(y: (element.pos.y - (camPos.y + sceneOrigo.y)) * num + perspectiveCenter.y, x: num2 * num + perspectiveCenter.x);
			}
			private float DrawScale(BackgroundSceneElement element) => 1f / (element.depth * depthScale + 1f);
		}
	}
}