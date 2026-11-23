namespace ClutterHunt
{
    public readonly struct VictoryReward
    {
        public readonly bool Succeeded;
        public readonly int Amount;
        public VictoryReward(bool succeeded,int amount=0){Succeeded=succeeded;Amount=amount;}
    }
}
