using System.Collections.Generic;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        public bool CanCollectItemAt(int item, Vector2 position)
        {
            if (board == null || model.Status != LevelStatus.Playing || item < 0 || item >= model.Definition.placements.Length ||
                !model.HasItem(item) || board.Hit(position, model.RemainingItems) != item || board.IsCovered(item, model.RemainingItems)) return false;
            var category = Category(item);
            for (var slot = 0; slot < model.OrderSlotCount; slot++) if (model.OrderAt(slot)?.category == category) return true;
            return false;
        }
        public CollectionHint FindCollectableHint(IReadOnlyList<Vector2> accessiblePoints)
        {
            if(board==null||model.Status!=LevelStatus.Playing||accessiblePoints==null)return new CollectionHint(-1,Vector2.zero);
            var checkedItems=new HashSet<int>();
            foreach(var point in accessiblePoints)
            {
                var item=board.Hit(point,model.RemainingItems);
                if(item<0||!checkedItems.Add(item))continue;
                var category=Category(item);var matches=false;
                for(var slot=0;slot<model.OrderSlotCount;slot++)if(model.OrderAt(slot)?.category==category){matches=true;break;}
                if(matches&&!board.IsCovered(item,model.RemainingItems))return new CollectionHint(item,point);
            }
            return new CollectionHint(-1,Vector2.zero);
        }
    }
}
