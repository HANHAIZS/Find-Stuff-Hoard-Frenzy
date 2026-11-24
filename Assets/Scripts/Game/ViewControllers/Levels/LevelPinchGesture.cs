using System;
using System.Collections.Generic;
using UnityEngine;
namespace ClutterHunt
{
    public readonly struct ViewportContact
    {
        public readonly int Id;public readonly Vector2 Position;public readonly TouchPhase Phase;
        public ViewportContact(int id,Vector2 position,TouchPhase phase=TouchPhase.Moved){Id=id;Position=position;Phase=phase;}
    }
    public struct PinchFrame
    {
        public bool Began,Zoom,BlockHud;public float Ratio;public Vector2 Focus;
    }
    // Presentation-only contact arbitration. Input list order never changes the selected pair.
    public sealed class LevelPinchGesture
    {
        private struct Contact{public int Id;public Vector2 Position;public bool Eligible,Seen;}
        private readonly List<Contact> held=new List<Contact>(10);
        private bool pinching,locked,multi;
        private int first,second;
        private float distance;
        private Vector2 focus;
        public bool HasBoardContact {get {for(var i=0;i<held.Count;i++)if(held[i].Eligible)return true;return false;}}
        private int Find(int id){for(var i=0;i<held.Count;i++)if(held[i].Id==id)return i;return -1;}
        public PinchFrame Step(IReadOnlyList<ViewportContact> contacts,Func<Vector2,bool> canBegin)
        {
            for(var i=0;i<held.Count;i++){var c=held[i];c.Seen=false;held[i]=c;}
            for(var n=0;n<contacts.Count;n++)
            {
                var input=contacts[n];var index=Find(input.Id);
                if(input.Phase==TouchPhase.Ended||input.Phase==TouchPhase.Canceled){if(index>=0)held.RemoveAt(index);continue;}
                if(index<0){held.Add(new Contact{Id=input.Id,Eligible=input.Phase==TouchPhase.Began&&canBegin!=null&&canBegin(input.Position)});index=held.Count-1;}
                var c=held[index];c.Position=input.Position;c.Seen=true;held[index]=c;
            }
            for(var i=held.Count-1;i>=0;i--)if(!held[i].Seen)held.RemoveAt(i);
            if(held.Count==0){var release=multi;Reset();return new PinchFrame{BlockHud=release};}
            if(locked)return new PinchFrame{BlockHud=true};
            if(pinching)
            {
                var a=Find(first);var b=Find(second);
                if(a<0||b<0){locked=true;return new PinchFrame{BlockHud=true};}
                return new PinchFrame{Zoom=true,BlockHud=true,Focus=focus,Ratio=Vector2.Distance(held[a].Position,held[b].Position)/distance};
            }
            if(held.Count<2)return default;
            multi=true;
            if(!held[0].Eligible||!held[1].Eligible){locked=true;return new PinchFrame{BlockHud=true};}
            first=held[0].Id;second=held[1].Id;focus=(held[0].Position+held[1].Position)*.5f;
            distance=Mathf.Max(2f,Vector2.Distance(held[0].Position,held[1].Position));pinching=true;
            return new PinchFrame{Began=true,Zoom=true,BlockHud=true,Focus=focus,Ratio=1};
        }
        public void Cancel(){locked=true;multi=true;}
        public void Reset(){held.Clear();pinching=locked=multi=false;}
    }
}
