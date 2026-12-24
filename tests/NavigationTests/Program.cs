using System;
using System.IO;
using ValheimNavigation;
static class Program
{
    static void Check(bool v,string label){if(!v)throw new Exception(label);}
    static void Main()
    {
        Check(NavigationMath.Normalize(-1)==359,"normalize");
        Check(NavigationMath.Delta(1,359)==2,"north seam");
        Check(NavigationMath.Delta(359,1)==-2,"reverse seam");
        Check(NavigationMath.Bearing(1,0)==90,"east");
        Check(NavigationMath.Bearing(0,-1)==180,"south");
        Check(NavigationMath.Bearing(-1,0)==270,"west");
        Check(NavigationMath.Distance(3,4)==5,"distance");
        Check(NavigationMath.FormatDistance(0,"m","km")=="0 m","zero distance");
        Check(NavigationMath.FormatDistance(126,"м","км")=="126 м","distance metres");
        Check(NavigationMath.FormatDistance(1200,"m","km")==(1.2).ToString("0.0")+" km","distance kilometres");
        Check(NavigationMath.Fits(60,120)&&!NavigationMath.Fits(61,120),"view span");
        var key=NavigationMath.PinKey(1,2,3,"Дом|\n");
        Check(key==NavigationMath.PinKey(1,2,3,"Дом|\n"),"stable key");
        Check(key!=NavigationMath.PinKey(1,2,4,"Дом|\n"),"type isolation");
        string dir=Path.Combine(Path.GetTempPath(),"nav-tests-"+Guid.NewGuid());
        try{
            var s=new TrackingStore(dir,m=>throw new Exception(m));
            s.Switch("world-a\nplayer-a");s.Toggle(key);Check(s.Contains(key),"track");
            s.Switch("world-b\nplayer-a");Check(!s.Contains(key),"world isolation");
            s.Switch("world-a\nplayer-b");Check(!s.Contains(key),"character isolation");
            s.Switch("world-a\nplayer-a");Check(s.Contains(key),"reload");
            var changed=NavigationMath.PinKey(1,2,3,"Renamed");
            s.Replace(key,changed,true);Check(!s.Contains(key)&&s.Contains(changed),"rename migrates tracking");
            s.Set(changed,false);var other=new TrackingStore(dir,m=>throw new Exception(m));other.Switch("world-a\nplayer-a");Check(!other.Contains(changed)&&!other.Contains(key),"untrack persisted");
            s.Switch(null);Check(!s.Ready,"disconnect");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("Navigation tests passed.");
    }
}
