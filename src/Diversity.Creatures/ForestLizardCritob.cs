using DevInterface;
using Fisobs.Core;
using Fisobs.Creatures;
using Fisobs.Sandbox;
using MoreSlugcats;
using RWCustom;
using System.Collections.Generic;
using UnityEngine;
using Watcher;

namespace Diversity
{
	public class ForestLizardCritob : Critob
	{
		internal ForestLizardCritob() : base(DiversityEnums.CreatureTemplateType.ForestLizard)
		{
			Icon = new SimpleIcon("Kill_Yellow_Lizard", Custom.hexToColor("0EB23C"));
			LoadedPerformanceCost = 100f;
			SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.5f);
			RegisterUnlock(KillScore.Configurable(2), DiversityEnums.SandboxUnlockID.ForestLizard, null, 0);
		}

		public override void CorpseIsEdible(Player player, Creature crit, ref bool canEatMeat)
		{
			if (player.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Saint)
			{
				canEatMeat = false;
			}
			else canEatMeat = crit.dead;
		}

		public override int ExpeditionScore() => 5;
		public override Color DevtoolsMapColor(AbstractCreature acrit) => Custom.hexToColor("0EB23C");
		public override string DevtoolsMapName(AbstractCreature acrit) => "FL";
		public override IEnumerable<string> WorldFileAliases() => new string[2] { "ForestLizard", "Forest" };

		public override IEnumerable<RoomAttractivenessPanel.Category> DevtoolsRoomAttraction()
		{
			return new RoomAttractivenessPanel.Category[3]
			{
				RoomAttractivenessPanel.Category.Lizards,
				RoomAttractivenessPanel.Category.LikesInside,
				RoomAttractivenessPanel.Category.LikesOutside
			};
		}

