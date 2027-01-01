using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // A small passive Core HUD panel positioned from the native minimap's
    // real screen bounds. It lives outside the native map mask and never
    // intercepts clicks. Marker and legend colors use the same palette.
    internal sealed class MiniMapLegendView:IDisposable
    {
        private UiCanvas canvas;
        private RectTransform panel;
        private string revision;
        private float width;
        private int columns;
        private string currentFish;
        private bool currentResources,currentLiveFish,currentMonsters;
        private bool warned;
        private readonly Action<string> warn;
        internal MiniMapLegendView(Action<string> warn){this.warn=warn;}
        private static string Name(MiniMapKind kind)
        {
            switch(kind)
            {
                case MiniMapKind.Plants:return NavigationPlugin.L("Plants","Растения","Pflanzen");
                case MiniMapKind.Ore:return NavigationPlugin.L("Ores","Руды","Erze");
                case MiniMapKind.Storage:return NavigationPlugin.L("Storage","Хранилища","Lager");
                case MiniMapKind.Special:return NavigationPlugin.L("Special","Особые ресурсы","Besondere");
                case MiniMapKind.Fish:return NavigationPlugin.L("Fish","Рыбы","Fische");
                case MiniMapKind.Monster:return NavigationPlugin.L("Monsters","Монстры","Monster");
                case MiniMapKind.Locations:return NavigationPlugin.L("Locations","Локации","Orte");
                default:return NavigationPlugin.L("Spawners","Спавнеры","Spawner");
            }
        }
        internal void Hide()=>canvas?.Visible(false);
        private void Build(float w,int cols,bool resources,string fish,bool liveFish,bool monsters)
        {
            Ui.Clear(canvas.Root);
            var u=ModCore.UI;
            panel=u.Panel(canvas.Root,"Minimap resource legend",Surface.Window,ModCore.PanelAlpha,false);
            const float pad=5, row=19;
            var kinds=((MiniMapKind[])Enum.GetValues(typeof(MiniMapKind))).Where(k=>k==MiniMapKind.Fish?liveFish:k==MiniMapKind.Monster?monsters:resources).ToArray();
            float cell=(w-2*pad)/cols;
            for(int i=0;i<kinds.Length;i++)
            {
                var item=Ui.Node(panel,"Legend "+kinds[i]);
                Ui.Place(item,new Vector2(0,1),new Vector2(0,1),pad+i%cols*cell,-pad-i/cols*row,cell,row);
                var swatch=Ui.Node(item,"Category dot");
                Ui.Place(swatch,new Vector2(0,.5f),new Vector2(0,.5f),1,0,13,13);
                var dot=swatch.gameObject.AddComponent<MiniMapLegendDot>();
                dot.SetKind(kinds[i]);dot.raycastTarget=false;
                var text=u.Text(item,Name(kinds[i]),TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);
                Ui.Stretch(text.rectTransform,17,0,1,0);
                text.fontSize=13;text.enableAutoSizing=true;text.fontSizeMin=10;text.fontSizeMax=13;
                text.margin=Vector4.zero;text.overflowMode=TextOverflowModes.Ellipsis;
            }
            if(!string.IsNullOrEmpty(fish))
            {
                int i=kinds.Length;
                var item=Ui.Node(panel,"Legend fishing zones");
                Ui.Place(item,new Vector2(0,1),new Vector2(0,1),pad+i%cols*cell,-pad-i/cols*row,cell,row);
                var swatch=Ui.Node(item,"Zone swatch");
                Ui.Place(swatch,new Vector2(0,.5f),new Vector2(0,.5f),2,0,11,11);
                var icon=swatch.gameObject.AddComponent<Image>();icon.color=FishZoneGraphic.Tint;icon.raycastTarget=false;
                var text=u.Text(item,fish,TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);
                Ui.Stretch(text.rectTransform,17,0,1,0);text.fontSize=13;text.enableAutoSizing=true;text.fontSizeMin=10;text.fontSizeMax=13;
                text.margin=Vector4.zero;text.overflowMode=TextOverflowModes.Ellipsis;
            }
            width=w;columns=cols;revision=ModCore.Revision.ToString();currentFish=fish;currentResources=resources;currentLiveFish=liveFish;currentMonsters=monsters;
        }
        internal void Render(RawImage image,bool enabled,bool resources=true,string fish=null,bool liveFish=false,bool monsters=false)
        {
            if(!enabled||!resources&&!liveFish&&!monsters&&string.IsNullOrEmpty(fish)){Hide();return;}
            try
            {
                if(image==null||!image.isActiveAndEnabled||image.canvasRenderer.cull||
                    !MapBridge.TrySmallMapLegendBounds(image,out var bounds,out float bottom)){Hide();return;}
                // Match the native map's size rather than forcing the compass scale.
                if(canvas==null)canvas=new UiCanvas("Navigation minimap legend",UiLayers.Hud,false);
                float desired=Mathf.Clamp(bounds.width/240f,.75f,2.5f)*1080f/Mathf.Max(1,Screen.height);
                float factor=canvas.Scale(desired),w=bounds.width/factor;
                int cols=w>=155?2:1;
                float h=10+Mathf.CeilToInt(((resources?6f:0f)+(liveFish?1:0)+(monsters?1:0)+(string.IsNullOrEmpty(fish)?0:1))/cols)*19;
                float top=bottom/factor-4;
                if(w<80||top-h<0){Hide();return;}
                if(panel==null||Mathf.Abs(width-w)>.5f||cols!=columns||revision!=ModCore.Revision.ToString()||fish!=currentFish||resources!=currentResources||liveFish!=currentLiveFish||monsters!=currentMonsters)Build(w,cols,resources,fish,liveFish,monsters);
                Ui.Place(panel,Vector2.zero,new Vector2(.5f,1),bounds.center.x/factor,top,w,h);
                canvas.Visible(true);
            }
            catch(Exception e)
            {
                Hide();if(!warned){warned=true;warn("Minimap resource legend unavailable: "+e);}
            }
        }
        public void Dispose(){canvas?.Dispose();canvas=null;panel=null;}
    }

    internal sealed class MiniMapLegendDot:MaskableGraphic
    {
        private MiniMapKind kind;
        internal void SetKind(MiniMapKind value){kind=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var center=rectTransform.rect.center;
            float radius=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.43f;
            MiniMapDots.Sector(mesh,center,radius,new Color32(18,19,23,235),0,360);
            MiniMapDots.Sector(mesh,center,Mathf.Max(0,radius-1),MiniMapDots.Tint(kind),0,360);
        }
    }
}

