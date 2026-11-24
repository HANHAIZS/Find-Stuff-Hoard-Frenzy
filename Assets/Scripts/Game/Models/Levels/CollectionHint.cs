using UnityEngine;
namespace ClutterHunt
{
    public readonly struct CollectionHint
    {
        public readonly int Item;
        public readonly Vector2 Position;
        public CollectionHint(int item,Vector2 position){Item=item;Position=position;}
    }
}
