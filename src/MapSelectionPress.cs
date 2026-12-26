namespace ValheimNavigation
{
    // One captured modified left press stays consumed until release, even if a
    // drag, vanished target, scope change or modal invalidates its selection.
    internal sealed class MapSelectionPress
    {
        private float x,y;
        private string scope;
        private int consumedFrame=-1;
        internal bool Captured{get;private set;}
        internal bool Valid{get;private set;}
        internal bool Blocks(int frame)=>Captured||frame==consumedFrame;
        internal void Begin(float x,float y,string scope)
        {
            this.x=x;this.y=y;this.scope=scope;Captured=true;Valid=!string.IsNullOrEmpty(scope);
        }
        internal void Update(float px,float py,string currentScope,bool allowed)
        {
            if(!Captured||!Valid)return;
            float dx=px-x,dy=py-y;
            if(dx*dx+dy*dy>64||!allowed||currentScope!=scope)Valid=false;
        }
        internal bool Release(int frame)
        {
            bool valid=Captured&&Valid;
            if(Captured)consumedFrame=frame;
            Captured=Valid=false;scope=null;
            return valid;
        }
        internal void Reset(){Captured=Valid=false;scope=null;consumedFrame=-1;}
    }
}
