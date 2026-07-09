namespace Diversity
{
    internal class HookerPlantFruitObject : UpdatableAndDeletable
    {
        public HookerPlantFruitObject(Room room, PlacedObject placedObject)
        {
            if (room.abstractRoom.firstTimeRealized)
            {
                int placedObjectIndex = room.roomSettings.placedObjects.IndexOf(placedObject);
                HookerPlantFruitData HookerPlantFruitData = (HookerPlantFruitData)placedObject.data;
                if (!(room.game.session is StoryGameSession storyGameSession) || !storyGameSession.saveState.ItemConsumed(room.world, karmaFlower: false, room.abstractRoom.index, placedObjectIndex))
                {
                    AbstractConsumable abstractConsumable = new AbstractConsumable(room.world, DiversityEnums.AbstractObjectType.HookerPlantFruit, null, room.GetWorldCoordinate(placedObject.pos), room.game.GetNewID(), room.abstractRoom.index, placedObjectIndex, new PlacedObject.ConsumableObjectData(placedObject))
                    {
                        isConsumed = false,
                        minCycles = HookerPlantFruitData.MinCycles,
                        maxCycles = HookerPlantFruitData.MaxCycles
                    };
                    abstractConsumable = new HookerPlantFruitAbstract(room.world, null, room.GetWorldCoordinate(placedObject.pos), room.game.GetNewID(), room.abstractRoom.index, placedObjectIndex, new PlacedObject.ConsumableObjectData(placedObject));
                    room.abstractRoom.entities.Add(abstractConsumable);
                }
            }

            Destroy();
        }
    }
}