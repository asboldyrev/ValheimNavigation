using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // One passive, reusable layer. Never add native map pins or consume
    // events with a graphic. The host gates native click handlers instead.
    internal sealed class MapMeasureView
    {
        private readonly MeasureState<Vector3> points=new MeasureState<Vector3>();
        private RectTransform root,line,shadow,aMarker,bMarker,label;
        private TextMeshProUGUI labelText;
        private bool picking;
        private Vector3 down;
        private bool active;
        private static string L(string en,string ru,string de)=>NavigationPlugin.L(en,ru,de);
        internal bool Active=>active;
        internal void Toggle(){if(active)Stop();else{active=true;points.Reset();picking=false;}}
        internal void Stop(){active=false;picking=false;points.Reset();Hide();}
        internal void ForgetView(){root=line=shadow=aMarker=bMarker=label=null;labelText=null;picking=false;}
        private void Hide(){if(root!=null)root.gameObject.SetActive(false);}
        internal void Poll(bool overControls)
        {
            if(!active)return;
            if(Input.GetMouseButtonDown(0))
            {
                picking=!overControls&&MapBridge.TryCursor(out _);
                down=Input.mousePosition;
            }
            if(picking&&(Input.mousePosition-down).sqrMagnitude>64)picking=false;
            if(Input.GetMouseButtonUp(0))
            {
                bool accept=picking&&!overControls;picking=false;
                if(accept&&MapBridge.TryCursor(out var world))points.Pick(world);
            }
        }
        private static RectTransform Box(Transform parent,string name,Color color)
        {
            var r=Ui.Node(parent,name);
            var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return r;
        }
        private static RectTransform Marker(Ui u,Transform parent,string text)
        {
            var r=u.Panel(parent,"Measure "+text,Surface.Window,1,false);
            var t=u.Text(r,text,TextRole.Caption,Tone.Accent,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(t.rectTransform);t.raycastTarget=false;return r;
        }
        private void Build(Ui u,Transform parent)
        {
            root=Ui.Node(parent,"Distance measurement");
            Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);root.SetAsFirstSibling();
            shadow=Box(root,"Line outline",new Color(0,0,0,.8f));
            line=Box(root,"Distance line",u.C(Tone.Accent));
            aMarker=Marker(u,root,"A");bMarker=Marker(u,root,"B");
            label=u.Panel(root,"Distance",Surface.Window,1,false);
            labelText=u.Text(label,"",TextRole.Caption,Tone.Accent,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(labelText.rectTransform,4,0,4,0);labelText.raycastTarget=false;
        }
        private static void Segment(RectTransform r,Vector2 a,Vector2 b,float thickness)
        {
            var d=b-a;var mid=(a+b)*.5f;
            Ui.Place(r,Vector2.zero,new Vector2(.5f,.5f),mid.x,mid.y,d.magnitude,thickness);
            r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        private static void PlaceMarker(RectTransform r,Vector2 pos,Rect bounds)
        {
            r.gameObject.SetActive(bounds.Contains(pos));
            Ui.Place(r,Vector2.zero,new Vector2(.5f,.5f),pos.x,pos.y,25,25);
        }
        private static string Format(Vector3 a,Vector3 b)=>MapMeasureMath.Distance(NavigationMath.Distance(b.x-a.x,b.z-a.z),L("m","м","m"),L("km","км","km"));
        internal string Render(Ui u,Transform parent,Rect area,float factor,bool overControls)
        {
            if(!active){Hide();return L("Measure distance","Измерить расстояние","Entfernung messen");}
            if(points.Count==0){Hide();return L("Select point A","Выбери точку A","Punkt A wählen");}
            Vector3 a=points.A,b=points.B;
            bool end=points.Count==2||(!overControls&&MapBridge.TryCursor(out b));
            if(points.Count==2)b=points.B;
            string status=points.Count==2?Format(a,b):end?Format(a,b):L("Select point B","Выбери точку B","Punkt B wählen");
            if(root==null)Build(u,parent);
            // Sample three points from the same native conversion as the
            // cursor readout, then invert its affine map projection.
            var origin=area.center;
            float step=Mathf.Min(area.width,area.height)*.2f;
            if(!MapBridge.Project(new Vector3(origin.x*factor,origin.y*factor,0),out var w0)||
               !MapBridge.Project(new Vector3((origin.x+step)*factor,origin.y*factor,0),out var wx)||
               !MapBridge.Project(new Vector3(origin.x*factor,(origin.y+step)*factor,0),out var wy))
            {Hide();return status;}
            Vector2 Project(Vector3 w)
            {
                if(!MapMeasureMath.Inverse(w.x-w0.x,w.z-w0.z,wx.x-w0.x,wx.z-w0.z,wy.x-w0.x,wy.z-w0.z,out var x,out var y))
                    return new Vector2(float.NaN,float.NaN);
                return origin+new Vector2((float)x*step,(float)y*step);
            }
            var pa=Project(a);var pb=end?Project(b):pa;
            if(float.IsNaN(pa.x)||float.IsNaN(pa.y)||float.IsNaN(pb.x)||float.IsNaN(pb.y)||float.IsInfinity(pa.x)||float.IsInfinity(pa.y)||float.IsInfinity(pb.x)||float.IsInfinity(pb.y))
            {Hide();return status;}
            var bounds=Rect.MinMaxRect(area.xMin+14,area.yMin+14,area.xMax-14,area.yMax-14);
            root.gameObject.SetActive(true);PlaceMarker(aMarker,pa,bounds);
            PlaceMarker(bMarker,pb,bounds);
            if(!end)bMarker.gameObject.SetActive(false);
            double x0=pa.x,y0=pa.y,x1=pb.x,y1=pb.y;
            bool visible=end&&MapMeasureMath.Clip(bounds.xMin,bounds.yMin,bounds.xMax,bounds.yMax,ref x0,ref y0,ref x1,ref y1);
            line.gameObject.SetActive(visible);shadow.gameObject.SetActive(visible);label.gameObject.SetActive(visible);
            if(visible)
            {
                var from=new Vector2((float)x0,(float)y0);var to=new Vector2((float)x1,(float)y1);
                Segment(shadow,from,to,5);Segment(line,from,to,2);
                var mid=(from+to)*.5f;
                Ui.Place(label,Vector2.zero,new Vector2(.5f,.5f),Mathf.Clamp(mid.x,bounds.xMin+57,bounds.xMax-57),
                    Mathf.Clamp(mid.y+20,bounds.yMin+13,bounds.yMax-13),114,26);
                Ui.Set(labelText,Format(a,b));
            }
            return status;
        }
    }
}
