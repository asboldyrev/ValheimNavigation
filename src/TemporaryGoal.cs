using System;

namespace ValheimNavigation
{
    // One session-only destination. No serialization or native map pins.
    internal sealed class TemporaryGoal<T>
    {
        private string scope;
        internal bool Ready=>!string.IsNullOrEmpty(scope);
        internal bool Active{get;private set;}
        internal T Point{get;private set;}
        internal void Switch(string next)
        {
            if(scope==next)return;
            Clear();scope=next;
        }
        internal bool Set(T point)
        {
            if(!Ready)return false;
            Point=point;Active=true;return true;
        }
        internal void Clear(){Active=false;Point=default;}
    }
    internal static class GoalMath
    {
        internal static double DisplayDelta(double delta,double fov)
            =>Math.Max(-fov/2,Math.Min(fov/2,delta));
        internal static int Edge(double delta,double fov)=>delta < -fov/2?-1:delta > fov/2?1:0;
    }
}
