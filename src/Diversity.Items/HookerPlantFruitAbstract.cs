using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
	internal sealed class HookerPlantFruitAbstract : AbstractConsumable
	{
		public float fireCharge;
		public bool shouldBeAttached;
		public bool hasBlueFire;

		public HookerPlantFruitAbstract(World world, PhysicalObject realizedObject,
			WorldCoordinate pos, EntityID ID, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData consumableObjectData)
			: base(world, DiversityEnums.AbstractObjectType.HookerPlantFruit, realizedObject, pos, ID, originRoom, placedObjectIndex, consumableObjectData)
		{
			if (consumableObjectData != null)
			{
				minCycles = consumableObjectData.minRegen;
				maxCycles = consumableObjectData.maxRegen;
			}
			else
			{
				minCycles = 2;
				maxCycles = 5;
			}
			isFresh = true;
		}

		public override void Realize()
		{
			base.Realize();
			if (realizedObject != null) return;

			var fruit = new HookerPlantFruit(this, world);
			realizedObject = fruit;
		}

		public override void Consume()
		{
			if (isConsumed) return;

			isConsumed = true;
			shouldBeAttached = false;
		}
	}
}