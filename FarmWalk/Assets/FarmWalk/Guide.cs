using UnityEngine;

namespace FarmWalk
{
  public sealed class Guide : MonoBehaviour
  {
    public Campus campus;
    GUIStyle headline, label, sub, prompt, small, button;
    Font localFont;
    public static readonly string[] Titles={"农林实训基地","水池东岸","中央岛与步道","温室入口","教学种植区","水池北岸"};
    public static readonly string[] Notes={
      "沿主路前进，向左可绕到水池岸边。地图上的圆点是可以查看原始照片的观察点。",
      "水面按原始影像和点云轮廓重做。可以沿石岸走动，但进不了水面。",
      "中央岛和两侧陆地由窄步道连接。两边水面不能行走，请沿中间通过。",
      "这里连接栽培温室。照片能看到原始大棚的骨架和里面的育苗床。",
      "主路旁是室外实训种植区，原始采集照片保留了苗床和栽培行的排列。",
      "从北岸能绕回中央步道，也可以沿外圈从另一侧观察池塘。"
    };
    static readonly Color Ink=new Color(.035f,.070f,.063f,.94f), Light=new Color(.93f,.97f,.91f), Muted=new Color(.68f,.77f,.73f), Green=new Color(.62f,.89f,.53f), Gold=new Color(.96f,.77f,.42f);
    GUIStyle Style(int size,Color col,bool bold=false)
    {
       var s=new GUIStyle(GUI.skin.label){fontSize=size,font=localFont,fontStyle=bold?FontStyle.Bold:FontStyle.Normal};
       s.normal.textColor=col;s.wordWrap=true;return s;
    }
    void SetStyles()
    {
       if(headline!=null)return;
       localFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},19);
       headline=Style(26,Light,true);label=Style(16,Light);sub=Style(13,Muted);prompt=Style(17,Green,true);small=Style(12,Light);
       button=new GUIStyle(GUI.skin.button){font=localFont,fontSize=14};
    }
    static void Rect(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    static void Dot(Vector2 at,float r,Color c){Rect(new Rect(at.x-r,at.y-r,2*r,2*r),c);}
    static bool BoxMap(Vector3 p,Rect map,out Vector2 q)
    {
       float u=(p.x+75.3291143f)*5.775176064f/861f;
       float v=(950f-(p.z+93.74599785f)*5.775176064f)/951f;
       q=new Vector2(map.x+u*map.width,map.y+v*map.height);
       return u>=0&&u<=1&&v>=0&&v<=1;
    }
    void OnGUI()
    {
       if(!campus||!campus.ready)return;
       SetStyles();
       float scale=Mathf.Clamp(Mathf.Min(Screen.width/1100f,Screen.height/680f),.74f,1.32f);
       Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
       float w=Screen.width/scale,h=Screen.height/scale;
       var r=campus.rover;
       int visited=0;foreach(bool b in r.Visits)if(b)visited++;
       Rect(new Rect(26,24,310,91),Ink);Rect(new Rect(26,24,4,91),Green);
       GUI.Label(new Rect(43,31,280,37),"农林实训基地",headline);
       GUI.Label(new Rect(44,72,270,29),$"实景漫游    ·    {(r.ThirdPerson?"第三人称":"第一人称")}    ·    观察点 {visited}/{r.Visits.Length}",sub);
       if(r.MapVisible)
       {
          var map=new Rect(w-212,47,182,201);
          Rect(new Rect(w-222,24,202,249),Ink);
          GUI.Label(new Rect(w-209,25,180,24),"基地导览  /  TAB",small);
          if(campus.minimap)GUI.DrawTexture(map,campus.minimap,ScaleMode.StretchToFill);
          for(int i=0;i<campus.stops.Length;i++)if(BoxMap(campus.stops[i],map,out var dot)){Dot(dot,5,Ink);Dot(dot,3,r.Visits[i]?Green:Gold);}
          if(BoxMap(r.transform.position,map,out var player)){
            var a=Quaternion.Euler(0,r.Yaw,0)*Vector3.forward;
            for(int i=0;i<7;i++)Dot(player+new Vector2(a.x,-a.z)*i,1.5f,Light);
            Dot(player,4,Light);Dot(player,2,Green);
          }
          GUI.Label(new Rect(w-207,247,180,24),"黄：未看   绿：已看   白：你",small);
       }
       Rect(new Rect(26,h-53,580,30),Ink);
       GUI.Label(new Rect(39,h-51,550,27),"WASD 移动   Shift 跑   空格 跳   V 视角   E 观察   R 回到观察点   Esc 鼠标",sub);
       if(campus.splats && campus.splats.isLoading)
       {
          Rect(new Rect(w*.5f-140,30,280,37),Ink);
          GUI.Label(new Rect(w*.5f-125,36,255,27),"正在加载实景高斯模型…",prompt);
       }
       else if(campus.splats&&!string.IsNullOrEmpty(campus.splats.loadError))
       {
          Rect(new Rect(w*.5f-195,30,390,40),Ink);
          GUI.Label(new Rect(w*.5f-180,35,360,35),"实景载入失败：请查看 Player.log",prompt);
       }
       if(!r.Modal)
       {
          if(!r.ThirdPerson&&Cursor.lockState==CursorLockMode.Locked)Dot(new Vector2(w*.5f,h*.5f),2,Light);
          if(r.NearStation>=0)
          {
             Rect(new Rect(w*.5f-113,h-110,226,37),Ink);
             GUI.Label(new Rect(w*.5f-94,h-105,210,28),"E   查看 "+Titles[r.NearStation],prompt);
          }
          else if(Cursor.lockState==CursorLockMode.None)
          {
             Rect(new Rect(w*.5f-113,h-110,226,37),Ink);
             GUI.Label(new Rect(w*.5f-91,h-105,205,28),"点击画面继续移动",prompt);
          }
       }
       else
       {
          Rect(new Rect(0,0,w,h),new Color(0,0,0,.61f));
          int i=r.OpenStation;
          float bw=Mathf.Min(w-36,760),bh=Mathf.Min(h-60,475),x=(w-bw)*.5f,y=(h-bh)*.5f;
          Rect(new Rect(x,y,bw,bh),Ink);Rect(new Rect(x,y,bw,4),Green);
          GUI.Label(new Rect(x+26,y+18,320,26),$"观察点  {i+1:D2}  /  现场采集影像",sub);
          GUI.Label(new Rect(x+26,y+47,430,41),Titles[i],headline);
          float pw=bw*.57f;
          var photo=campus.Photo(i);if(photo)GUI.DrawTexture(new Rect(x+22,y+101,pw-22,bh-119),photo,ScaleMode.ScaleToFit);
          GUI.Label(new Rect(x+pw+8,y+111,bw-pw-33,135),Notes[i],label);
          GUI.Label(new Rect(x+pw+8,y+253,bw-pw-28,66),"照片是原始鱼眼采集图，用于对照实际场景。",sub);
          if(GUI.Button(new Rect(x+pw+8,y+bh-64,bw-pw-34,36),"继续漫游  /  Esc",button))r.CloseStation();
       }
       GUI.matrix=old;
    }
  }
}
