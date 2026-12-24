using System;
using TMPro;
using UnityEngine;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // Passive overlay, deliberately not a Minimap.PinData object.
    internal sealed class MapGoalView
    {
        private RectTransform root,marker,label;
        private TextMeshProUGUI labelText;
        private bool press;
        private Vector3 down;
        private float blockUntil;
        internal bool Picking{get;private set;}
        internal bool BlocksClicks=>Picking||Time.unscaledTime<blockUntil;
        internal void TogglePick(){Picking=!Picking;press=false;}
        internal void CancelPick(){Picking=false;press=false;blockUntil=0;}
        internal void ForgetView(){root=marker=label=null;labelText=null;press=false;}
        internal void Hide(){CancelPick();if(root!=null)root.gameObject.SetActive(false);}
        internal void Poll(bool overControls,TemporaryGoal<Vector3> goal)
        {
            if(!Picking)return;
            if(!goal.Ready){CancelPick();return;}
            if(Input.GetMouseButtonDown(0))
            {
                press=!overControls&&MapBridge.TryCursor(out _);down=Input.mousePosition;
            }
            if(press&&(Input.mousePosition-down).sqrMagnitude>64)press=false;
            if(Input.GetMouseButtonUp(0))
            {
                bool accept=press&&!overControls;press=false;
                if(accept&&MapBridge.TryCursor(out var point)&&goal.Set(point))
                {
                    Picking=false;
                    // Do not turn the second half of a rapid double-click
                    // into an ordinary native pin action.
                    blockUntil=Time.unscaledTime+.25f;
                }
            }
        }
        private void Build(Ui u,Transform parent)
        {
            root=Ui.Node(parent,"Temporary destination");Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);
            root.SetAsFirstSibling();
            marker=u.Panel(root,"Destination symbol",Surface.Window,1,false);
            var t=u.Text(marker,"◆",TextRole.Title,Tone.Accent,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(t.rectTransform);t.raycastTarget=false;
            label=u.Panel(root,"Destination distance",Surface.Window,1,false);
            labelText=u.Text(label,"",TextRole.Caption,Tone.Accent,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(labelText.rectTransform,4,0,4,0);labelText.raycastTarget=false;
        }
        internal void Render(Ui u,Transform parent,Rect area,float factor,TemporaryGoal<Vector3> goal,Vector3 player)
        {
            if(!goal.Active){if(root!=null)root.gameObject.SetActive(false);return;}
            if(root==null)Build(u,parent);
            var origin=area.center;
            float step=Mathf.Min(area.width,area.height)*.2f;
            var w=goal.Point;
            if(!MapBridge.Project(new Vector3(origin.x*factor,origin.y*factor,0),out var w0)||
               !MapBridge.Project(new Vector3((origin.x+step)*factor,origin.y*factor,0),out var wx)||
               !MapBridge.Project(new Vector3(origin.x*factor,(origin.y+step)*factor,0),out var wy)||
               !MapMeasureMath.Inverse(w.x-w0.x,w.z-w0.z,wx.x-w0.x,wx.z-w0.z,wy.x-w0.x,wy.z-w0.z,out var x,out var y))
            {root.gameObject.SetActive(false);return;}
            var pos=origin+new Vector2((float)x*step,(float)y*step);
            var bounds=Rect.MinMaxRect(area.xMin+16,area.yMin+16,area.xMax-16,area.yMax-16);
            if(!bounds.Contains(pos)){root.gameObject.SetActive(false);return;}
            root.gameObject.SetActive(true);
            Ui.Place(marker,Vector2.zero,new Vector2(.5f,.5f),pos.x,pos.y,30,30);
            float labelY=pos.y-32;
            if(labelY<bounds.yMin+13)labelY=pos.y+32;
            Ui.Place(label,Vector2.zero,new Vector2(.5f,.5f),Mathf.Clamp(pos.x,bounds.xMin+70,bounds.xMax-70),
                Mathf.Clamp(labelY,bounds.yMin+13,bounds.yMax-13),140,26);
            string dist=MapMeasureMath.Distance(NavigationMath.Distance(w.x-player.x,w.z-player.z),NavigationPlugin.L("m","м","m"),NavigationPlugin.L("km","км","km"));
            Ui.Set(labelText,NavigationPlugin.L("Goal","Цель","Ziel")+" · "+dist);
        }
    }
}
