using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
	internal static class ForestLizardEx
	{
		internal static class ForestCmd
		{
			public class State
			{
				public int ignorePickupTimer;
				public int backoffTimer;
				public WorldCoordinate backoffDest;

				public int taskLockTimer;

				public float lastDist;
				public int noProgressFrames;

				public int forceCarryTimer;
				public AbstractPhysicalObject carriedAPO;

				public AbstractPhysicalObject lastDelivered;
				public ClimbBias climbBias = ClimbBias.Neutral;
				public int climbBiasTTL = 0;
			}
			public enum ClimbBias { Neutral, Prefer, Avoid }

			static readonly Dictionary<ForestLizardAI, State> _st = new();
			public static State ST(ForestLizardAI ai)
			{
				if (!_st.TryGetValue(ai, out var s)) _st[ai] = s = new State();
				return s;
			}
		}
		internal static bool IsFloor(Room room, int x, int y)
		{
			var t = room.GetTile(x, y);
			return !t.Solid && y > 0 && room.GetTile(x, y - 1).Solid;
		}

		internal static WorldCoordinate GroundedDestNear(Room room, WorldCoordinate wish, int rad = 6)
		{
			int rx = wish.x, ry = wish.y;
			int bestX = rx, bestY = ry, bestScore = int.MaxValue;

			for (int r = 0; r <= rad; r++)
			{
				for (int dx = -r; dx <= r; dx++)
				{
					int dy = r - Math.Abs(dx);
					for (int sy = -1; sy <= 1; sy += 2)
					{
						int x = rx + dx, y = ry + dy * sy;
						if (x < 0 || y < 0 || x >= room.TileWidth || y >= room.TileHeight) continue;
						if (!IsFloor(room, x, y)) continue;
						int score = Math.Abs(x - rx) + Math.Abs(y - ry);
						if (score < bestScore) { bestScore = score; bestX = x; bestY = y; }
					}
				}
			}
			return new WorldCoordinate(room.abstractRoom.index, bestX, bestY, wish.abstractNode);
		}

		internal static float DistPx(Vector2 a, Vector2 b) => (a - b).magnitude;
		internal static float DistToCoordPx(Room room, Vector2 from, WorldCoordinate to)
		{
			var p = room.MiddleOfTile(to);
			return DistPx(from, p);
		}

		internal static WorldCoordinate SafeDestination(Room room, WorldCoordinate want)
		{
			var t = new IntVector2(want.x, want.y);
			if (!room.GetTile(t).Solid) return want;

			for (int r = 1; r <= 6; r++)
			{
				for (int dx = -r; dx <= r; dx++)
				{
					int x1 = t.x + dx;
					int y1 = t.y - r;
					if (!room.GetTile(x1, y1).Solid) return new WorldCoordinate(want.room, x1, y1, want.abstractNode);
					int y2 = t.y + r;
					if (!room.GetTile(x1, y2).Solid) return new WorldCoordinate(want.room, x1, y2, want.abstractNode);
				}
				for (int dy = -r + 1; dy <= r - 1; dy++)
				{
					int y1 = t.y + dy;
					int x1 = t.x - r;
					if (!room.GetTile(x1, y1).Solid) return new WorldCoordinate(want.room, x1, y1, want.abstractNode);
					int x2 = t.x + r;
					if (!room.GetTile(x2, y1).Solid) return new WorldCoordinate(want.room, x2, y1, want.abstractNode);
				}
			}
			return want;
		}
		internal static void SetSafeDestination(LizardAI ai, WorldCoordinate want)
		{
			var lz = ai.creature.realizedCreature as Lizard;
			if (lz?.room == null) { ai.creature.abstractAI.SetDestination(want); return; }
			ai.creature.abstractAI.SetDestination(SafeDestination(lz.room, want));
		}

		internal static bool IsClimbish(Room room, MovementConnection connection)
		{
			try
			{
				switch (connection.type)
				{
					case MovementConnection.MovementType.ReachUp:
					case MovementConnection.MovementType.DropToClimb: return true;
				}
			}
			catch { }

			try
			{
				for (int i = 0; i < room.TileWidth; i++)
				{
					for (int j = 0; j < room.TileHeight; j++)
					{
						AItile aItile = room.aimap.getAItile(i, j);

						if (aItile.acc == AItile.Accessibility.Climb)
						{
							return true;
						}
						if (aItile.acc == AItile.Accessibility.Wall)
						{
							return true;
						}
						if (aItile.acc == AItile.Accessibility.Ceiling)
						{
							return true;
						}
					}
				}
			}
			catch { }

			int dy = connection.DestTile.y - connection.StartTile.y;
			if (Mathf.Abs(dy) >= 2) return true;

			try
			{
				var a = room.GetTile(connection.StartTile);
				var b = room.GetTile(connection.DestTile);

				if (a.verticalBeam || a.horizontalBeam || b.verticalBeam || b.horizontalBeam) return true;
			}
			catch { }

			return false;
		}

		internal static void ResetBias(ForestLizardAI ai)
		{
			var st = ForestCmd.ST(ai);
			st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Neutral;
			st.climbBiasTTL = 0;
		}
	}
}