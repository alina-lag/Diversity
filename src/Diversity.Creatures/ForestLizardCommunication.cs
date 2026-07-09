namespace Diversity
{
    public class ForestLizardCommunication : YellowAI
    {
        public float LastFlicker;

        public float CurrentFlicker;

        public bool Increase;

        public bool PackLeader;

        public ForestLizardCommunication(ArtificialIntelligence AI)
            : base(AI)
        {
        }
    }
}