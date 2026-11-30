using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
using FarmWalk;
using GaussianSplatting.Runtime;

public static class FarmDelivery
{
    [MenuItem("Farm Walk/Build Windows")]
    public static void Build()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D12});
        PlayerSettings.productName="Farm Training Campus";
        PlayerSettings.companyName="Campus Studio";
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        const string scene = "Assets/Scenes/FarmTrainingCampus.unity";
        if (File.Exists(scene))
        {
            BuildPlayer(scene);
            return;
        }
        var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!Directory.Exists("Assets/Scenes"))Directory.CreateDirectory("Assets/Scenes");
        if(!Directory.Exists("Assets/FarmWalk/Materials"))Directory.CreateDirectory("Assets/FarmWalk/Materials");
        var root=new GameObject("Farm Training Campus");
        var world=root.AddComponent<Campus>();
        var g=new GameObject("Registered Gaussian scan");
        g.transform.SetParent(root.transform,false);
        g.transform.localRotation=Quaternion.Euler(-90,0,0);
        g.transform.localScale=new Vector3(1,-1,1);
        var splat=g.AddComponent<GaussianSplatRenderer>();
        splat.m_SourcePath="campus.ply";splat.m_SHOrder=2;
        world.splats=splat;
        world.groundMaterial=MaterialFor("Ground","FarmWalk/SurveyGround");
        world.waterMaterial=MaterialFor("Water","FarmWalk/PondWater");
        world.avatarMaterial=MaterialFor("Avatar","Standard");
        world.shoreMaterial=MaterialFor("Stone lip","FarmWalk/StoneLip");
        var sun=new GameObject("Fill light");var light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.13f;
        sun.transform.rotation=Quaternion.Euler(47,-38,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.53f,.55f);
        var player=new GameObject("Player rover");player.transform.SetParent(root.transform,false);
        var rv=player.AddComponent<Rover>();world.rover=rv;rv.campus=world;rv.suit=world.avatarMaterial;
        var camG=new GameObject("Main Camera");camG.tag="MainCamera";
        var cam=camG.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.59f,.70f,.79f);cam.nearClipPlane=.09f;cam.farClipPlane=255;cam.fieldOfView=67;
        cam.allowHDR=false;cam.allowMSAA=false;
        world.view=cam;rv.view=cam;
        var guide=root.AddComponent<Guide>();guide.campus=world;
        var qa=root.AddComponent<SmokeCheck>();qa.campus=world;
        EditorSceneManager.SaveScene(sc,scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene,true)};
        AssetDatabase.SaveAssets();
        BuildPlayer(scene);
    }

    static void BuildPlayer(string scene)
    {
        var args = System.Environment.GetCommandLineArgs();
        var option = System.Array.IndexOf(args, "-farm-build-dir");
        string folder = option >= 0 && option + 1 < args.Length ? args[option + 1] : "../Windows_试玩版";
        string output = Path.GetFullPath(Path.Combine(folder, "FarmTrainingCampus.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scene},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Windows build failed: "+report.summary.result);
        Debug.Log($"FARM_BUILD_PASS {output} {report.summary.totalSize} bytes");
    }
    static Material MaterialFor(string title,string shader)
    {
        string p="Assets/FarmWalk/Materials/"+title+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,p);}
        return m;
    }
}