		public override CreatureTemplate CreateTemplate()
		{
			return LizardBreeds.BreedTemplate(Type, StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.LizardTemplate),
				StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.PinkLizard),
				StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.BlueLizard),
				StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.GreenLizard));
		}

		public override void EstablishRelationships()
		{
			Relationships relationships;
			relationships.Ignores(CreatureTemplate.Type.CicadaA);
			relationships.Ignores(CreatureTemplate.Type.CicadaB);
			relationships.Ignores(CreatureTemplate.Type.BigNeedleWorm);
			relationships.Ignores(CreatureTemplate.Type.Scavenger);
			relationships.HasDynamicRelationship(CreatureTemplate.Type.Slugcat, 0.8f);
			relationships.IsInPack(CreatureTemplate.Type.YellowLizard, 1f);
			relationships.IsInPack(DiversityEnums.CreatureTemplateType.ForestLizard, 1f);
			relationships.Antagonizes(CreatureTemplate.Type.JetFish, 1f);

			relationships.Eats(CreatureTemplate.Type.SeaLeech, 1f);
			relationships.Eats(CreatureTemplate.Type.Leech, 1f);
			relationships.Eats(CreatureTemplate.Type.Fly, 1f);
			relationships.Eats(CreatureTemplate.Type.SmallCentipede, 0.8f);
			relationships.Eats(CreatureTemplate.Type.SmallNeedleWorm, 0.8f);
			relationships.Eats(CreatureTemplate.Type.LanternMouse, 0.75f);
			relationships.Eats(CreatureTemplate.Type.EggBug, 0.4f);
			relationships.EatenBy(CreatureTemplate.Type.BrotherLongLegs, 1f);
			relationships.EatenBy(CreatureTemplate.Type.DaddyLongLegs, 1f);
			relationships.EatenBy(CreatureTemplate.Type.BlueLizard, 0.5f);
			relationships.EatenBy(CreatureTemplate.Type.KingVulture, 0.5f);
			relationships.EatenBy(CreatureTemplate.Type.Vulture, 0.5f);
			relationships.EatenBy(CreatureTemplate.Type.BigSpider, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.GreenLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.PinkLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.RedLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.SpitterSpider, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.DropBug, 0.2f);

			relationships.FearedBy(CreatureTemplate.Type.LanternMouse, 0.7f);
			relationships.FearedBy(CreatureTemplate.Type.CicadaA, 0.3f);
			relationships.FearedBy(CreatureTemplate.Type.CicadaB, 0.3f);
			relationships.FearedBy(CreatureTemplate.Type.JetFish, 0.2f);

			relationships.Fears(CreatureTemplate.Type.BigEel, 1f);
			relationships.Fears(CreatureTemplate.Type.BrotherLongLegs, 1f);
			relationships.Fears(CreatureTemplate.Type.DaddyLongLegs, 1f);
			relationships.Fears(CreatureTemplate.Type.RedCentipede, 1f);
			relationships.Fears(CreatureTemplate.Type.RedLizard, 1f);
			relationships.Fears(CreatureTemplate.Type.MirosBird, 0.75f);

			relationships.MakesUncomfortable(CreatureTemplate.Type.Centipede, 0.8f);
			relationships.MakesUncomfortable(CreatureTemplate.Type.Scavenger, 0.5f);
			relationships.MakesUncomfortable(CreatureTemplate.Type.Slugcat, 0.2f);
			if (ModManager.DLCShared)
			{
				relationships.Rivals(DLCSharedEnums.CreatureTemplateType.ZoopLizard, 0.65f);
				relationships.Ignores(DLCSharedEnums.CreatureTemplateType.ScavengerElite);

				relationships.Eats(DLCSharedEnums.CreatureTemplateType.JungleLeech, 1f);
				relationships.Eats(DLCSharedEnums.CreatureTemplateType.Yeek, 0.75f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.TerrorLongLegs, 1f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.MirosVulture, 1f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.MotherSpider, 0.75f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.AquaCenti, 0.75f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.StowawayBug, 0.5f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.SpitLizard, 0.3f);

				relationships.Fears(DLCSharedEnums.CreatureTemplateType.Inspector, 1f);
				relationships.Fears(DLCSharedEnums.CreatureTemplateType.MirosVulture, 1f);
				relationships.Fears(DLCSharedEnums.CreatureTemplateType.TerrorLongLegs, 1f);
				relationships.FearedBy(DLCSharedEnums.CreatureTemplateType.Yeek, 0.5f);

				relationships.MakesUncomfortable(DLCSharedEnums.CreatureTemplateType.ScavengerElite, 0.25f);
			}
			if (ModManager.MSC)
			{
				relationships.Ignores(MoreSlugcatsEnums.CreatureTemplateType.ScavengerKing);
				relationships.Ignores(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);
				relationships.EatenBy(MoreSlugcatsEnums.CreatureTemplateType.HunterDaddy, 1f);
				relationships.Fears(MoreSlugcatsEnums.CreatureTemplateType.HunterDaddy, 1f);
				relationships.Fears(MoreSlugcatsEnums.CreatureTemplateType.TrainLizard, 1f);
				relationships.MakesUncomfortable(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC, 0.4f);
			}
			if (ModManager.Watcher)
			{
				relationships.IgnoredBy(WatcherEnums.CreatureTemplateType.Loach);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.SkyWhale);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.Barnacle);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.FireSprite);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.ScavengerDisciple);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.ScavengerTemplar);

				relationships.Eats(WatcherEnums.CreatureTemplateType.Rat, 1f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.Frog, 0.75f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.SandGrub, 0.45f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.SmallMoth, 0.45f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.Tardigrade, 0.25f);
				relationships.EatenBy(WatcherEnums.CreatureTemplateType.RotLoach, 0.75f);
				relationships.EatenBy(WatcherEnums.CreatureTemplateType.BigMoth, 0.55f);

				relationships.Fears(WatcherEnums.CreatureTemplateType.Loach, 0.75f);
				relationships.Fears(WatcherEnums.CreatureTemplateType.RotLoach, 0.75f);
				relationships.FearedBy(WatcherEnums.CreatureTemplateType.Rat, 0.75f);
				relationships.FearedBy(WatcherEnums.CreatureTemplateType.SmallMoth, 0.45f);
				relationships.FearedBy(WatcherEnums.CreatureTemplateType.SandGrub, 0.45f);
				relationships.FearedBy(WatcherEnums.CreatureTemplateType.Frog, 0.25f);
				relationships.FearedBy(WatcherEnums.CreatureTemplateType.Tardigrade, 0.15f);

				relationships.MakesUncomfortable(WatcherEnums.CreatureTemplateType.DrillCrab, 0.7f);
				relationships.MakesUncomfortable(WatcherEnums.CreatureTemplateType.BoxWorm, 0.35f);
				relationships.MakesUncomfortable(WatcherEnums.CreatureTemplateType.ScavengerTemplar, 0.25f);
				relationships.MakesUncomfortable(WatcherEnums.CreatureTemplateType.ScavengerDisciple, 0.15f);
			}
		}

		public override ArtificialIntelligence CreateRealizedAI(AbstractCreature acrit) => new ForestLizardAI(acrit, acrit.world);
		public override Creature CreateRealizedCreature(AbstractCreature acrit) => new ForestLizard(acrit, acrit.world);
		public override CreatureState CreateState(AbstractCreature acrit) => new LizardState(acrit);
		public override void LoadResources(RainWorld rainWorld) { }
		public override CreatureTemplate.Type ArenaFallback() => CreatureTemplate.Type.YellowLizard;
	}
}