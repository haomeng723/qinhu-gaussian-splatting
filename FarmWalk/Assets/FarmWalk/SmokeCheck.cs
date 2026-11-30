using System.Collections;
using System.IO;
using UnityEngine;
namespace FarmWalk
{
 public sealed class SmokeCheck : MonoBehaviour
 {
   public Campus campus;
   int failures;
   void Check(bool b,string name){if(!b){Debug.LogError("FARM_FAIL "+name);failures++;}else Debug.Log("FARM_PASS "+name);}
   static Vector3 FromPixel(float u,float v)=>new Vector3(-75.3291143f+u/5.775176064f,0,-93.74599785f+(950-v)/5.775176064f);
   IEnumerator Start()
   {
     if(!campus.rover.TestMode)yield break;
     while(!campus.ready)yield return null;
     float start=Time.realtimeSinceStartup;
     while(campus.splats.isLoading && Time.realtimeSinceStartup-start<75f)yield return null;
     yield return null;
     var r=campus.rover;
     Check(!campus.splats.isLoading&&string.IsNullOrEmpty(campus.splats.loadError)&&campus.splats.localBounds.size.sqrMagnitude>100,"Gaussian model loaded with valid bounds "+campus.splats.localBounds);
     Check(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Direct3D12,"D3D12 "+SystemInfo.graphicsDeviceName);
     Check(campus.BlenderMap && campus.BlenderMap.GroundTexture && campus.BlenderMap.WaterTexture &&
         campus.BlenderMap.transform.Find("基地实景 · 地表、植被与温室") &&
         campus.BlenderMap.TriangleCount > 10_000, "full central Blender scene and original photo textures loaded");
     for(int i=0;i<campus.stops.Length;i++)
     {
       var pt=campus.stops[i];
       Check(Physics.Raycast(pt+Vector3.up*3,Vector3.down,out var hit,4f,Campus.GroundMask)&&Mathf.Abs(pt.y-hit.point.y)<.05f,$"station {i+1} has registered floor {pt}");
       r.Teleport(pt,0); 
       for(int k=0;k<20;k++)r.Step(Vector2.zero,false,false,1f/60);
       Check(r.body.isGrounded,$"station {i+1} character grounded");
       Check(r.Interact(i)&&r.Modal&&r.Visits[i]&&campus.Photo(i),$"station {i+1} opens real reference photo");
       r.CloseStation();
     }
     foreach(var pixel in new[]{new Vector2(470,390),new Vector2(572,424)})
     {
       var p=FromPixel(pixel.x,pixel.y);
       Check(!Physics.Raycast(p+Vector3.up*5,Vector3.down,9f,Campus.GroundMask),"water has no walkable floor "+p);
     }
     var east=campus.stops[1];r.Teleport(east,-90);
     var initial=r.transform.position;
     bool blocked=false;
     for(int i=0;i<240;i++)blocked|=(r.Step(Vector2.up,true,false,1f/60)&CollisionFlags.Sides)!=0;
     Check(blocked&&r.body.isGrounded&&Vector3.Distance(initial,r.transform.position)>1f,"east bank walk and water-edge block");
     var bridge=FromPixel(497,443); var island=campus.stops[2]; 
     var delta=island-bridge; float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg; 
     r.Teleport(campus.Snap(bridge),yaw);
     var b0=r.transform.position;
     for(int i=0;i<275;i++)r.Step(Vector2.up,false,false,1f/60);
     Check(r.body.isGrounded&&Vector3.Distance(island,r.transform.position)<2f,"south bridge and island ground walk "+r.transform.position);
     r.Teleport(campus.spawn,-17);
     r.SetThird(false);r.PoseView();float a=Vector3.Distance(campus.view.transform.position,r.transform.position);
     r.SetThird(true);r.PoseView();float b=Vector3.Distance(campus.view.transform.position,r.transform.position);
     Check(a>1.5f&&b>a+.5f&&r.ThirdPerson,"first / third person switch with separate camera positions");
     r.SetThird(false);
     for(int i=0;i<150;i++)r.Step(Vector2.up,true,false,1f/60);
     Check(Vector3.Distance(campus.spawn,r.transform.position)>3f&&r.body.isGrounded,"spawn path runs and grounds character");
     string output=Parse("-farm-qa-dir",Application.persistentDataPath);
     Directory.CreateDirectory(output);
     r.Teleport(campus.spawn, -17); r.SetThird(false); r.PoseView();
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-entrance.png");
     r.SetThird(true); r.PoseView();
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-entrance-third.png");
     r.Teleport(east,-115);r.SetThird(false);r.PoseView();
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-first.png");
     for(int i=0;i<6;i++)yield return null;
     r.SetThird(true);r.PoseView();
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-third.png");
     for(int i=0;i<6;i++)yield return null;
     r.Teleport(island, -40f); r.SetThird(true); r.PoseView();
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-central-island.png");
     r.Teleport(campus.Snap(bridge), yaw); r.SetThird(true); r.PoseView();
     for(int frame=0;frame<4;frame++)yield return null;
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-south-bridge.png");
     r.Teleport(east, -115f); r.SetThird(true); r.PoseView();
     r.Interact(1);
     yield return new WaitForEndOfFrame();
     Capture(output, "qa-photo.png");
     r.CloseStation();
     string sceneViews=Parse("-farm-qa-views", "");
     if (sceneViews.Length != 0)
     {
       r.SetThird(false);
       r.enabled=false;
       var culture=System.Globalization.CultureInfo.InvariantCulture;
       foreach (string line in File.ReadAllLines(sceneViews))
       {
         if (string.IsNullOrWhiteSpace(line)) continue;
         string[] fields=line.Split(',');
         if (fields.Length!=5 || !System.Text.RegularExpressions.Regex.IsMatch(fields[0],"^[a-z0-9-]+$"))
           throw new InvalidDataException("Invalid campus QA viewpoint: " + line);
         var pos=campus.Snap(new Vector3(float.Parse(fields[1],culture),0,float.Parse(fields[2],culture)));
         float viewYaw=float.Parse(fields[3],culture), pitch=float.Parse(fields[4],culture);
         r.Teleport(pos,viewYaw);
         campus.view.transform.SetPositionAndRotation(pos+Vector3.up*1.6f, Quaternion.Euler(pitch,viewYaw,0));
         for(int frame=0;frame<5;frame++)yield return null;
         yield return new WaitForEndOfFrame();
         Capture(output,"scene-"+fields[0]+".png");
       }
     }
     for(int i=0;i<8;i++)yield return null;
     Debug.Log("FARM_TEST_RESULT failures="+failures);
     File.WriteAllText(Path.Combine(output,"qa-result.txt"),"failures="+failures);
     Application.Quit(failures==0?0:1);
   }
   void Capture(string directory, string filename)
   {
     var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
     try
     {
       frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
       var png = frame.EncodeToPNG();
       File.WriteAllBytes(Path.Combine(directory, filename), png);
       Check(png.Length > 16384, "rendered frame " + filename);
     }
     catch (System.Exception exception)
     {
       Check(false, "rendered frame " + filename + ": " + exception.Message);
     }
     finally
     {
       Destroy(frame);
     }
   }

   static string Parse(string key,string fallback)
   {
     var args=System.Environment.GetCommandLineArgs();
     int v=System.Array.IndexOf(args,key);
     return v>=0&&v+1<args.Length?args[v+1]:fallback;
   }
 }
}
