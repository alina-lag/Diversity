using BepInEx.Logging;
using DevInterface;
using Pom;
using RWCustom;
using System;
using UnityEngine;

namespace Diversity
{
    public class SpinipRepresentation : PlacedObjectRepresentation
    {
        public class SpinipPanel : Panel, IDevUISignals
        {
            public class SpinipSlider : Slider
            {
                public SpinipSlider(DevUI owner, string IDstring, DevUINode parentNode, Vector2 pos, string title) : base(owner, IDstring, parentNode, pos, title, inheritButton: false, 110f) { }

                public override void NubDragged(float nubPos)
                {
                    string iDstring = IDstring;
                    var representation = parentNode.parentNode as SpinipRepresentation;
                    var spinipData = representation.pObj.data as SpinipData;

                    if (iDstring == "Thread_Slider")
                    {
                        spinipData.threadLengthBonus = Mathf.Max(1, (int)(nubPos * 50f));
                    }
                    else if (iDstring == "Scale_Slider")
                    {
                        spinipData.scale = Mathf.Max(0.1f, nubPos * 4f);
                    }
                    else if (iDstring == "Glow_Slider")
                    {
                        spinipData.glowFactor = nubPos;
                    }

                    if (representation.plant != null)
                    {
                        representation.plant.UpdateParameters(spinipData.scale, spinipData.forShow, spinipData.threadsOnly, spinipData.threadLengthBonus, spinipData.glowFactor);
                    }
                    parentNode.parentNode.Refresh();
                    Refresh();
                }

                public override void Refresh()
                {
                    base.Refresh();
                    var spinipData = (parentNode.parentNode as SpinipRepresentation).pObj.data as SpinipData;

                    if (IDstring == "Thread_Slider")
                    {
                        float num = spinipData.threadLengthBonus / 50f;
                        base.NumberText = spinipData.threadLengthBonus.ToString();
                        RefreshNubPos(num);
                    }
                    else if (IDstring == "Scale_Slider")
                    {
                        float num = spinipData.scale / 4f;
                        base.NumberText = spinipData.scale.ToString("F1");
                        RefreshNubPos(num);
                    }
                    else if (IDstring == "Glow_Slider")
                    {
                        base.NumberText = spinipData.glowFactor.ToString("F2");
                        RefreshNubPos(spinipData.glowFactor);
                    }
                }
            }

            private RGBSelectPanel.RGBSelectButton colorButton;

            public SpinipPanel(DevUI owner, string IDstring, DevUINode parentNode, Vector2 pos) : base(owner, IDstring, parentNode, pos, new Vector2(250f, 125f), "Spinip Plant")
            {
                try
                {
                    var spinipData = (parentNode as SpinipRepresentation).pObj.data as SpinipData;
                    subNodes.Add(colorButton = new RGBSelectPanel.RGBSelectButton(
                        owner, "Color_Button", this, new Vector2(5f, 85f), 120f, "Color", spinipData.plantColor, "Select Plant Color"));
                    subNodes.Add(new SpinipSlider(owner, "Thread_Slider", this, new Vector2(5f, 65f), "Thread Length: "));
                    subNodes.Add(new SpinipSlider(owner, "Scale_Slider", this, new Vector2(5f, 45f), "Scale: "));
                    subNodes.Add(new SpinipSlider(owner, "Glow_Slider", this, new Vector2(5f, 25f), "Glow: "));
                    subNodes.Add(new Button(owner, "Decorative_Button", this, new Vector2(5f, 5f), 120f, spinipData.forShow ? "Decorative: YES" : "Decorative: NO"));
                    subNodes.Add(new Button(owner, "Threads_Button", this, new Vector2(130f, 5f), 115f, spinipData.threadsOnly ? "Threads Only" : "Full Plant"));
                }
                catch (Exception ex)
                {
                    Plugin.Logger?.Log(LogLevel.Error, $"Error creating SpinipPanel: {ex.Message}");
                }
            }

            public override void Move(Vector2 newPos)
            {
                base.Move(newPos);
                parentNode.Refresh();
            }

            public override void Refresh()
            {
                base.Refresh();
            }

            public void Signal(DevUISignalType type, DevUINode sender, string message)
			{
				try
				{
					if (sender == null || string.IsNullOrEmpty(sender.IDstring)) return;

					var representation = parentNode as SpinipRepresentation;
					if (representation?.pObj?.data is not SpinipData spinipData) return;

					switch (sender.IDstring)
					{
						case "Decorative_Button":
							spinipData.forShow = !spinipData.forShow;
							(sender as Button).Text = spinipData.forShow ? "Decorative: YES" : "Decorative: NO";
							break;
						case "Threads_Button":
							spinipData.threadsOnly = !spinipData.threadsOnly;
							(sender as Button).Text = spinipData.threadsOnly ? "Threads Only" : "Full Plant";
							break;
						case "Color_Button":
							spinipData.plantColor = colorButton.actualValue;
							break;
					}

					if (representation.plant != null)
					{
						representation.plant.UpdateParameters(spinipData.scale, spinipData.forShow, spinipData.threadsOnly, spinipData.threadLengthBonus, spinipData.glowFactor);
					}
				}
				catch (InvalidOperationException ex) when (ex.Message.Contains("Sequence contains no elements"))

				{
					Plugin.Logger?.LogError($"EffExt error in SpinipPanel.Signal: {ex.Message}");
				}
			}
        }

