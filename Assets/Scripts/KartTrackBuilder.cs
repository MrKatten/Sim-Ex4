using System.Collections.Generic;
using System.IO;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Creates a permanent training course in a copy of the active kart scene.</summary>
public static class KartTrackBuilder
{
    private const string AssetFolder = "Assets/Generated/KartTrack";
    private const string TrackRoot = "Kart Track Environment";

    [MenuItem("Karting/Create training track")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before creating the track.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        bool found = false;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<KartController>(true)) found = true;
        if (!found)
        {
            EditorUtility.DisplayDialog("Karting", "Open your kart scene first (Karting > Build demo scene if needed).", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(AssetFolder);
        AssetDatabase.Refresh();

        // Save the current scene under a new name before any changes.
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/KartTrack.unity");
        if (!EditorSceneManager.SaveScene(scene, path)) return;

        Populate(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == path))
            scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Training track saved permanently: " + path);
    }

    private static void Populate(Scene scene)
    {
        GameObject ground = null;
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            if (obj.name == TrackRoot || obj.name == "Track marking" || obj.name == "Distance marker")
                Object.DestroyImmediate(obj);
            else if (obj.name == "Test ground") ground = obj;
        }
        var root = new GameObject(TrackRoot).transform;
        var road = new GameObject("Circuit and drag strip").transform; road.SetParent(root, false);
        var paint = new GameObject("Road markings and kerbs").transform; paint.SetParent(root, false);
        var props = new GameObject("Paddock and safety props").transform; props.SetParent(root, false);
        Material grass = Mat("Grass", new Color(.26f, .39f, .22f));
        Material asphalt = Mat("Asphalt", new Color(.125f, .15f, .17f));
        Material white = Mat("White", new Color(.91f, .93f, .91f));
        Material red = Mat("Kerb red", new Color(.78f, .10f, .06f));
        Material yellow = Mat("Yellow", new Color(.95f, .70f, .10f));
        Material rubber = Mat("Rubber", new Color(.047f, .052f, .057f));
        Material concrete = Mat("Concrete", new Color(.50f, .53f, .55f));
        Material blue = Mat("Paddock blue", new Color(.10f, .31f, .45f));
        Material orange = Mat("Orange", new Color(.98f, .30f, .055f));
        Material trunk = Mat("Tree trunks", new Color(.30f, .21f, .14f));
        Material leaves = Mat("Tree crowns", new Color(.15f, .32f, .18f));

