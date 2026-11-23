#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public sealed partial class LevelModel
    {
        internal void DeveloperFinishBoard()
        {
            for(var i=0;i<remaining.Length;i++)if(remaining[i])RemoveItem(i);
            stash.Clear();
            for(var slot=0;slot<OrderSlotCount;slot++)while(OrderAt(slot)!=null)Advance(slot);
        }
    }
}
#endif
