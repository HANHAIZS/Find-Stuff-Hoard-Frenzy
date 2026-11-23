namespace ClutterHunt
{
    // A committed transfer, published before later refills replace this order.
    public readonly struct StashToOrderEvent
    {
        public readonly int Item, Destination, Collected;
        public readonly LevelOrder Order;
        public StashToOrderEvent(int item,int destination,LevelOrder order,int collected)
        {Item=item;Destination=destination;Order=order;Collected=collected;}
    }
}
