#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

[InitializeOnLoad]
public static class NavalFirstOpen
{
    static NavalFirstOpen()
    {
        EditorApplication.delayCall += CheckFirstOpen;
    }
    private static void CheckFirstOpen()
    {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += CheckFirstOpen; return; }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/NAVAL_STRIKE_Atlantic.unity") == null)
            {
                try { NavalBuilder.Build(); }
                catch (Exception ex) { Debug.LogError("NAVAL STRIKE initial scene build failed. Choose NAVAL STRIKE > 01 Build/Rebuild Ocean Battle. " + ex); }
            }
    }
}

public class NavalBuilder
{
    const string Root="Assets/";
    const string ScenePath="Assets/Scenes/NAVAL_STRIKE_Atlantic.unity";
    static NavalAssetLibrary library;
    static Material navy, deck, rust, dark, black, island, sea, submarine, white, red, shipGlass, thermal;

    [MenuItem("NAVAL STRIKE/01 - BUILD or REBUILD Ocean Battle")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stop Play Mode first."); return; }
        EnsureDirectory("Assets/Materials"); EnsureDirectory("Assets/Scenes"); EnsureDirectory("Assets/Resources");
        library=AssetDatabase.LoadAssetAtPath<NavalAssetLibrary>("Assets/Resources/NavalAssetLibrary.asset");
        if(library==null)
        {
            library=ScriptableObject.CreateInstance<NavalAssetLibrary>();
            AssetDatabase.CreateAsset(library,"Assets/Resources/NavalAssetLibrary.asset");
        }
        CreateMaterials();
        Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("NAVAL STRIKE / NORTH ATLANTIC / LEVEL 01");
        MakeLighting();
        GameObject managerObj=new GameObject("MISSION DIRECTOR / HUD / WEATHER / AUDIO");
        NavalDirector mission=managerObj.AddComponent<NavalDirector>();
        mission.cannonClip=Audio("cannon_boom.wav");
        mission.missileClip=Audio("missile_launch.wav");
        mission.impactClip=Audio("metal_impact.wav");
        mission.explosionClip=Audio("ship_explosion.wav");
        mission.oceanAmbience=Audio("ocean_wind.wav");
        mission.engineAmbience=Audio("diesel_engine.wav");
        mission.lockClip=Audio("radar_ping.wav");
        mission.winClip=Audio("mission_complete.wav");
        mission.sirenClip=Audio("hull_alarm.wav");
        mission.deckFootstepClip=Audio("deck_footsteps.wav");
        mission.thermalMaterial=thermal;
        GameObject player=MakeShip(true,"PLAYER / DETERMINATION DDG-11",Vector3.zero,0,0);
        mission.Player=player.GetComponent<NavalShip>();
        GameObject cameraObj=new GameObject("CHASE / BRIDGE / THERMAL CAMERA");
        Camera cam=cameraObj.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.fieldOfView=70f; cam.farClipPlane=5800f; cam.nearClipPlane=.12f;
        cameraObj.AddComponent<AudioListener>();
        cameraObj.AddComponent<NavalThermal>().material=thermal;
        cameraObj.transform.position=new Vector3(0,42,-122);
        cameraObj.transform.LookAt(new Vector3(0,9,80));
        mission.gameCamera=cam;
        GameObject oceanRoot=new GameObject("REPLACEABLE OCEAN SLOT / DISABLE BUILT IN TO IMPORT YOUR WATER");
        var oceanController=oceanRoot.AddComponent<OceanWorld>();
        oceanController.follow=player.transform;
        if(library.oceanPrefab != null)
        {
            var custom=(GameObject)PrefabUtility.InstantiatePrefab(library.oceanPrefab);
            custom.transform.SetParent(oceanRoot.transform,false);
            custom.transform.localScale=library.oceanModelScale;
        }
        else
        {
            var seaObj=new GameObject("OCEAN / WAVE DISPLACEMENT MESH AND FOAM SHADER");
            seaObj.transform.SetParent(oceanRoot.transform,false);
            var mf=seaObj.AddComponent<MeshFilter>(); mf.sharedMesh=CreateOceanMesh();
            var renderer=seaObj.AddComponent<MeshRenderer>(); renderer.sharedMaterial=sea;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        GameObject enemyParent=new GameObject("ENEMY FLEET / AI DESTROYERS / FRIGATES / SUBMARINE");
        Vector3[] positions={new Vector3(470,0,830),new Vector3(-690,0,890),new Vector3(890,0,410),
            new Vector3(-1150,0,210),new Vector3(760,0,-880),new Vector3(-860,0,-760),new Vector3(1150,0,1150)};
        NavalShip[] fleet=new NavalShip[positions.Length];
        for (int i=0;i<positions.Length;i++)
        {
            int kind=i==5?2: i%3==0?1:0;
            var e=MakeShip(false,$"HOSTILE {i+1:00} / {(kind==2?"U-BOAT":kind==1?"FRIGATE":"DESTROYER")}",positions[i],i,kind);
            e.transform.SetParent(enemyParent.transform);
            e.transform.rotation=Quaternion.LookRotation(-positions[i].normalized,Vector3.up);
            fleet[i]=e.GetComponent<NavalShip>();
        }
        mission.enemies=fleet;
        var islands=new GameObject("DISTANT ISLANDS / 4KM NAVIGATION REFERENCES");
        Vector3[] landmarks={new Vector3(-2400,0,1350),new Vector3(2180,0,-1900),new Vector3(1640,0,2450),new Vector3(-2700,0,-2250)};
        for (int i=0;i<landmarks.Length;i++) MakeIsland(islands.transform,landmarks[i],i);
        MakeBuoys();
        var sceneAsset=EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject=managerObj;
        Debug.Log("NAVAL STRIKE: 1 player ship, 7 NPC vessels, ocean and mission created. Open the Game tab then press PLAY. Press T for thermal, 2 for missiles, TAB to cycle targets.");
    }

    [MenuItem("NAVAL STRIKE/02 - OPEN OCEAN BATTLE SCENE")]
    public static void Open()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null)
            EditorSceneManager.OpenScene(ScenePath);
        else Build();
    }
    [MenuItem("NAVAL STRIKE/03 - SELECT SHIP AND OCEAN REPLACEMENT SLOTS")]
    public static void OpenLibrary()
    {
        library=AssetDatabase.LoadAssetAtPath<NavalAssetLibrary>("Assets/Resources/NavalAssetLibrary.asset");
        if (library==null) { Build(); library=AssetDatabase.LoadAssetAtPath<NavalAssetLibrary>("Assets/Resources/NavalAssetLibrary.asset"); }
        Selection.activeObject=library; EditorGUIUtility.PingObject(library);
        Debug.Log("Drag your imported prefab onto Player Ship, Enemy Destroyer, Frigate, Submarine, or Ocean slots. Then choose Build/Rebuild. Existing gameplay remains on the root objects.");
    }
    [MenuItem("NAVAL STRIKE/04 - USE SELECTED PREFAB AS PLAYER SHIP")]
    public static void ReplacePlayer(){ ReplaceSelected(0); }
    [MenuItem("NAVAL STRIKE/05 - USE SELECTED PREFAB AS ENEMY DESTROYER")]
    public static void ReplaceEnemy(){ ReplaceSelected(1); }
    [MenuItem("NAVAL STRIKE/06 - USE SELECTED PREFAB AS OCEAN")]
    public static void ReplaceOcean(){ ReplaceSelected(2); }
    static void ReplaceSelected(int which)
    {
        var model=Selection.activeObject as GameObject;
        if(model==null || !EditorUtility.IsPersistent(model)) { EditorUtility.DisplayDialog("Select an imported model","Select a Prefab or FBX in the Project window first.","OK"); return; }
        library=AssetDatabase.LoadAssetAtPath<NavalAssetLibrary>("Assets/Resources/NavalAssetLibrary.asset");
        if(library==null) { EditorUtility.DisplayDialog("Build first","Choose NAVAL STRIKE > 01 first.","OK");return; }
        if(which==0) library.playerShipPrefab=model;
        else if(which==1) library.enemyDestroyerPrefab=model;
        else library.oceanPrefab=model;
        EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Model assigned","Assigned "+model.name+". Now choose NAVAL STRIKE > 01 Build/Rebuild to recreate the battlefield.","OK");
    }

    [MenuItem("NAVAL STRIKE/07 - BUILD WINDOWS GAME (x64)")]
    static void BuildWindows()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null) Build();
        string dir=EditorUtility.SaveFolderPanel("Windows game build output",Application.dataPath,"NavalStrike_Windows");
        if(string.IsNullOrEmpty(dir)) return;
        string result=System.IO.Path.Combine(dir,"NavalStrike.exe");
        var options=new BuildPlayerOptions {scenes=new[]{ScenePath},locationPathName=result,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None};
        var report=BuildPipeline.BuildPlayer(options);
        Debug.Log("Windows build result: "+report.summary.result+" ("+report.summary.totalErrors+" errors). Output: "+result);
    }
    static void EnsureDirectory(string path)
    {
        if (!System.IO.Directory.Exists(path)) System.IO.Directory.CreateDirectory(path);
    }
    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/"+name+".png");
    static AudioClip Audio(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name);
    static Material Make(string name,Color color,float metallic,float gloss,string map)
    {
        string path="Assets/Materials/"+name+".mat";
        Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            Shader shader=Shader.Find("Standard");
            m=new Material(shader); m.name=name; AssetDatabase.CreateAsset(m,path);
        }
        m.color=color; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",gloss);
        var t=Tex(map+"_albedo"); if(t!=null) m.mainTexture=t;
        var normal=Tex(map+"_normal"); if(normal!=null) {m.EnableKeyword("_NORMALMAP");m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.65f);}
        var packed=Tex(map+"_metallic"); if(packed!=null) {m.SetTexture("_MetallicGlossMap",packed);m.EnableKeyword("_METALLICGLOSSMAP");}
        EditorUtility.SetDirty(m);
        return m;
    }
    static void CreateMaterials()
    {
        navy=Make("HULL_NAVY_PBR",new Color(.70f,.76f,.83f),.75f,.72f,"naval_hull");
        deck=Make("DECK_WEAR_NONSKID",Color.white,.25f,.42f,"naval_deck");
        rust=Make("WEATHERED_RUST_METAL",Color.white,.8f,.27f,"naval_rust");
        dark=Make("DARK_MILITARY_STEEL",Color.white,.73f,.59f,"naval_dark");
        black=Make("RUBBER_BLACK",new Color(.10f,.12f,.14f),.1f,.32f,"rubber_black");
        island=Make("COAST_ROCK",Color.white,.02f,.22f,"coastal_rock");
        submarine=Make("SUBMARINE_PAINT",new Color(.65f,.69f,.72f),.7f,.56f,"submarine_paint");
        white=Make("NAVAL_LABELS_PAINT",Color.white,.1f,.4f,"naval_white");
        red=Make("ANTI_RUST_HULL_RED",Color.white,.35f,.27f,"antifoul_red");
        shipGlass=Make("BRIDGE_GLASS",new Color(.2f,.39f,.52f),.15f,.88f,"naval_glass");
        Shader oceanShader=Shader.Find("Naval/Ocean"); if(oceanShader==null) {Debug.LogWarning("Ocean shader not imported yet. Will use Standard fallback. Rebuild once after Shader imports.");oceanShader=Shader.Find("Standard");}
        string waterpath="Assets/Materials/OCEAN_WATER_REPLACEABLE.mat";
        sea=AssetDatabase.LoadAssetAtPath<Material>(waterpath);
        if(sea==null){sea=new Material(oceanShader); AssetDatabase.CreateAsset(sea,waterpath);}
        sea.shader=oceanShader;
        if (sea.HasProperty("_NormalTex")) sea.SetTexture("_NormalTex",Tex("ocean_normal"));
        if (sea.HasProperty("_FoamTex")) sea.SetTexture("_FoamTex",Tex("ocean_foam"));
        EditorUtility.SetDirty(sea);
        string thermpath="Assets/Materials/THERMAL_IMAGE_EFFECT.mat";
        thermal=AssetDatabase.LoadAssetAtPath<Material>(thermpath);
        Shader thermalShader=Shader.Find("Hidden/NavalThermal"); if(thermalShader==null) thermalShader=Shader.Find("Unlit/Texture");
        if(thermal==null){thermal=new Material(thermalShader);AssetDatabase.CreateAsset(thermal,thermpath);}
        thermal.shader=thermalShader; EditorUtility.SetDirty(thermal);
    }
    static void MakeLighting()
    {
        var lightObj=new GameObject("SUN / OVERCAST NORTH ATLANTIC");
        Light light=lightObj.AddComponent<Light>(); light.type=LightType.Directional;
        light.color=new Color(.88f,.93f,1f); light.intensity=1.2f;
        light.shadows=LightShadows.Soft; light.shadowStrength=.65f;
        lightObj.transform.rotation=Quaternion.Euler(39f,-55f,0f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.35f,.45f,.57f);
        RenderSettings.ambientEquatorColor=new Color(.24f,.36f,.47f);
        RenderSettings.ambientGroundColor=new Color(.13f,.18f,.23f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.41f,.55f,.65f);
        RenderSettings.fogDensity=.00023f;
        var panorama=Tex("atmosphere_clouds_8k");
        var panoramaShader=Shader.Find("Skybox/Panoramic");
        if (panorama!=null && panoramaShader!=null)
        {
            var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/NORTH_ATLANTIC_SKY.mat");
            if (sky==null) {sky=new Material(panoramaShader);AssetDatabase.CreateAsset(sky,"Assets/Materials/NORTH_ATLANTIC_SKY.mat");}
            sky.shader=panoramaShader;
            sky.SetTexture("_MainTex",panorama);
            sky.SetFloat("_Exposure",.85f);
            RenderSettings.skybox=sky;
        }
        else
        {
            var skyShader=Shader.Find("Skybox/Procedural");
            if(skyShader!=null)
            {
                Material sky=new Material(skyShader);
                sky.SetFloat("_AtmosphereThickness",1.12f); sky.SetFloat("_Exposure",1.10f);
                RenderSettings.skybox=sky;
            }
        }
        RenderSettings.sun=light;
    }
    static Mesh CreateOceanMesh()
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/OceanGrid_3200m.asset");
        if(mesh!=null) return mesh;
        int div=190; float width=4800f;
        Vector3[] vertices=new Vector3[(div+1)*(div+1)];
        Vector2[] uv=new Vector2[vertices.Length];
        int[] triangles=new int[div*div*6];
        for(int y=0;y<=div;y++) for(int x=0;x<=div;x++)
        {
            int n=y*(div+1)+x;
            vertices[n]=new Vector3((x/(float)div-.5f)*width,0f,(y/(float)div-.5f)*width);
            uv[n]=new Vector2(x/(float)div*48f,y/(float)div*48f);
        }
        int k=0;
        for(int y=0;y<div;y++) for(int x=0;x<div;x++)
        {
            int a=y*(div+1)+x, b=a+1, c=a+div+1,d=c+1;
            triangles[k++]=a;triangles[k++]=c;triangles[k++]=b;
            triangles[k++]=b;triangles[k++]=c;triangles[k++]=d;
        }
        mesh=new Mesh(); mesh.name="OCEAN_GRID_4800m_190_DIVS";
        mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(width,20f,width));
        AssetDatabase.CreateAsset(mesh,"Assets/Resources/OceanGrid_3200m.asset");
        return mesh;
    }
    static GameObject MakeShip(bool isPlayer,string name,Vector3 location,int index,int kind)
    {
        GameObject ship=new GameObject(name);
        ship.transform.position=location;
        var actor=ship.AddComponent<NavalShip>();
        actor.playerShip=isPlayer;actor.vesselName=isPlayer?"USS DETERMINATION":"HOSTILE "+(index+1).ToString("00")+(kind==2?" U-BOAT":kind==1?" FRIGATE":" DESTROYER");
        actor.maxSpeed=isPlayer?32f:kind==2?13f:kind==1?24f:26f;
        actor.turnRate=isPlayer?26f:kind==2?17f:22f;
        actor.maxHitPoints=isPlayer?1800f:kind==2?260f:kind==1?310f:410f;
        actor.hitPoints=actor.maxHitPoints;
        actor.acceleration=isPlayer?9f:5f;
        actor.engineAudio=Audio("diesel_engine.wav");
        var collider=ship.AddComponent<BoxCollider>();
        collider.center=new Vector3(0f,3f,0f);
        collider.size=kind==2?new Vector3(10f,7f,65f):kind==1?new Vector3(13f,11f,76f):new Vector3(16f,12f,105f);
        Rigidbody rb=ship.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        var pivot=new GameObject("REPLACEABLE SHIP MODEL PIVOT").transform;
        pivot.SetParent(ship.transform,false);actor.visualPivot=pivot;
        GameObject custom=null;
        if(library!=null)
        {
            if(isPlayer) custom=library.playerShipPrefab;
            else if(kind==0) custom=library.enemyDestroyerPrefab;
            else if(kind==1) custom=library.enemyFrigatePrefab;
            else custom=library.submarinePrefab;
        }
        bool ownModel=custom==null;
        if(ownModel)
        {
            string mesh=kind==2?"Submarine_66m.obj":kind==1?"Frigate_82m.obj":"Destroyer_106m.obj";
            custom=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/"+mesh);
            if(custom==null) Debug.LogWarning("Model not imported: "+mesh+". Rebuild after Assets finish importing.");
        }
        if(custom!=null)
        {
            GameObject model=(GameObject)PrefabUtility.InstantiatePrefab(custom);
            model.transform.SetParent(pivot,false);
            model.name="VISUAL SHIP MESH / REPLACE WITH YOUR IMPORTED MODEL";
            if(!ownModel)
            {
                model.transform.localScale=isPlayer?library.playerModelScale:library.enemyModelScale;
                model.transform.localPosition=isPlayer?library.playerModelOffset:library.enemyModelOffset;
            }
            else PaintBuiltIn(model);
        }
        var wakeObj=new GameObject("FOAM WAKE / TRAIL OF SHIP");
        wakeObj.transform.SetParent(ship.transform,false);
        wakeObj.transform.localPosition=new Vector3(0f,.16f,kind==2?-29f:kind==1?-36f:-46f);
        var trail=wakeObj.AddComponent<TrailRenderer>();
        trail.time=9f;trail.minVertexDistance=1.25f;
        trail.startWidth=13f;trail.endWidth=22f;
        trail.startColor=new Color(.75f,.89f,.94f,.32f);
        trail.endColor=new Color(.72f,.85f,.91f,0f);
        var wakeShader=Shader.Find("Sprites/Default");
        if(wakeShader==null)wakeShader=Shader.Find("Unlit/Color");
        var wakeMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/OCEAN_FOAM_WAKE.mat");
        if(wakeMaterial==null){wakeMaterial=new Material(wakeShader);AssetDatabase.CreateAsset(wakeMaterial,"Assets/Materials/OCEAN_FOAM_WAKE.mat");}
        trail.sharedMaterial=wakeMaterial;
        var wake=wakeObj.AddComponent<NavalWake>();wake.ship=actor;wake.foamTrail=trail;
        var muzzle=new GameObject("CANNON MUZZLE").transform;
        muzzle.SetParent(ship.transform,false);muzzle.localPosition= new Vector3(0f,11f,41f);actor.cannonMuzzle=muzzle;
        var rockets=new GameObject("MISSILE VLS LAUNCH").transform;
        rockets.SetParent(ship.transform,false);rockets.localPosition=new Vector3(0f,12f,8f); actor.missileMuzzle=rockets;
        return ship;
    }
    static void PaintBuiltIn(GameObject go)
    {
        foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            string n=renderer.gameObject.name.ToLowerInvariant();
            Material m=navy;
            if(n.Contains("deck") || n.Contains("helipad") || n.Contains("gunfloor")) m=deck;
            else if(n.Contains("rust")||n.Contains("anchor")) m=rust;
            else if(n.Contains("rubber")||n.Contains("wheel")) m=black;
            else if(n.Contains("glass")||n.Contains("window")) m=shipGlass;
            else if(n.Contains("turret")||n.Contains("cannon")||n.Contains("missile")||n.Contains("radar")||n.Contains("mast")||n.Contains("antenna")||n.Contains("funnel")||n.Contains("ladder")||n.Contains("rail")) m=dark;
            else if(n.Contains("waterline")||n.Contains("underhull")) m=red;
            else if(n.Contains("lifeboat")||n.Contains("mark")) m=white;
            else if(n.Contains("sub")) m=submarine;
            renderer.sharedMaterial=m;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
    static void MakeIsland(Transform parent,Vector3 position,int seed)
    {
        var root=new GameObject("DISTANT ROCKY ISLAND "+(seed+1));root.transform.SetParent(parent); root.transform.position=position;
        var filter=root.AddComponent<MeshFilter>();var render=root.AddComponent<MeshRenderer>();render.sharedMaterial=island;
        int seg=56,rings=15;float radius=230f+seed*70f;
        var verts=new System.Collections.Generic.List<Vector3>();
        var indices=new System.Collections.Generic.List<int>();
        for(int j=0;j<=rings;j++)
        {
            float a=j/(float)rings;
            for(int i=0;i<=seg;i++)
            {
                float ang=i/(float)seg*Mathf.PI*2f;
                float noise=Mathf.PerlinNoise(i*.13f+seed,j*.23f+4f);
                float radial=a*radius*(.72f+noise*.42f);
                float height=(1f-a*a)*((seed+2)*14f+43f)+(Mathf.PerlinNoise(i*.37f,j*.22f+seed)*10f)-8f;
                if (j==rings) height=-10f;
                verts.Add(new Vector3(Mathf.Cos(ang)*radial,height,Mathf.Sin(ang)*radial));
            }
        }
        for(int j=0;j<rings;j++) for(int i=0;i<seg;i++)
        {
            int a=j*(seg+1)+i,b=a+1,c=a+seg+1,d=c+1;
            indices.Add(a);indices.Add(c);indices.Add(b);indices.Add(b);indices.Add(c);indices.Add(d);
        }
        var mesh=new Mesh();mesh.name="Island Rock Mesh";
        mesh.vertices=verts.ToArray(); mesh.triangles=indices.ToArray();mesh.RecalculateNormals();
        filter.sharedMesh=mesh;
    }
    static void MakeBuoys()
    {
        Material buoy=white;
        for(int i=0;i<14;i++)
        {
            float a=i*2.39996f;
            float r=550f+i*95f;
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name="SEA NAVIGATION BUOY "+(i+1);
            g.transform.position=new Vector3(Mathf.Cos(a)*r,1.3f,Mathf.Sin(a)*r);
            g.transform.localScale=new Vector3(1.2f,1.6f,1.2f);
            g.GetComponent<Renderer>().sharedMaterial=buoy;
            var light=g.AddComponent<Light>();light.type=LightType.Point;
            light.color=i%2==0?Color.red:Color.green;
            light.intensity=1.7f;light.range=16f;
        }
    }
}
#endif
