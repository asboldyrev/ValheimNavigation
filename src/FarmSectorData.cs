using System;

namespace ValheimNavigation
{
    internal enum FarmSectorStatus { Unavailable, Disabled, Waiting, Stale, Ready }
    internal sealed class FarmSector
    {
        internal readonly int X,Z;
        internal readonly bool Loaded;
        internal FarmSector(int x,int z,bool loaded){X=x;Z=z;Loaded=loaded;}
    }
    internal static class FarmSectorMath
    {
        internal const float HalfSize=32;
        // FarmChunkClient requests an update every ten seconds. A snapshot
        // older than two intervals plus tolerance must not imply live status.
        internal const float MaxAge=25;
        internal static bool Fresh(float now,float reply)
            =>!float.IsNaN(now)&&!float.IsInfinity(now)&&!float.IsNaN(reply)&&!float.IsInfinity(reply)&&
                reply>0&&now>=reply&&now-reply<=MaxAge;
        internal static bool Valid(int x,int z)=>x>=-1000&&x<=1000&&z>=-1000&&z<=1000;
        internal static bool TryLoaded(string state,out bool loaded)
        {loaded=state=="yes";return loaded||state=="pending";}
    }
}
