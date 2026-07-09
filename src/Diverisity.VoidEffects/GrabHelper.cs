using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
    public static class AttunedGrabManager
    {
        private static readonly Dictionary<BodyChunk, float> originalMasses = new();
        private static readonly HashSet<Creature> currentlyLightened = new();

        private const float LightnessFactor = 2f;
        private const float MinMass = 0.005f;

        public static void Update(Player self, bool attuned)
        {
            if (self == null || self.grasps == null) return;

            if (attuned)
            {
                for (int i = 0; i < self.grasps.Length; i++)
                {
                    if (self.grasps[i]?.grabbed is Creature creature && creature.bodyChunks != null)
                    {
                        if (!currentlyLightened.Contains(creature)) currentlyLightened.Add(creature);

                        foreach (var chunk in creature.bodyChunks)
                        {
                            if (!originalMasses.ContainsKey(chunk)) originalMasses[chunk] = chunk.mass;

                            float targetMass = Mathf.Max(MinMass, originalMasses[chunk] * LightnessFactor);
                            chunk.mass = Mathf.Lerp(chunk.mass, targetMass, 0.1f);

                            if (chunk.vel.magnitude > 20f) chunk.vel = chunk.vel.normalized * 20f;
                        }

                        creature.bounce = Mathf.Lerp(creature.bounce, 0.1f, 0.1f);
                        creature.surfaceFriction = Mathf.Lerp(creature.surfaceFriction, 0.6f, 0.1f);
                    }
                }
            }
            else
            {
                RestoreAllMasses();
            }
        }

        public static void RestoreAllMasses()
        {
            foreach (var pair in originalMasses)
            {
                if (pair.Key != null)
                {
                    pair.Key.mass = pair.Value;
                    if (pair.Key.owner is Creature c)
                    {
                        c.surfaceFriction = 0.5f;
                        c.bounce = 0.2f;
                    }
                }
            }

            originalMasses.Clear();
            currentlyLightened.Clear();
        }

        public static void RestoreCreature(Creature creature)
        {
            if (creature == null || !currentlyLightened.Contains(creature)) return;

            foreach (var chunk in creature.bodyChunks)
            {
                if (chunk != null && originalMasses.TryGetValue(chunk, out float mass))
                {
                    chunk.mass = Mathf.Lerp(chunk.mass, mass, 0.1f);
                    originalMasses.Remove(chunk);
                }
            }

            currentlyLightened.Remove(creature);
        }
    }
}