        // One flat physical surface; the road, kerbs, paint and props are separate.
        // Match the original spawn and wheel force application height (y = 0).
        if (!ground)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Test ground";
        }
        ground.transform.position = new Vector3(-28f, -.5f, 85f);
        ground.transform.rotation = Quaternion.identity;
        ground.transform.localScale = new Vector3(130f, 1f, 264f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        // Stadium-shaped centreline: right straight x=0, left x=-48;
        // length 2*68+2*pi*24 = approximately 287 m. Road width 9 m.
        const float radius = 24f, lower = -11f, upper = 57f, width = 9f;
        var center = new List<Vector3>();
        for (int i = 0; i < 34; i++)
            center.Add(new Vector3(0, 0, Mathf.Lerp(lower, upper, i / 34f)));
        for (int i = 0; i < 40; i++)
        {
            float a = Mathf.PI * i / 40f;
            center.Add(new Vector3(-radius + radius * Mathf.Cos(a), 0, upper + radius * Mathf.Sin(a)));
        }
        for (int i = 0; i < 34; i++)
            center.Add(new Vector3(-48, 0, Mathf.Lerp(upper, lower, i / 34f)));
        for (int i = 0; i < 40; i++)
        {
            float a = Mathf.PI + Mathf.PI * i / 40f;
            center.Add(new Vector3(-radius + radius * Mathf.Cos(a), 0, lower + radius * Mathf.Sin(a)));
        }
        Strip(road, "Oval circuit", center, width, .016f, asphalt);
        // Straight-through spur for the full-gas 12-second and braking tests.
        Box(road, "Acceleration lane", new Vector3(0,.005f,126),new Vector3(9,.010f,148),asphalt);
        Box(road, "Drift practice pad", new Vector3(19,.007f,120),new Vector3(30,.012f,46),asphalt);

        for (int i = 0; i < center.Count; i++)
        {
            Vector3 a = center[i], b = center[(i+1)%center.Count];
            Vector3 dir = (b-a).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 mid = (a+b)*.5f;
            float length = Vector3.Distance(a,b);
            for (int side = -1; side <= 1; side += 2)
            {
                Segment(paint, "Edge stripe", mid+right*(side*4.12f), dir, length+.025f, .10f, .033f, white);
                if (i>=34 && i<74 || i>=108)
                    Segment(paint, "Flat kerb", mid+right*(side*4.65f), dir, length+.04f, .65f, .035f, i%2==0?red:white);
            }
            if (i%2==0)
                Segment(paint, "Center dash", mid, dir, Mathf.Min(1.45f,length), .10f, .035f, yellow);
        }
        for (int z=60; z<200; z+=8)
        {
            Box(paint, "Drag stripe", new Vector3(0,.036f,z),new Vector3(.10f,.008f,3.8f), yellow);
            foreach (int side in new[]{-1,1})
                Box(paint, "Drag lane edge",new Vector3(side*4.15f,.03f,z+3.5f),new Vector3(.10f,.008f,8f),white);
        }
        // Checker start line just ahead of the spawn.
        for(int x=0;x<18;x++) for(int z=0;z<2;z++)
            Box(paint,"Start line",new Vector3(-4.25f+x*.5f,.045f,3+z*.5f),
                new Vector3(.5f,.012f,.5f),(x+z)%2==0?white:rubber);

        // A modest pit lane and open-sided shelters, outside the driving lines.
        Box(road,"Pit apron", new Vector3(15,.006f,24),new Vector3(19,.01f,40),concrete);
        for(int i=0;i<5;i++)
        {
            float z=10+i*7;
            Box(paint,"Pit bay",new Vector3(15,.023f,z),new Vector3(8,.01f,.12f),white);
            Box(props,"Pit roof",new Vector3(23,2.7f,z),new Vector3(5,.18f,6.2f),blue);
            foreach(int s in new[]{-1,1})
                Box(props,"Pit support",new Vector3(25,1.35f,z+s*2.7f),new Vector3(.16f,2.7f,.16f),concrete,true);
        }
        // Low-poly tyre barriers outside the left straight; open runoff elsewhere.
        for(int i=0;i<22;i++)
        {
            float z=-7+i*2.9f;
            for(int j=0;j<2;j++)
            {
                Primitive(props,PrimitiveType.Cylinder,"Tyre barrier",new Vector3(-54.5f,.17f+j*.34f,z),
                    new Vector3(.74f,.17f,.74f),rubber,false);
            }
        }
        // Slalom cones on the separate drift pad; no contact physics to interfere with demonstrations.
        for(int i=0;i<7;i++)
        {
            Vector3 p=new Vector3(18+((i%2==0)?-3:3),0,100+i*6);
            Box(props,"Cone base",p+Vector3.up*.055f,new Vector3(.62f,.11f,.62f),rubber);
            Primitive(props,PrimitiveType.Cylinder,"Cone",p+Vector3.up*.26f,new Vector3(.34f,.20f,.34f),orange,false);
            Primitive(props,PrimitiveType.Cylinder,"Cone stripe",p+Vector3.up*.29f,new Vector3(.35f,.04f,.35f),white,false);
        }

        // Physical barriers only at the perimeter: plenty of safe run-off.
        Box(props,"West perimeter",new Vector3(-92,.42f,85),new Vector3(.55f,.84f,260),concrete,true);
        Box(props,"East perimeter",new Vector3(36,.42f,85),new Vector3(.55f,.84f,260),concrete,true);
        Box(props,"South perimeter",new Vector3(-28,.42f,-45),new Vector3(128,.84f,.55f),concrete,true);
        Box(props,"North perimeter",new Vector3(-28,.42f,215),new Vector3(128,.84f,.55f),concrete,true);
        // Trees and greenery provide useful visual reference for speed and steering.
        for(int i=0;i<12;i++)
        {
            float z=-32+i*21;
            Tree(props,new Vector3(-69,0,z),trunk,leaves);
        }
        for(int i=0;i<5;i++) Tree(props,new Vector3(-33+i*4,0,20+i*3),trunk,leaves);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.57f,.60f,.64f);
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            Light light = obj.GetComponent<Light>();
            if (light && light.type == LightType.Directional)
            {
                light.intensity = 1.15f;
                light.shadows = LightShadows.Soft;
            }
        }
    }

    private static Material Mat(string name, Color color)
    {
        string path = AssetFolder + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing) return existing;
        Shader shader = GraphicsSettings.currentRenderPipeline ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Standard");
        var material = new Material(shader) { color = color };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .10f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .10f);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static void Strip(Transform parent,string name,List<Vector3> center,float width,float height,Material material)
    {
        var vertices=new Vector3[center.Count*2];
        var triangles=new int[center.Count*6];
        for(int i=0;i<center.Count;i++)
        {
            Vector3 dir=(center[(i+1)%center.Count]-center[(i+center.Count-1)%center.Count]).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,dir);
            vertices[2*i]=center[i]-right*width*.5f+Vector3.up*height;
            vertices[2*i+1]=center[i]+right*width*.5f+Vector3.up*height;
            int k=6*i, a=2*i, b=2*((i+1)%center.Count);
            triangles[k]=a; triangles[k+1]=b; triangles[k+2]=a+1;
            triangles[k+3]=a+1; triangles[k+4]=b; triangles[k+5]=b+1;
        }
        var mesh=new Mesh {name=name,vertices=vertices,triangles=triangles};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(AssetFolder+"/Circuit.asset"));
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    private static void Segment(Transform parent,string name,Vector3 position,Vector3 dir,float length,float width,float height,Material material)
    {
        var obj=Box(parent,name,position+Vector3.up*height,new Vector3(width,.008f,length),material);
        obj.transform.rotation=Quaternion.LookRotation(dir,Vector3.up);
    }

    private static GameObject Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material,bool collision=false)
    {
        return Primitive(parent,PrimitiveType.Cube,name,position,scale,material,collision);
    }

    private static GameObject Primitive(Transform parent,PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material,bool collision)
    {
        GameObject obj=GameObject.CreatePrimitive(type);
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        obj.GetComponent<Renderer>().sharedMaterial=material;
        if (!collision) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static void Tree(Transform parent,Vector3 pos,Material trunk,Material leaves)
    {
        Primitive(parent,PrimitiveType.Cylinder,"Tree trunk",pos+Vector3.up*1.3f,new Vector3(.35f,1.3f,.35f),trunk,false);
        Primitive(parent,PrimitiveType.Sphere,"Tree crown",pos+Vector3.up*3.1f,new Vector3(2.6f,3.4f,2.6f),leaves,false);
    }
}
