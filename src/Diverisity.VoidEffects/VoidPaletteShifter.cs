using BepInEx.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Diversity
{
    public class VoidPaletteShifter
    {
        private RoomCamera camera;
        private int ghostPaletteIndex;
        private float currentIntensity = 0f;
        private float targetIntensity = 0f;
        private bool isActive = false;
        private float transitionSpeed = 0.05f;
        private bool isTransitioningOut = false;
        private float exitTransitionDuration = 120f;
        private float exitTransitionTimer = 0f;
        private int originalPaletteB = -1;
        private int originalPaletteA = 0;
        private float originalPaletteBlend = 0f;
        private bool hasOriginalState = false;
        private bool forceMaintain = false;
        private float maintainIntensity = 0f;
        private bool isRestoring = false;
        private float restoreProgress = 0f;
        private float restoreSpeed = 0.05f;
        private static Dictionary<RoomCamera, VoidPaletteShifter> activeShifters = new Dictionary<RoomCamera, VoidPaletteShifter>();

        public VoidPaletteShifter(RoomCamera roomCamera)
		{
			if (roomCamera == null)
			{
				Plugin.Logger?.Log(LogLevel.Error, "GhostPaletteShifter: roomCamera is null!");
				throw new ArgumentNullException(nameof(roomCamera));
			}
			if (roomCamera.room == null)
			{
				Plugin.Logger?.Log(LogLevel.Error, "GhostPaletteShifter: roomCamera.room is null!");
				throw new ArgumentException("RoomCamera must have a valid room");
			}
			camera = roomCamera;
            ghostPaletteIndex = 80733;
        }

        public void StartPaletteTransition(float intensity = 0.6f)
		{
			if (camera == null)
			{
				Plugin.Logger?.Log(LogLevel.Error, "GhostPaletteShifter.StartPaletteTransition: camera is null!");
				return;
			}

			if (camera.room == null)
			{
				Plugin.Logger?.Log(LogLevel.Error, "GhostPaletteShifter.StartPaletteTransition: camera.room is null!");
				return;
			}

			if (!activeShifters.ContainsKey(camera)) activeShifters[camera] = this;
            if (!hasOriginalState)
            {
                originalPaletteB = camera.paletteB;
                originalPaletteA = camera.paletteA;
                originalPaletteBlend = camera.room.roomSettings.fadePalette.palette;
                hasOriginalState = true;
            }

            targetIntensity = intensity;
            currentIntensity = intensity;
            isRestoring = false;
            restoreProgress = 0f;
            isActive = true;
            isTransitioningOut = false;
            forceMaintain = true;
            exitTransitionTimer = 0f;

            ApplyPaletteEffect();
        }

        public void MaintainPalette(float intensity)
        {
            if (camera == null) return;

            maintainIntensity = intensity;
            forceMaintain = true;
            isActive = true;
            isTransitioningOut = false;
            exitTransitionTimer = 0f;

            if (!isTransitioningOut)
            {
                targetIntensity = intensity;
            }

            ApplyPaletteEffect();
        }

        public void StartExitTransition(float durationInFrames = 120f)
        {
            if (camera == null || !isActive) return;

            exitTransitionDuration = durationInFrames;
            exitTransitionTimer = durationInFrames;
            isTransitioningOut = true;
            forceMaintain = false;
            targetIntensity = 0f;
        }

        public void Update(bool eu)
        {
            if (camera == null || !isActive) return;

            if (forceMaintain)
            {
                currentIntensity = maintainIntensity;
                ApplyPaletteEffect();
                return;
            }

            if (isTransitioningOut)
            {
                exitTransitionTimer -= 1f;

                if (exitTransitionTimer <= 0f)
                {
                    currentIntensity = 0f;
                    isActive = false;
                    isTransitioningOut = false;
                    RemovePaletteEffect();
                    activeShifters.Remove(camera);
                    return;
                }

                float exitProgress = 1f - (exitTransitionTimer / exitTransitionDuration);
                currentIntensity = Mathf.Lerp(maintainIntensity, 0f, exitProgress);
            }
            else
            {
                currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, transitionSpeed);
            }

            if (isRestoring)
            {
                restoreProgress += restoreSpeed;
                if (restoreProgress >= 1f)
                {
                    restoreProgress = 1f;
                    isRestoring = false;
                    isActive = false;
                    RemovePaletteEffect();
                    activeShifters.Remove(camera);
                }
                else
                {
                    float ghostIntensity = currentIntensity * (1f - restoreProgress);
                    camera.ChangeFadePalette(ghostPaletteIndex, ghostIntensity);
                }
            }

            if (currentIntensity > 0.001f)
            {
                ApplyPaletteEffect();
            }
            else if (isActive && currentIntensity <= 0.001f)
            {
                isActive = false;
                RemovePaletteEffect();
                activeShifters.Remove(camera);
            }
        }

        public void UpdateIntensity(float newIntensity)
        {
            if (!isActive || isTransitioningOut) return;

            targetIntensity = newIntensity;

            if (Mathf.Abs(newIntensity - currentIntensity) > 0.3f)
            {
                transitionSpeed = 0.1f;
            }
            else
            {
                transitionSpeed = 0.05f;
            }
        }

        private void ApplyPaletteEffect()
        {
            if (camera == null || currentIntensity < 0.001f)
            {
                RemovePaletteEffect();
                return;
            }

            camera.ChangeFadePalette(ghostPaletteIndex, currentIntensity);
        }

        public void EndTransition(bool immediate = false)
        {
            if (immediate)
            {
                currentIntensity = 0f;
                targetIntensity = 0f;
                isActive = false;
                isTransitioningOut = false;
                forceMaintain = false;
                RemovePaletteEffect();
            }
            else
            {
                StartExitTransition(120f);
            }
        }

        public static void ForceRestoreAllPalettes()
        {
            var camerasToRestore = activeShifters.Keys.ToList();
            foreach (var cam in camerasToRestore)
            {
                if (activeShifters.TryGetValue(cam, out var shifter))
                {
                    shifter.ForceFullRestore();
                }
                else
                {
                    cam.ChangeFadePalette(cam.paletteB, 0f);
                }
            }
            activeShifters.Clear();
        }

        private void RemovePaletteEffect()
        {
            if (camera == null) return;
            if (hasOriginalState)
            {
                camera.ChangeFadePalette(originalPaletteB, originalPaletteBlend);
            }
            else
            {
                camera.ChangeFadePalette(camera.paletteB, 0f);
            }
        }

        public void ForceFullRestore()
        {
            if (camera == null) return;

            RemovePaletteEffect();

            currentIntensity = 0f;
            targetIntensity = 0f;
            isActive = false;
            isTransitioningOut = false;
            forceMaintain = false;
            isRestoring = false;
            hasOriginalState = false;

            if (originalPaletteB != -1)
            {
                camera.ChangeFadePalette(originalPaletteB, 0f);
            }
            else
            {
                camera.ChangeFadePalette(camera.paletteB, 0f);
            }

            activeShifters.Remove(camera);
        }

        public void StopTransition()
        {
            ForceFullRestore();
        }

        public bool IsTransitioning => isActive && Mathf.Abs(currentIntensity - targetIntensity) > 0.01f;
        public bool IsMaintaining => isActive && forceMaintain;
        public bool IsExiting => isTransitioningOut;
        public bool IsRestoring => isRestoring;
        public bool IsActive => isActive && currentIntensity > 0.001f;
        public float CurrentIntensity => currentIntensity;
        public float ExitProgress => isTransitioningOut ? (exitTransitionTimer / exitTransitionDuration) : 1f;
    }
}