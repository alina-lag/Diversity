using MoreSlugcats;

namespace Diversity
{
    internal class EndingCleaner
    {
        public void SceneSetup(Player player)
        {
            if (darkPup == null)
            {
                darkPup = new AbstractCreature(player.room.world, StaticWorld.GetCreatureTemplate(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC), null,
                    new WorldCoordinate(player.room.abstractRoom.index, 87, 8, -1), player.room.game.GetNewID());
                darkPup.ID.setAltSeed(15527);
                darkPup.state = new PlayerNPCState(darkPup, player.abstractCreature.world.game.FirstAlivePlayerIndex);
                player.room.abstractRoom.AddEntity(darkPup);
                darkPup.RealizeInRoom();
            }
            AbstractCreature firstAlivePlayer = player.room.game.FirstAlivePlayer;
            if (firstAlivePlayer != null && firstAlivePlayer.realizedCreature != null)
            {
                darkPup.state.socialMemory.GetOrInitiateRelationship(firstAlivePlayer.ID).InfluenceLike(1f);
                darkPup.state.socialMemory.GetOrInitiateRelationship(firstAlivePlayer.ID).InfluenceTempLike(1f);
            }
        }
        public AbstractCreature darkPup;
    }
}