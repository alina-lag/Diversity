using UnityEngine;

namespace Diversity
{
    public class SpinipAbstract : AbstractPhysicalObject
    {
        public float scale;
        public bool forShow;
        public bool threadsOnly;
        public int threadLengthBonus;
        public float glowFactor;
        public Color plantColor;

        public SpinipAbstract(World world, AbstractObjectType type, SpinipData data, WorldCoordinate pos, EntityID ID) : base(world, type, null, pos, ID)
        {
            if (data != null)
            {
                this.scale = data.scale;
                this.forShow = data.forShow;
                this.threadsOnly = data.threadsOnly;
                this.threadLengthBonus = data.threadLengthBonus;
                this.glowFactor = data.glowFactor;
                this.plantColor = data.plantColor;
            }
            else
            {
                this.scale = 1f;
                this.forShow = false;
                this.threadsOnly = false;
                this.threadLengthBonus = 1;
                this.glowFactor = 0.6f;
                this.plantColor = new Color(1f, 1f, 1f);
            }
        }

        public SpinipAbstract(World world, AbstractObjectType type, Spinip realizedObject, WorldCoordinate pos, EntityID ID) : base(world, type, realizedObject, pos, ID)
        {
            if (realizedObject != null)
            {
                this.scale = realizedObject.scale;
                this.forShow = realizedObject.forShow;
                this.threadsOnly = realizedObject.threadsOnly;
                this.threadLengthBonus = realizedObject.threadLengthBonus;
                this.glowFactor = realizedObject.glowFactor;
                this.plantColor = realizedObject.plantColor;
            }
            else
            {
                this.scale = 1f;
                this.forShow = false;
                this.threadsOnly = false;
                this.threadLengthBonus = 1;
                this.glowFactor = 0.6f;
                this.plantColor = new Color(1f, 1f, 1f);
            }
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null)
            {
                realizedObject = new Spinip(this);
                (realizedObject as Spinip).UpdateParameters(scale, forShow, threadsOnly, threadLengthBonus, glowFactor, plantColor);
            }
        }

        public override string ToString()
        {
            return SaveState.SetCustomData(this, base.ToString());
        }

        public void FromString(string s)
        {
            string[] array = s.Split('~');
            if (array.Length >= 8)
            {
                scale = float.Parse(array[0]);
                forShow = bool.Parse(array[1]);
                threadsOnly = bool.Parse(array[2]);
                threadLengthBonus = int.Parse(array[3]);
                glowFactor = float.Parse(array[4]);
                plantColor = new Color(float.Parse(array[5]), float.Parse(array[6]), float.Parse(array[7]));
            }
        }
    }
}