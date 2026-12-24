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
        var filters=new MapFilterState();
        var native=new[]{true,true,true,true,true,true,true,true};
        filters.Capture(native,new[]{0,1,2,3,4,5,6});
        foreach(int i in new[]{0,2,3,4,5,6})Check(filters.Toggle(i),"explicit category toggle");
        Check(filters.Apply(native)&&native[1]&&!native[3],"houses only");
        native[3]=true;
        filters.Capture(native,new[]{0,1,2,3,4,5,6});
        Check(filters.Apply(native)&&!native[3],"reopening does not enable dots");
        native[7]=false;
        Check(!filters.Apply(native)&&!native[7],"unmanaged category untouched");
        filters.Toggle(1);filters.Apply(native);
        Check(!native[1]&&!native[3],"all managed categories may be hidden");
        // Opening, choosing a draft type, cancellation or failed creation
        // must not commit visibility. Only a successful creation enables it.
        Check(!filters.EnableAfterCreate(3,false)&&!filters.Visible(3,true),"cancel or failed creation leaves category hidden");
        Check(!filters.EnableAfterCreate(7,true),"unmanaged category not modified");
        Check(filters.EnableAfterCreate(3,true),"successful save enables final type");
        Check(filters.Apply(native)&&native[3]&&!native[1]&&!native[0],"only saved category enabled");
        Check(!filters.EnableAfterCreate(3,true)&&native[3],"saving again does not toggle off");
        native[3]=false;filters.Apply(native);
        Check(native[3]&&!native[1],"saved visibility survives reopen");
        Check(filters.Toggle(3)&&filters.Apply(native)&&!native[3],"manual hiding still works after save");
        filters.Reset();native[3]=true;filters.Capture(native,new[]{3});
        Check(filters.Visible(3,false),"new session adopts native state");
        Check(PinScaleMath.Factor(0)==.5f&&PinScaleMath.Factor(300)==2f&&PinScaleMath.Factor(100)==1f,"map scale bounds");
        var scale=new ScaleBaseline<float>();Func<float,float,float> multiply=(v,s)=>v*s;
        Check(scale.Apply(32,1.5f,multiply)==48,"scale native size");
        Check(scale.Apply(48,1.5f,multiply)==48,"no accumulation");
        Check(scale.Apply(48,.5f,multiply)==16,"slider uses original baseline");
        Check(scale.Apply(40,2f,multiply)==80,"native zoom changes baseline");
        Check(scale.Restore(80)==40&&scale.Restore(50)==50,"restore only owned value");
        var labelScale=new ScaleBaseline<float>();
        Check(labelScale.Apply(1,.5f,multiply)==.5f&&scale.Restore(80)==40,"independent text scaling");
        var iconFaults=new ScaleFaults<string>();var nameFaults=new ScaleFaults<string>();
        nameFaults.Record("destroyed label");
        Check(nameFaults.IsBlocked("destroyed label")&&!nameFaults.IsBlocked("healthy label"),"bad label isolated from other labels");
        Check(!iconFaults.IsBlocked("destroyed label"),"label fault does not block icon channel");
        iconFaults.Record("bad icon");
        Check(!nameFaults.IsBlocked("bad icon"),"icon fault does not block label channel");
        nameFaults.Reset();
        Check(!nameFaults.IsBlocked("destroyed label")&&iconFaults.IsBlocked("bad icon"),"independent retry on slider change");
        iconFaults.Reset();
        Check(!iconFaults.IsBlocked("bad icon"),"retry after map reopen");
        Check(PinScaleMath.Factor(50)==.5f&&PinScaleMath.Factor(95)==.95f,"reported scale combination");
        Check(scale.Apply(40,.5f,multiply)==20&&labelScale.Apply(1,.95f,multiply)==.95f,"independent scale sequence");
        Check(scale.Apply(20,1f,multiply)==40,"return to native icon size");
        Check(MapSearchMath.Matches("Медная жила 12","ЖИЛА медная"),"case-insensitive token search");
        Check(!MapSearchMath.Matches("Портал","медь")&&MapSearchMath.Matches("Портал"," "),"empty or nonmatching search");
        Check(MapSearchMath.TryCoordinates("-1234, 5678",out float x,out float z)&&x==-1234&&z==5678,"clipboard pair");
        Check(MapSearchMath.TryCoordinates("X -123 Z 456",out x,out z)&&x==-123&&z==456,"labeled pair");
        Check(MapSearchMath.TryCoordinates("-12,5; 34,25",out x,out z)&&x==-12.5f&&z==34.25f,"decimal comma semicolon");
        Check(MapSearchMath.TryCoordinates("−12.5 34.25",out x,out z)&&x==-12.5f&&z==34.25f,"unicode minus");
        Check(!MapSearchMath.TryCoordinates("1, 2, 3",out x,out z)&&!MapSearchMath.TryCoordinates("NaN, 0",out x,out z)&&!MapSearchMath.TryCoordinates("999999, 0",out x,out z),"invalid coordinate input");
        string colorsDir=Path.Combine(Path.GetTempPath(),"nav-color-tests-"+Guid.NewGuid());
        try
        {
            var colors=new PinColorStore(colorsDir,m=>throw new Exception(m));
            colors.Switch("world-a\nplayer-a");
            Check(colors.Ready&&!colors.Any&&colors.Get(key)==0,"default color");
            colors.Set(key,4);Check(colors.Any&&colors.Get(key)==4,"set color");
            colors.Set(key,99);Check(colors.Get(key)==4,"invalid palette id ignored");
            colors.Switch("world-b\nplayer-a");Check(colors.Get(key)==0,"color world isolation");
            colors.Switch("world-a\nplayer-b");Check(colors.Get(key)==0,"color player isolation");
            colors.Switch("world-a\nplayer-a");Check(colors.Get(key)==4,"persist color");
            string renamed=NavigationMath.PinKey(1,2,4,"renamed");
            colors.Commit(key,renamed,4);Check(colors.Get(key)==0&&colors.Get(renamed)==4,"move color on edit");
            var reload=new PinColorStore(colorsDir,m=>throw new Exception(m));reload.Switch("world-a\nplayer-a");
            Check(reload.Get(renamed)==4,"renamed color persisted");
            reload.Set(renamed,0);Check(!reload.Any,"reset native color");
            colors.Switch(null);Check(!colors.Ready&&!colors.Any,"disconnect clears memory");
            colors.Switch("world-a\nplayer-a");Check(colors.Get(renamed)==0,"reset persisted");
            Check(PinPalette.Count==8&&PinPalette.Valid(7)&&!PinPalette.Valid(8),"stable palette");
        }
        finally{if(Directory.Exists(colorsDir))Directory.Delete(colorsDir,true);}
        Console.WriteLine("Navigation tests passed.");
    }
}
