using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using GaussianSplatting.Runtime;

namespace FarmWalk
{
    [Serializable] public sealed class MapPoint { public float x,z; public Vector3 At(float y) => new Vector3(x,y,z); }
    [Serializable] public sealed class Basin { public MapPoint[] points; }
    [Serializable] public sealed class Station : MapPointBase { public string title,note,photo,source; }
    [Serializable] public class MapPointBase { public float x,z; public Vector3 At(float y) => new Vector3(x,y,z); }
    [Serializable] public sealed class Survey { public float poolLevel; public Basin[] basins; public MapPoint[] bounds; public Station[] places; }

    [Serializable] public sealed class CutBoundary { public MapPoint[] points; }

    public sealed class Campus : MonoBehaviour
    {
        public GaussianSplatRenderer splats;
        public Material groundMaterial, waterMaterial, avatarMaterial, shoreMaterial;
        public Survey survey;
        public Camera view;
        public Rover rover;
        public bool ready;
        public Vector3 spawn;
        public Vector3[] stops;
        public Texture2D[] photos;
        public Texture2D minimap;
        public MeshCollider Ground {get; private set;}
        public FullBlenderMap BlenderMap { get; private set; }
        Material centralGround, centralWater;
        MapPoint[] centralBoundary;
        public const int BarrierLayer = 8, GroundLayer = 9;
        public const int GroundMask = 1<<GroundLayer, BarrierMask=1<<BarrierLayer;
        static string Data(string file) => Path.Combine(Application.streamingAssetsPath,file);
        public Vector3 Snap(Vector3 pos, float offset=0)
        {
            if(Physics.Raycast(pos+Vector3.up*7f, Vector3.down, out var hit, 18f, GroundMask, QueryTriggerInteraction.Ignore)) pos.y=hit.point.y+offset;
            return pos;
        }
        void Awake()
        {
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            survey=JsonUtility.FromJson<Survey>(File.ReadAllText(Data("campus-survey.json")));
            centralBoundary=JsonUtility.FromJson<CutBoundary>(File.ReadAllText(Data("central-cut.json"))).points;
            if (centralBoundary == null || centralBoundary.Length < 3)
                throw new InvalidDataException("Invalid central model boundary");
            BlenderMap=FullBlenderMap.Load(transform);
            PrepareCentralMaterials();
            BuildTerrain();
            Physics.SyncTransforms();
            for(int i=0;i<survey.basins.Length;i++) BuildBasin(i,survey.basins[i].points);
            Walls("Campus boundary",survey.bounds,0,4.8f);
            Physics.SyncTransforms();
            photos=new Texture2D[survey.places.Length];
            minimap = LoadPhoto("guide.jpg");
            stops=new Vector3[survey.places.Length];
            for(int i=0;i<stops.Length;i++)
            {
                stops[i]=Snap(survey.places[i].At(0));
            }
            spawn=stops[0];
            rover.Begin(this,spawn);
            ready=true;
            Debug.Log($"FARM_READY ground={Ground.sharedMesh.vertexCount} triangles={Ground.sharedMesh.triangles.Length/3} pools={survey.basins.Length} stations={stops.Length} spawn={spawn}");
        }
        void PrepareCentralMaterials()
        {
            var photoGround=Resources.Load<Shader>("CentralSurveyGround");
            if (!photoGround || !BlenderMap.GroundTexture || !BlenderMap.WaterTexture)
                throw new InvalidDataException("Central ground or water photograph unavailable");
            centralGround=new Material(photoGround) { name="Central Blender ground photograph" };
            centralGround.SetTexture("_SourcePhoto", BlenderMap.GroundTexture);
            centralGround.SetVector("_PhotoU", new Vector4(.004444773f, .000034590f, .011635771f, .285892205f));
            centralGround.SetVector("_PhotoV", new Vector4(-.013944834f, .000052719f, .005326661f, .674767996f));
            centralWater=new Material(waterMaterial) { name=BlenderMap.WaterName };
            centralWater.SetTexture("_SourcePhoto", BlenderMap.WaterTexture);
            centralWater.SetVector("_PhotoU", new Vector4(-.002121702f, .000078379f, .019064158f, .298022524f));
            centralWater.SetVector("_PhotoV", new Vector4(-.021663941f, .000040711f, -.002411206f, .987004929f));
        }