        private Spinip plant;

        public SpinipRepresentation(DevUI owner, string IDstring, DevUINode parentNode, PlacedObject pObj, string name) : base(owner, IDstring, parentNode, pObj, name)
        {
            try
            {
                if (pObj.data == null)
                {
                    Plugin.Logger?.Log(LogLevel.Info, "Creating new SpinipData for null data");
                    pObj.data = new SpinipData(pObj);
                }

                SpinipData data = pObj.data as SpinipData;
                subNodes.Add(new Handle(owner, "Rad_Handle", this, new Vector2(0f, 100f)));
                (subNodes[subNodes.Count - 1] as Handle).pos = data.handlePos;

                fSprites.Add(new FSprite("Futile_White"));
                owner.placedObjectsContainer.AddChild(fSprites[1]);
                fSprites[1].shader = owner.room.game.rainWorld.Shaders["VectorCircle"];

                fSprites.Add(new FSprite("pixel"));
                owner.placedObjectsContainer.AddChild(fSprites[2]);
                fSprites[2].anchorY = 0f;

                fSprites.Add(new FSprite("pixel"));
                owner.placedObjectsContainer.AddChild(fSprites[3]);
                fSprites[3].anchorY = 0f;

                subNodes.Add(new SpinipPanel(owner, "Spinip_Control_Panel", this, new Vector2(0f, 100f)));
                (subNodes[subNodes.Count - 1] as SpinipPanel).pos = data.panelPos;

                plant = FindSpinipInRoom(owner.room, pObj.pos);
                Plugin.Logger?.Log(LogLevel.Debug, $"Spinip found: {plant != null}");

                if (plant != null)
                {
                    plant.UpdateParameters(data.scale, data.forShow, data.threadsOnly, data.threadLengthBonus, data.glowFactor, data.plantColor);
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.Log(LogLevel.Error, $"Error in SpinipRepresentation constructor: {ex.Message}");
            }
        }

        public override void Refresh()
        {
            try
            {
                base.Refresh();
				if (subNodes == null || subNodes.Count < 2) return;

				if (!(subNodes[0] is Handle handle) || !(subNodes[1] is SpinipPanel panel)) return;

				MoveSprite(1, absPos);
                fSprites[1].scale = handle.pos.magnitude / 8f;
                fSprites[1].alpha = 2f / handle.pos.magnitude;

                MoveSprite(2, absPos);
                fSprites[2].scaleY = handle.pos.magnitude;
                fSprites[2].rotation = Custom.AimFromOneVectorToAnother(absPos, handle.absPos);

                MoveSprite(3, absPos);
                fSprites[3].scaleY = panel.pos.magnitude;
                fSprites[3].rotation = Custom.AimFromOneVectorToAnother(absPos, panel.absPos);

                SpinipData data = pObj.data as SpinipData;
                data.handlePos = handle.pos;
                data.panelPos = panel.pos;

                if (plant != null)
                {
                    plant.UpdateParameters(data.scale, data.forShow, data.threadsOnly, data.threadLengthBonus, data.glowFactor);
                    plant.rad = data.handlePos.magnitude;
                    if (plant.room != null && plant.abstractPhysicalObject != null)
                    {
                        plant.abstractPhysicalObject.pos = owner.room.GetWorldCoordinate(pObj.pos);
                        plant.firstChunk.HardSetPosition(pObj.pos);
                    }
                }
                else
                {
                    plant = FindSpinipInRoom(owner.room, pObj.pos);
                    if (plant != null)
                    {
                        plant.UpdateParameters(data.scale, data.forShow, data.threadsOnly, data.threadLengthBonus, data.glowFactor);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.Log(LogLevel.Error, $"Error in SpinipRepresentation.Refresh: {ex.Message}");
            }
        }

        private Spinip FindSpinipInRoom(Room room, Vector2 pos)
		{
			try
			{
				if (room?.physicalObjects == null)
				{
					Plugin.Logger?.Log(LogLevel.Debug, "FindSpinipInRoom: room or physicalObjects is null");
					return null;
				}

				for (int i = 0; i < room.physicalObjects.Length; i++)
				{
					if (room.physicalObjects[i] == null) continue;

					foreach (var physObj in room.physicalObjects[i])
					{
						if (physObj is Spinip spinip && spinip.firstChunk != null && Custom.DistLess(spinip.firstChunk.pos, pos, 20f))
						{
							return spinip;
						}
					}
				}
				return null;
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error finding Spinip in room: {ex.Message}");
				return null;
			}
		}
    }
}