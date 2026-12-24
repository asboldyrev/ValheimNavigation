using System;
using System.Collections.Generic;

namespace ValheimNavigation
{
    internal static class PinScaleMath
    {
        internal const int Min=50,Max=200,Default=100;
        internal static float Factor(int percent)=>Math.Max(Min,Math.Min(Max,percent))/100f;
    }

    // Failure state belongs to one channel and one pin, not the whole map.
    // Retry on a changed scale or a fresh map opening.
    internal sealed class ScaleFaults<T>
    {
        private readonly HashSet<T> blocked=new HashSet<T>();
        internal bool IsBlocked(T target)=>blocked.Contains(target);
        internal void Record(T target)=>blocked.Add(target);
        internal void Reset()=>blocked.Clear();
    }

    // Remember the last value applied by us, rather than multiplying it
    // again. If native zoom/layout or another mod changes the value, adopt
    // that new native baseline. Restore only values that we still own.
    internal sealed class ScaleBaseline<T>
    {
        private bool initialized;
        private T original,last;
        internal T Apply(T current,float factor,Func<T,float,T> multiply)
        {
            if(!initialized||!EqualityComparer<T>.Default.Equals(current,last))
                original=current;
            last=multiply(original,factor);initialized=true;return last;
        }
        internal T Restore(T current)=>initialized&&EqualityComparer<T>.Default.Equals(current,last)?original:current;
    }
}