        bool InCentralBoundary(Vector3 point)
        {
            for (int i=0; i<centralBoundary.Length; i++)
            {
                Vector3 a=centralBoundary[i].At(0), b=centralBoundary[(i+1)%centralBoundary.Length].At(0);
                if (Cross(a,b,point)<-.0001f) return false;
            }
            return true;
        }

        void OnDestroy()
        {
            if (centralGround) Destroy(centralGround);
            if (centralWater) Destroy(centralWater);
        }

        public Texture2D LoadPhoto(string file)
        {
            var path=Data(file);
            if(!File.Exists(path))return null;
            var image=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(!image.LoadImage(File.ReadAllBytes(path),true)) {Destroy(image);return null;}
            image.wrapMode=TextureWrapMode.Clamp;
            return image;
        }
        public Texture2D Photo(int i) => photos[i] ? photos[i] : (photos[i]=LoadPhoto(survey.places[i].photo));
        void BuildTerrain()
        {
            using var rr=new BinaryReader(File.OpenRead(Data("ground.bin")));
            int nx=rr.ReadInt32(),nz=rr.ReadInt32();
            float x0=rr.ReadSingle(),z0=rr.ReadSingle(),step=rr.ReadSingle();
            if(nx<2||nz<2||nx*nz>1_000_000)throw new InvalidDataException("Invalid survey raster");
            Vector3[] v=new Vector3[nx*nz]; Color32[] colors=new Color32[v.Length];
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)v[z*nx+x]=new Vector3(x0+x*step,rr.ReadSingle(),z0+z*step);
            for(int i=0;i<colors.Length;i++)colors[i]=new Color32(rr.ReadByte(),rr.ReadByte(),rr.ReadByte(),255);
            var exterior=new List<int>(nx*nz*6);
            var central=new List<int>();
            void AddTriangle(int a,int b,int c)
            {
                var section=InCentralBoundary((v[a]+v[b]+v[c])/3) ? central : exterior;
                section.Add(a); section.Add(b); section.Add(c);
            }
            for(int z=0;z<nz-1;z++)for(int x=0;x<nx-1;x++)
            {
                int a=z*nx+x,b=a+nx,c=a+1,d=b+1; byte flags=rr.ReadByte();
                if((flags&1)!=0) AddTriangle(a,b,c);
                if((flags&2)!=0) AddTriangle(b,d,c);
            }
            var g=new GameObject("Ground | reconstructed walkable surface");g.transform.SetParent(transform);
            g.layer=GroundLayer;
            var m=new Mesh{name="Survey height and bridge surfaces",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.vertices=v; m.colors32=colors; m.subMeshCount=2;
            m.SetTriangles(exterior,0,false);
            m.SetTriangles(central,1,false);
            m.RecalculateNormals(); m.RecalculateBounds();
            Ground=g.AddComponent<MeshCollider>(); Ground.sharedMesh=m;
            g.AddComponent<MeshFilter>().sharedMesh=m;
            g.AddComponent<MeshRenderer>().sharedMaterials=new[]{groundMaterial,centralGround};
        }
        static float Cross(Vector3 a,Vector3 b,Vector3 c)=>(b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
        static bool InTriangle(Vector3 q,Vector3 a,Vector3 b,Vector3 c)
        {
            return Cross(a,b,q)<=0.00001f && Cross(b,c,q)<=0.00001f && Cross(c,a,q)<=0.00001f;
        }
        static int[] Triangulate(Vector3[] v)
        {
            var ids=new List<int>();float area=0;
            for(int i=0;i<v.Length;i++){var a=v[i];var b=v[(i+1)%v.Length];area+=a.x*b.z-b.x*a.z;ids.Add(i);}
            if(area>0)ids.Reverse();
            var t=new List<int>();int attempts=0;
            while(ids.Count>2 && attempts++<v.Length*v.Length)
            {
                bool found=false;
                for(int i=0;i<ids.Count;i++)
                {
                    int a=ids[(i+ids.Count-1)%ids.Count],b=ids[i],c=ids[(i+1)%ids.Count];
                    if(Cross(v[a],v[b],v[c])>=-0.00001f)continue;
                    bool blocked=false;
                    foreach(var id in ids)if(id!=a&&id!=b&&id!=c&&InTriangle(v[id],v[a],v[b],v[c])){blocked=true;break;}
                    if(blocked)continue;
                    t.Add(a);t.Add(b);t.Add(c);ids.RemoveAt(i);found=true;break;
                }
                if(!found)throw new InvalidDataException("Water outline overlaps itself");
            }
            return t.ToArray();
        }
        void BuildBasin(int index,MapPoint[] p)
        {
            var v=Array.ConvertAll(p,x=>x.At(survey.poolLevel));
            var mesh=new Mesh{name=$"Basin {index+1} repaired water"}; mesh.vertices=v;
            mesh.triangles=Triangulate(v);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var g=new GameObject(mesh.name);g.transform.SetParent(transform);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=centralWater;
            Shoreline($"Basin {index+1} stone lip",p,survey.poolLevel);
            Walls($"Basin {index+1} edge collision",p,survey.poolLevel,3.0f);
        }
        void Shoreline(string name,MapPoint[] p,float surface)
        {
            int len=p.Length; float area=0;
            for(int i=0;i<len;i++){var a=p[i];var b=p[(i+1)%len];area+=a.x*b.z-b.x*a.z;}
            float sign=area>=0?1:-1;
            var v=new Vector3[len*4];var tint=new Color32[v.Length];var tr=new int[len*18];
            for(int i=0;i<len;i++)
            {
                var pos=p[i].At(surface);
                var l=(pos-p[(i+len-1)%len].At(surface)).normalized;
                var r=(p[(i+1)%len].At(surface)-pos).normalized;
                var n=(new Vector3(l.z,0,-l.x)+new Vector3(r.z,0,-r.x)).normalized*sign;
                var bank=Snap(pos+n*.66f); float top=Mathf.Max(bank.y-.05f,surface+.075f);
                v[4*i]=pos-n*.09f+Vector3.up*.014f;
                v[4*i+1]=pos+n*.055f+Vector3.up*(top-surface);
                v[4*i+2]=pos+n*.245f+Vector3.up*(top-surface-.009f);
                v[4*i+3]=pos+n*.69f+Vector3.up*(Mathf.Max(surface+.055f,bank.y-.085f)-surface);
                tint[4*i]=new Color32(72,75,68,255);tint[4*i+1]=new Color32(118,114,103,255);
                tint[4*i+2]=new Color32(129,124,111,255);tint[4*i+3]=new Color32(104,104,93,255);
                int j=(i+1)%len;
                for(int k=0;k<3;k++)
                {
                    int q=i*18+k*6,a=4*i+k,b=4*j+k,c=a+1,d=b+1;
                    if(sign>0){tr[q]=a;tr[q+1]=c;tr[q+2]=b;tr[q+3]=b;tr[q+4]=c;tr[q+5]=d;}
                    else {tr[q]=a;tr[q+1]=b;tr[q+2]=c;tr[q+3]=b;tr[q+4]=d;tr[q+5]=c;}
                }
            }
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.colors32=tint;mesh.triangles=tr;mesh.RecalculateNormals();
            var ob=new GameObject(name);ob.transform.SetParent(transform);ob.AddComponent<MeshFilter>().sharedMesh=mesh;
            ob.AddComponent<MeshRenderer>().sharedMaterial=shoreMaterial;
        }

        void Walls(string title,MapPoint[] p,float y,float height)
        {
            var parent=new GameObject(title);parent.transform.SetParent(transform);
            for(int j=0;j<p.Length;j++)
            {
                var a=p[j].At(y);var b=p[(j+1)%p.Length].At(y);var dir=b-a;
                if(dir.sqrMagnitude<.0001f) continue;
                var g=new GameObject($"{j+1:00}");g.layer=BarrierLayer;g.transform.SetParent(parent.transform);
                g.transform.SetPositionAndRotation((a+b)*.5f+Vector3.up*(height*.5f-.3f),Quaternion.LookRotation(dir,Vector3.up));
                g.AddComponent<BoxCollider>().size=new Vector3(.17f,height,dir.magnitude+.15f);
            }
        }
    }
}