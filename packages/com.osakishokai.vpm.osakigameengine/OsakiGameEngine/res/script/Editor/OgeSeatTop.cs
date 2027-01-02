using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace com.osakishokai.osakigameengine.editor
{
    // 筐体の上に座る場所の計算。筐体を組む時と、枠を付け替える時(OgeFrame)の両方が、ここの 1 か所を使う。
    // 座標は、席から画面を見る向きを +z、上を +y にそろえた物(m)。
    public static class OgeSeatTop
    {
        public static readonly float[] H={1f,.80f,.64f,.512f,.41f,.328f};
        public const int Mid=2; // 初めに座る帯
        public const float Short=.512f; // この帯から下は脚の短い体
        public const float Eye=.2236f,EdgeBack=.16f,PanelInset=.12f;

        // 倍率 s の台に座った時の目の高さ(帯の真ん中)。OgeDeck.PlaceSeats と同じ。体は 0.2m より小さくしないので、
        // 1 倍より小さい台では体と台の比が変わる。だから座る動きの行き先(RootT)は、台の倍率ごとに計算し直す(OgeSeatFit)
        public static float High(float s)=>Mathf.Clamp(.20f*s,.2f,1f)*Eye/.2f;

        // 天板の縁。筐体型: 画面より上の面の、いちばん高い所の前の縁(x=0)。パネル型(画面より上に何も無い): 画面の上の縁の右寄り
        public static void Spot(Bounds screen,List<Vector3> tris,out Vector3 edge,out float yaw,out bool panel)
        {
            float sTop=screen.max.y,sZ=screen.center.z;
            var near=new List<Vector3>();
            for(int i=0;i<tris.Count;i+=3){
                var a=tris[i];var b=tris[i+1];var c=tris[i+2];
                if(Mathf.Max(a.y,b.y,c.y)<sTop+.02f)continue;
                if(Mathf.Min(a.x,b.x,c.x)>0f||Mathf.Max(a.x,b.x,c.x)<0f)continue;
                near.Add(a);near.Add(b);near.Add(c);
            }
            // x=0 の縦の線と三角の交わりの高さ
            float TopAt(float z){
                float best=float.NegativeInfinity;
                for(int i=0;i<near.Count;i+=3){
                    var a=near[i];var b=near[i+1];var c=near[i+2];
                    float d=(b.x-a.x)*(c.z-a.z)-(c.x-a.x)*(b.z-a.z);
                    if(Mathf.Abs(d)<1e-9f)continue;
                    float u=((0f-a.x)*(c.z-a.z)-(c.x-a.x)*(z-a.z))/d;
                    float v=((b.x-a.x)*(z-a.z)-(0f-a.x)*(b.z-a.z))/d;
                    if(u<-1e-5f||v<-1e-5f||u+v>1f+1e-5f)continue;
                    float y=a.y+u*(b.y-a.y)+v*(c.y-a.y);
                    if(y>=sTop+.02f&&y>best)best=y;
                }
                return best;
            }
            var zs=new List<(float z,float y)>();
            for(float z=sZ-.5f;z<=sZ+1.2f;z+=.005f){float y=TopAt(z);if(!float.IsNegativeInfinity(y))zs.Add((z,y));}
            yaw=180f;panel=zs.Count==0;
            if(panel){edge=new Vector3(screen.max.x-PanelInset,sTop,screen.min.z);return;}
            float yTop=zs.Max(p=>p.y);
            edge=new Vector3(0f,yTop,zs.Where(p=>p.y>=yTop-.015f).Min(p=>p.z));
        }

        // 腰の骨の行き先(初めに座る帯・台の座標)から、天板の縁へ戻す。RootT の逆。size は、その行き先を作った時の台の倍率
        public static Vector3 EdgeOf(Vector3 spot,float yaw,float size)
        {
            float u=H[Mid]*High(size)/size;
            return spot-Vector3.up*(OgeSeatTopPose.Lift*u)+Quaternion.Euler(0,yaw,0)*Vector3.forward*((OgeSeatTopPose.Knee-EdgeBack)*u);
        }

        // 帯 h の席の RootT(単位)と、腰の骨の行き先。seat は座る点、eye はその時の目の高さ(m)
        public static Vector3 RootT(Vector3 edge,float yaw,Vector3 seat,float h,float eye,out Vector3 hips)
        {
            float u=h*eye;
            var fwd=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            // フラット・OzaqClay など脚の短い帯は、足が前面に入らないように腰をさらに前へ。
            float forward=h <= Short ? .10f : 0f;
            hips=edge+Vector3.up*(OgeSeatTopPose.Lift*u)-fwd*((OgeSeatTopPose.Knee-EdgeBack-forward)*u);
            // 額縁では斜めを向くと片足が縁に近付く。短い脚の席だけ、視線に直交する方向へ寄せる。
            if(h <= Short)
                hips+=Vector3.Cross(Vector3.up,fwd)*(fwd.x*.88f*u);
            var body=hips-Vector3.up*(OgeSeatTopPose.HipsUp*u)-fwd*(OgeSeatTopPose.HipsFwd*u);
            return (body-seat)/u;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
