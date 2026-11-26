using System;
using System.Collections.Generic;
namespace ClutterHunt
{
    // Round-local visual policy; independent of gameplay randomness and player saves.
    internal sealed class BasketColorAssignments
    {
        private readonly Random random;
        private readonly Dictionary<int,int> categories = new Dictionary<int,int>();
        private readonly int[] colors = { -1, -1, -1 };
        private readonly int[] visibleCategories = { -1, -1, -1 };
        public BasketColorAssignments() : this(Guid.NewGuid().GetHashCode()) { }
        public BasketColorAssignments(int seed) { random = new Random(seed); }
        public void Reset()
        {
            categories.Clear();
            for (var i=0;i<colors.Length;i++) { colors[i]=-1; visibleCategories[i]=-1; }
        }
        public int Assign(int slot, int category)
        {
            if (category < 0) { colors[slot]=-1; visibleCategories[slot]=-1; return -1; }
            int known;
            if (categories.TryGetValue(category,out known))
            { colors[slot]=known; visibleCategories[slot]=category; return known; }
            var available = new List<int>(4);
            for (var c=0;c<4;c++)
            {
                var used=false;
                for (var i=0;i<colors.Length;i++) if(i!=slot&&colors[i]==c&&visibleCategories[i]!=category)used=true;
                if(!used)available.Add(c);
            }
            if(available.Count>1)available.Remove(colors[slot]);
            var chosen=available[random.Next(available.Count)];
            categories.Add(category,chosen); colors[slot]=chosen; visibleCategories[slot]=category;
            return chosen;
        }
    }
}
