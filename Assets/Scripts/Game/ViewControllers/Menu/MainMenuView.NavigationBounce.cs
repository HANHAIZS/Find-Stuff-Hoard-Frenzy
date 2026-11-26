using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        private struct NavigationSpring
        {
            public float Position,Velocity;
            public bool Active=>Position!=0||Velocity!=0;
            public void Kick(float impulse){Velocity=Mathf.Clamp(Velocity+impulse,-8f,8f);}
            public void Advance(float seconds,float limit)
            {
                if(!Active||seconds<=0)return;
                // Exact underdamped solution remains stable across uneven/slow frames.
                const float damping=12f,frequency=20.78461f,stiffness=576f;
                var decay=Mathf.Exp(-damping*seconds);var cosine=Mathf.Cos(frequency*seconds);var sine=Mathf.Sin(frequency*seconds);
                var old=Position;var speed=Velocity;
                Position=decay*(old*cosine+(speed+damping*old)/frequency*sine);
                Velocity=decay*(speed*cosine-(damping*speed+stiffness*old)/frequency*sine);
                if(Position>limit){Position=limit;Velocity=Mathf.Min(0,Velocity);}
                if(Mathf.Abs(Position)<.0001f&&Mathf.Abs(Velocity)<.01f)Position=Velocity=0;
            }
        }
        private readonly NavigationSpring[] iconSprings=new NavigationSpring[5];
        private readonly NavigationSpring[] captionSprings=new NavigationSpring[5];
        private readonly float[] captionSpringDelay=new float[5];
        private readonly Vector3[] iconRestScales=new Vector3[5];
        private void OnNavigationClicked(MenuTab tab)
        {
            var repeat=model.Selected.Value==tab;
            this.SendCommand(new SelectMenuTabCommand(tab));
            if(repeat&&model.Selected.Value==tab&&pageInput.interactable&&!model.Loading.Value)
            {KickNavigationBounce((int)tab);animating=true;}
        }
        private void KickNavigationBounce(int index)
        {
            iconSprings[index].Kick(5f);captionSprings[index].Kick(7f);captionSpringDelay[index]=.025f;
        }
        private bool AdvanceNavigationBounce(float seconds)
        {
            var active=false;
            for(var i=0;i<5;i++)
            {
                iconSprings[i].Advance(seconds,.14f);
                var captionStep=Mathf.Max(0,seconds-captionSpringDelay[i]);
                captionSpringDelay[i]=Mathf.Max(0,captionSpringDelay[i]-seconds);
                captionSprings[i].Advance(captionStep,.18f);
                active|=iconSprings[i].Active||captionSprings[i].Active||captionSpringDelay[i]>0;
            }
            return active;
        }
        private void ResetNavigationBounce()
        {
            System.Array.Clear(iconSprings,0,5);System.Array.Clear(captionSprings,0,5);System.Array.Clear(captionSpringDelay,0,5);
            if(initialized)LayoutTabs();
        }
    }
}
