using BepInEx.Logging;
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Diversity
{
    public class SpinipData : PlacedObject.Data
    {
        public Vector2 handlePos;
        public Vector2 panelPos;
        public int threadLengthBonus;
        public float scale;
        public bool forShow;
        public bool threadsOnly;
        public float glowFactor;
        public Color plantColor;

        public float Rad => handlePos.magnitude;

        public SpinipData(PlacedObject owner) : base(owner)
        {
            handlePos = new Vector2(0f, 100f);
            panelPos = new Vector2(100f, 100f);
            threadLengthBonus = 1;
            scale = 1f;
            forShow = false;
            threadsOnly = false;
            glowFactor = 0.6f;
            plantColor = new Color(0.3f, 0.6f, 0.2f);
        }

        private string BaseSaveString()
        {
            try
            {
                return string.Format(CultureInfo.InvariantCulture,
                    "{0}~{1}~{2}~{3}~{4}~{5}~{6}~{7}~{8}~{9}~{10}~{11}",
                    handlePos.x.ToString("F2", CultureInfo.InvariantCulture),
                    handlePos.y.ToString("F2", CultureInfo.InvariantCulture),
                    panelPos.x.ToString("F2", CultureInfo.InvariantCulture),
                    panelPos.y.ToString("F2", CultureInfo.InvariantCulture),
                    threadLengthBonus,
                    scale.ToString("F2", CultureInfo.InvariantCulture),
                    forShow ? "1" : "0",
                    threadsOnly ? "1" : "0",
                    glowFactor.ToString("F2", CultureInfo.InvariantCulture),
                    plantColor.r.ToString("F3", CultureInfo.InvariantCulture),
                    plantColor.g.ToString("F3", CultureInfo.InvariantCulture),
                    plantColor.b.ToString("F3", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Plugin.Logger?.Log(LogLevel.Error, $"Error in SpinipData.BaseSaveString: {ex.Message}");
                return "0.00~100.00~100.00~100.00~1~1.00~0~0~0.60~0.300~0.600~0.200";
            }
        }

        public override string ToString()
        {
            try
            {
                string baseString = BaseSaveString();
                baseString = SaveState.SetCustomData(this, baseString);
                return SaveUtils.AppendUnrecognizedStringAttrs(baseString, "~", unrecognizedAttributes);
            }
            catch (Exception ex)
            {
                Plugin.Logger?.Log(LogLevel.Error, $"Error in SpinipData.ToString: {ex.Message}");
                return BaseSaveString();
            }
        }

        public override void FromString(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s))
                {
                    Plugin.Logger?.Log(LogLevel.Warning, "SpinipData.FromString: string is null or empty, using defaults");
                    return;
                }

                string[] array = Regex.Split(s, "~");
                Plugin.Logger?.Log(LogLevel.Debug, $"SpinipData.FromString: Parsing {array.Length} elements");

                if (array.Length >= 12)
                {
                    handlePos.x = ParseFloat(array[0], 0f);
                    handlePos.y = ParseFloat(array[1], 100f);
                    panelPos.x = ParseFloat(array[2], 100f);
                    panelPos.y = ParseFloat(array[3], 100f);
                    threadLengthBonus = ParseInt(array[4], 1);
                    scale = ParseFloat(array[5], 1f);
                    forShow = array[6] == "1";
                    threadsOnly = array[7] == "1";
                    glowFactor = ParseFloat(array[8], 0.6f);
                    plantColor.r = ParseFloat(array[9], 0.3f);
                    plantColor.g = ParseFloat(array[10], 0.6f);
                    plantColor.b = ParseFloat(array[11], 0.2f);

                    unrecognizedAttributes = SaveUtils.PopulateUnrecognizedStringAttrs(array, 12);
                }
                else if (array.Length >= 9)
                {
                    handlePos.x = ParseFloat(array[0], 0f);
                    handlePos.y = ParseFloat(array[1], 100f);
                    panelPos.x = ParseFloat(array[2], 100f);
                    panelPos.y = ParseFloat(array[3], 100f);
                    threadLengthBonus = ParseInt(array[4], 1);
                    scale = ParseFloat(array[5], 1f);
                    forShow = array[6] == "1";
                    threadsOnly = array[7] == "1";
                    glowFactor = ParseFloat(array[8], 0.6f);
                    plantColor = new Color(0.3f, 0.6f, 0.2f);

                    unrecognizedAttributes = SaveUtils.PopulateUnrecognizedStringAttrs(array, 9);
                }
                else if (array.Length >= 8)
                {
                    handlePos.x = ParseFloat(array[0], 0f);
                    handlePos.y = ParseFloat(array[1], 100f);
                    panelPos.x = ParseFloat(array[2], 100f);
                    panelPos.y = ParseFloat(array[3], 100f);
                    threadLengthBonus = ParseInt(array[4], 1);
                    scale = ParseFloat(array[5], 1f);
                    forShow = array[6] == "1";
                    threadsOnly = array[7] == "1";
                    glowFactor = 0.6f;
                    plantColor = new Color(0.3f, 0.6f, 0.2f);

                    unrecognizedAttributes = SaveUtils.PopulateUnrecognizedStringAttrs(array, 8);
                }
                else
                {
                    Plugin.Logger?.Log(LogLevel.Error,
                        $"SpinipData.FromString: Unsupported format with {array.Length} elements. Using defaults.");
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.Log(LogLevel.Error, $"Error in SpinipData.FromString: {ex.Message}");
                handlePos = new Vector2(0f, 100f);
                panelPos = new Vector2(100f, 100f);
                threadLengthBonus = 1;
                scale = 1f;
                forShow = false;
                threadsOnly = false;
                glowFactor = 0.6f;
                plantColor = new Color(0.3f, 0.6f, 0.2f);
            }
        }

        private float ParseFloat(string str, float defaultValue)
        {
            if (string.IsNullOrEmpty(str)) return defaultValue;
            try
            {
                return float.Parse(str, CultureInfo.InvariantCulture);
            }
            catch
            {
                Plugin.Logger?.Log(LogLevel.Warning, $"Failed to parse float: '{str}', using default: {defaultValue}");
                return defaultValue;
            }
        }

        private int ParseInt(string str, int defaultValue)
        {
            if (string.IsNullOrEmpty(str)) return defaultValue;
            try
            {
                return int.Parse(str, CultureInfo.InvariantCulture);
            }
            catch
            {
                Plugin.Logger?.Log(LogLevel.Warning, $"Failed to parse int: '{str}', using default: {defaultValue}");
                return defaultValue;
            }
        }
    }
}