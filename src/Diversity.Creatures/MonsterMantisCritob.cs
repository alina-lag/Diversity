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
	public class MonsterMantisCritob : Critob
	{
		internal MonsterMantisCritob() : base(DiversityEnums.CreatureTemplateType.MonsterMantis)
		{
			Icon = new SimpleIcon("Kill_Yellow_Lizard", Custom.hexToColor("0EB238"));
			LoadedPerformanceCost = 100f;
			SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.5f);
			RegisterUnlock(KillScore.Configurable(2), DiversityEnums.SandboxUnlockID.MonsterMantis, null, 0);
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
		public override string DevtoolsMapName(AbstractCreature acrit) => "MM";
		public override IEnumerable<string> WorldFileAliases() => new string[2] { "MonsterMantis", "Mantis" };
		public override IEnumerable<RoomAttractivenessPanel.Category> DevtoolsRoomAttraction()
		{
			return new RoomAttractivenessPanel.Category[3]
			{
				RoomAttractivenessPanel.Category.Flying,
				RoomAttractivenessPanel.Category.LikesInside,
				RoomAttractivenessPanel.Category.LikesOutside
			};
		}

		public override CreatureTemplate CreateTemplate()
		{
			CreatureTemplate creatureTemplate = new CreatureFormula(CreatureTemplate.Type.BigNeedleWorm, ((Critob)this).Type, "MonsterMantis")
			{
				DefaultRelationship = new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, 0.5f),  
				DamageResistances = new AttackResist
				{
					Base = 2f,
					Stab = 15f,
					Bite = 20f,
					Explosion = 2f
				},
				StunResistances = new AttackResist
				{
					Base = 2f,
					Stab = 50f,
					Bite = 50f
				},
				HasAI = true,
				Pathing = PreBakedPathing.Ancestral(CreatureTemplate.Type.LizardTemplate)
			}.IntoTemplate();
			creatureTemplate.meatPoints = 3;
			creatureTemplate.visualRadius = 2000f;
			creatureTemplate.waterVision = 10f;
			creatureTemplate.stowFoodInDen = true;
			creatureTemplate.throughSurfaceVision = 5f;
			creatureTemplate.dangerousToPlayer = 2f;
			creatureTemplate.bodySize = 5f;
			creatureTemplate.waterRelationship = CreatureTemplate.WaterRelationship.AirAndSurface;
			creatureTemplate.lungCapacity = 5f;
			creatureTemplate.canSwim = false;
			creatureTemplate.canFly = true;
			creatureTemplate.scaryness = 40f;
			creatureTemplate.usesCreatureHoles = true;
			creatureTemplate.usesRegionTransportation = true;
			creatureTemplate.shortcutColor = new Color(1f, 1f, 1f);
			return creatureTemplate;
		}

		public override void EstablishRelationships()
		{
			Relationships relationships;
			relationships.HasDynamicRelationship(CreatureTemplate.Type.Slugcat, 0.8f);
			relationships.Rivals(CreatureTemplate.Type.BlueLizard, 0.65f);
			relationships.IsInPack(DiversityEnums.CreatureTemplateType.MonsterMantis, 1f);
			relationships.Eats(CreatureTemplate.Type.SeaLeech, 1f);
			relationships.Eats(CreatureTemplate.Type.Leech, 1f);
			relationships.Eats(CreatureTemplate.Type.Fly, 1f);
			relationships.Eats(CreatureTemplate.Type.Scavenger, 0f);
			relationships.EatenBy(CreatureTemplate.Type.DaddyLongLegs, 1f);
			relationships.EatenBy(CreatureTemplate.Type.BlueLizard, 0.5f);
			relationships.EatenBy(CreatureTemplate.Type.Vulture, 0.5f);
			relationships.EatenBy(CreatureTemplate.Type.GreenLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.PinkLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.RedLizard, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.BigSpider, 0.3f);
			relationships.EatenBy(CreatureTemplate.Type.DropBug, 0.2f);
			relationships.FearedBy(CreatureTemplate.Type.LanternMouse, 0.7f);
			relationships.FearedBy(CreatureTemplate.Type.CicadaA, 0.3f);
			relationships.FearedBy(CreatureTemplate.Type.JetFish, 0.2f);
			relationships.MakesUncomfortable(CreatureTemplate.Type.Centipede, 0.8f);
			relationships.MakesUncomfortable(CreatureTemplate.Type.Scavenger, 0.5f);
			relationships.MakesUncomfortable(CreatureTemplate.Type.Slugcat, 0.2f);
			if (ModManager.DLCShared)
			{
				relationships.Eats(DLCSharedEnums.CreatureTemplateType.ScavengerElite, 0f);
				relationships.Eats(DLCSharedEnums.CreatureTemplateType.JungleLeech, 1f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.TerrorLongLegs, 1f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.MirosVulture, 1f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.MotherSpider, 0.75f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.AquaCenti, 0.75f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.StowawayBug, 0.5f);
				relationships.EatenBy(DLCSharedEnums.CreatureTemplateType.SpitLizard, 0.3f);
				relationships.FearedBy(DLCSharedEnums.CreatureTemplateType.Yeek, 0.5f);
				relationships.MakesUncomfortable(DLCSharedEnums.CreatureTemplateType.ScavengerElite, 0.25f);
			}
			if (ModManager.MSC)
			{
				relationships.Eats(MoreSlugcatsEnums.CreatureTemplateType.ScavengerKing, 0f);
				relationships.Eats(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC, 0f);
				relationships.MakesUncomfortable(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC, 0.4f);
			}
			if (ModManager.Watcher)
			{
				relationships.IgnoredBy(WatcherEnums.CreatureTemplateType.Loach);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.SkyWhale);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.Barnacle);
				relationships.Ignores(WatcherEnums.CreatureTemplateType.FireSprite);
				relationships.Eats(WatcherEnums.CreatureTemplateType.Tardigrade, 1f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.ScavengerDisciple, 0f);
				relationships.Eats(WatcherEnums.CreatureTemplateType.ScavengerTemplar, 0f);
				relationships.EatenBy(WatcherEnums.CreatureTemplateType.RotLoach, 0.75f);
				relationships.EatenBy(WatcherEnums.CreatureTemplateType.BigMoth, 0.55f);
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

		public override ArtificialIntelligence CreateRealizedAI(AbstractCreature acrit) => new MonsterMantisAI(acrit, acrit.world);
		public override Creature CreateRealizedCreature(AbstractCreature acrit) => new MonsterMantis(acrit, acrit.world);
		public override CreatureState CreateState(AbstractCreature acrit) => new HealthState(acrit);
		public override void LoadResources(RainWorld rainWorld) { }
		public override CreatureTemplate.Type ArenaFallback() => CreatureTemplate.Type.BigNeedleWorm;
	}
}