using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;

// Этот файл работает только в редакторе и не попадёт в сборку игры.
public static class PinewatchBuilder
{
    static string SceneFile(string name) => "Assets/Scenes/" + name + ".unity";
    static string[] Paths => new[] { SceneFile(LevelCatalog.Menu),
        SceneFile(LevelCatalog.Scenes[0]), SceneFile(LevelCatalog.Scenes[1]), SceneFile(LevelCatalog.Scenes[2]) };
    static bool Ready => System.Array.TrueForAll(Paths, File.Exists);

    // После перекомпиляции скриптов оставляем текущую сцену открытой.
    const string StartupHandled = "Pinewatch.StartupHandled";

    [InitializeOnLoadMethod]
    static void Schedule()
    {
        if (!Application.isBatchMode && !SessionState.GetBool(StartupHandled, false))
            EditorApplication.delayCall += FirstOpen;
    }

    static void FirstOpen()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += FirstOpen;
            return;
        }
        SessionState.SetBool(StartupHandled, true);
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        // Если Unity восстановила несохранённые правки, оставляем их на экране.
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty) return;

        if (!Ready) Open();
        else if (EditorSceneManager.GetActiveScene().path != SceneFile(LevelCatalog.Menu))
            EditorSceneManager.OpenScene(SceneFile(LevelCatalog.Menu), OpenSceneMode.Single);
    }

    [MenuItem("Tower Defense/Open Game")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string folder in new[] {"Scenes","Materials","Prefabs/Enemies","Prefabs/Turrets",
            "Scripts/Turrets","Scripts/Building","Scripts/UI","Audio"})
            Directory.CreateDirectory("Assets/" + folder);
        AssetDatabase.Refresh();

        PlayerSettings.productName = "Pinewatch";
        for (int id=0; id<LevelCatalog.Scenes.Length; id++)
        {
            string file = SceneFile(LevelCatalog.Scenes[id]);
            if (File.Exists(file)) continue;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupView();
            BuildMap(id);
            var path = Group("Waypoints").gameObject.AddComponent<Waypoints>();
            var route = LevelCatalog.Routes[id];
            for (int i=0; i<route.Length; i++)
                Group($"Point_{i:00}",path.transform).localPosition = route[i];
            Gameplay(path,id);
            if (!EditorSceneManager.SaveScene(scene,file)) throw new IOException(file);
        }

        string menu = SceneFile(LevelCatalog.Menu);
        if (!File.Exists(menu))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = Group("Main Camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(14,26,41,255);
            cam.gameObject.AddComponent<AudioListener>();
            CreateUI().AddComponent<LevelMenu>();
            if (!EditorSceneManager.SaveScene(scene,menu)) throw new IOException(menu);
        }
        else EditorSceneManager.OpenScene(menu);
        EditorBuildSettings.scenes = System.Array.ConvertAll(Paths, file => new EditorBuildSettingsScene(file,true));
        AssetDatabase.SaveAssets();
        Debug.Log("Pinewatch — открой Game и нажми Play.");
    }

    [MenuItem("Tower Defense/Build Windows x64")]
    public static void BuildWindows()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Ready) Open();
        if (!Ready || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("Установи Windows Build Support (Mono) для этой версии Unity через Unity Hub.");
            return;
        }
        Directory.CreateDirectory("Builds/Windows");
        var report = BuildPipeline.BuildPlayer(Paths, "Builds/Windows/Pinewatch.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            Debug.Log("Готово. Папка игры — Builds/Windows");
        else Debug.LogError("Сборка не завершена. Проверь сообщения Console.");
    }

    static Transform Group(string name, Transform parent = null)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Material Paint(string name, string hex)
    {
        string file = "Assets/Materials/Mat_" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(file);
        if (existing) return existing;
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        var mat = new Material(Shader.Find("Standard")) { color = color };
        mat.SetFloat("_Glossiness", .2f);
        AssetDatabase.CreateAsset(mat, file);
        return mat;
    }

    static Transform Shape(string name, Transform parent, Vector3 pos, Vector3 scale,
        Material mat, PrimitiveType type = PrimitiveType.Cube, bool solid = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    static Enemy CreateEnemy(string id, string label, string color, float speed, int life, int coins, int damage)
    {
        string file = "Assets/Prefabs/Enemies/" + id + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(file);
        if (existing) return existing.GetComponent<Enemy>();
        Transform body = Shape(id,null,Vector3.zero,Vector3.one,Paint(id,color),PrimitiveType.Sphere,true);
        body.gameObject.tag = "Enemy";
        var dark = Paint("Slate","25344B");
        Shape("Visor",body,new Vector3(0,.15f,-.41f),new Vector3(.65f,.24f,.2f),dark,PrimitiveType.Sphere);
        foreach (int side in new[] {-1,1})
            Shape("Eye",body,new Vector3(side*.12f,.17f,-.495f),Vector3.one*.085f,
                Paint("Light","FFF4BC"),PrimitiveType.Sphere);
        if (damage > 1)
            Shape("Armor",body,Vector3.zero,new Vector3(1.12f,.09f,1.12f),dark,PrimitiveType.Cylinder);
        Transform hp = Group("Health",body);
        hp.localPosition = Vector3.up*.83f;
        hp.localRotation = Quaternion.Euler(53.13f,0,0);
        Shape("Track",hp,Vector3.zero,new Vector3(1,.13f,.03f),dark);
        Transform fill = Shape("Fill",hp,Vector3.back*.035f,new Vector3(.94f,.08f,.04f),Paint("Health","5DFFA0"));
        body.gameObject.AddComponent<Enemy>().Configure(label,speed,life,coins,damage,fill);
        return Save(body,file).GetComponent<Enemy>();
    }

    static GameObject Save(Transform root,string file)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject,file);
        Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    enum TowerType { Spark, Nova, Frost }

    static Turret Tower(TowerType type)
    {
        string id = type.ToString();
        bool area = type == TowerType.Nova;
        bool frost = type == TowerType.Frost;
        const string dir = "Assets/Prefabs/Turrets/";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(dir+id+".prefab");
        if (existing) return existing.GetComponent<Turret>();
        var metal = Paint("Slate","25344B");
        var trim = Paint(id, frost ? "639CFF" : area ? "FFA343" : "36E6DA");
        Transform shot = Shape(id+"Shot",null,Vector3.zero,Vector3.one*(area ? .35f:.22f),trim,frost ? PrimitiveType.Cube : PrimitiveType.Sphere);
        shot.gameObject.AddComponent<Bullet>();
        Bullet bullet = Save(shot,dir+id+"Shot.prefab").GetComponent<Bullet>();
        Transform root = Group(id);
        Shape("Stand",root,Vector3.up*.25f,new Vector3(1.02f,.25f,1.02f),metal,PrimitiveType.Cylinder);
        Shape("Band",root,Vector3.up*.48f,new Vector3(1.08f,.07f,1.08f),trim,PrimitiveType.Cylinder);
        Transform head = Group("Head",root);
        head.localPosition = Vector3.up*.92f;
        Shape("Housing",head,Vector3.zero,new Vector3(.91f,.8f,.9f),metal,area?PrimitiveType.Cube:PrimitiveType.Sphere);
        Shape("Cap",head,Vector3.up*.36f,new Vector3(.65f,.13f,.65f),trim,PrimitiveType.Cylinder);
        if (frost)
        {
            var ice = Paint("Ice","C3F7FF");
            Shape("Crystal",head,Vector3.up*.62f,Vector3.one*.46f,ice).localRotation =
                Quaternion.Euler(35,0,45);
            foreach (int side in new[]{-1,1})
                Shape("Fin",head,new Vector3(.35f*side,.23f,.16f),new Vector3(.16f,.74f,.25f),trim)
                    .localRotation = Quaternion.Euler(20,0,-side*24);
        }
        int barrels = frost ? 0 : area ? 1 : 2;
        for (int i=0;i<barrels;i++)
        {
            float x = area?0:(i==0?-.18f:.18f);
            float width = area ? .54f:.2f;
            Shape("Barrel"+i,head,new Vector3(x,0,.59f),new Vector3(width,.4f,width),metal,
                PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90,0,0);
            Shape("Tip"+i,head,new Vector3(x,0,.95f),new Vector3(width*1.12f,.09f,width*1.12f),trim,
                PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90,0,0);
        }
        Transform muzzle = Group("Muzzle",head);
        muzzle.localPosition = frost ? Vector3.up*.62f : Vector3.forward*1.06f;
        var turret = root.gameObject.AddComponent<Turret>();
        if (frost) turret.Configure("Иней",head,muzzle,bullet,90,8,3.6f,1.15f,1.65f,true);
        else if (area) turret.Configure("Нова",head,muzzle,bullet,110,36,3.8f,1.28f,2.1f);
        else turret.Configure("Искра",head,muzzle,bullet,70,12,3.45f,.34f,0);
        return Save(root,dir+id+".prefab").GetComponent<Turret>();
    }

    static WaveSpawner.Wave Round(Enemy type,int count,float gap,float hp)
    {
        return new WaveSpawner.Wave {enemyPrefab=type,enemyCount=count,spawnInterval=gap,healthMultiplier=hp};
    }

    static void Gameplay(Waypoints path,int level)
    {
        var game = Group("GameManager").gameObject.AddComponent<GameManager>();
        var spawner = Group("WaveSpawner").gameObject.AddComponent<WaveSpawner>();
        Enemy red = CreateEnemy("Scout","Разведчики","F45947",2,55,8,1);
        Enemy quick = CreateEnemy("Runner","Бегуны","FF9C24",3.3f,48,7,1);
        Enemy heavy = CreateEnemy("Heavy","Стражи","AB54CF",1.55f,190,14,2);
        Enemy boss = CreateEnemy("Boss","Титаны","C83365",1.28f,820,30,5);
        spawner.Configure(game,path,level==2 ? new[] {
            Round(red,9,.95f,1.1f), Round(quick,14,.55f,1.28f), Round(heavy,7,1.4f,1.12f),
            Round(red,21,.39f,2.7f), Round(quick,20,.43f,2.5f), Round(heavy,12,.95f,2.3f),
            Round(red,28,.32f,4.6f), Round(boss,4,3.2f,2), Round(quick,32,.32f,4.5f),
            Round(boss,6,3.6f,2.5f)
        } : new[] {
            Round(red,7,1.1f,1), Round(quick,11,.62f,1.25f), Round(heavy,6,1.6f,1),
            Round(red,18,.44f,2.6f), Round(quick,18,.43f,2.4f), Round(heavy,10,1.05f,2.15f),
            Round(red,26,.36f,4.2f), Round(boss,4,3.2f,1.8f)
        });
        var build = Group("BuildManager").gameObject.AddComponent<BuildManager>();
        var ring = Group("Range").gameObject.AddComponent<LineRenderer>();
        const string linePath = "Assets/Materials/Range.mat";
        var lineMat = AssetDatabase.LoadAssetAtPath<Material>(linePath);
        if (!lineMat)
        {
            lineMat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(lineMat,linePath);
        }
        ring.sharedMaterial = lineMat;
        ring.positionCount = 96;
        ring.loop = true;
        ring.useWorldSpace = true;
        ring.widthMultiplier = .055f;
        ring.startColor = ring.endColor = new Color(.3f,1,1,.95f);
        ring.enabled = false;
        build.Configure(game,spawner,new[]{Tower(TowerType.Spark),Tower(TowerType.Nova),Tower(TowerType.Frost)},ring);

        Transform sites = Group("Nodes");
        var edge = Paint("Edge","B9DDC7");
        var face = Paint("Face","435668");
        var plus = Paint("Plus","F0FFE9");
        int index=0;
        foreach (Vector2 p in LevelCatalog.Sites[level])
        {
            Transform pad = Group("Node_"+(++index),sites);
            pad.localPosition = new Vector3(p.x,.17f,p.y);
            Transform rim = Shape("Edge",pad,Vector3.down*.09f,new Vector3(1.52f,.08f,1.52f),edge,PrimitiveType.Cylinder);
            Shape("Plate",pad,Vector3.down*.03f,new Vector3(1.27f,.04f,1.27f),face,PrimitiveType.Cylinder);
            Shape("PlusX",pad,Vector3.up*.02f,new Vector3(.72f,.025f,.14f),plus);
            Shape("PlusZ",pad,Vector3.up*.023f,new Vector3(.14f,.026f,.72f),plus);
            BoxCollider hit = pad.gameObject.AddComponent<BoxCollider>();
            hit.center = Vector3.up*.52f;
            hit.size = new Vector3(1.42f,1.34f,1.42f);
            pad.gameObject.layer = 8;
            pad.gameObject.AddComponent<Node>().Configure(build,rim.GetComponent<Renderer>());
        }
        var raycaster = Camera.main.gameObject.AddComponent<PhysicsRaycaster>();
        raycaster.eventMask = 1 << 8;
        CreateUI().AddComponent<Hud>().Configure(game,spawner,build);
    }

    static GameObject CreateUI()
    {
        var events = Group("EventSystem").gameObject;
        events.AddComponent<EventSystem>().sendNavigationEvents = false;
        events.AddComponent<StandaloneInputModule>();
        var ui = new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        Canvas canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return ui;
    }
    static void SetupView()
    {
        var cam = Group("Main Camera").gameObject.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.gameObject.AddComponent<AudioListener>();
        cam.transform.SetPositionAndRotation(new Vector3(0,16,-12), Quaternion.Euler(53.13f,0,0));
        cam.orthographic = true;
        cam.orthographicSize = 7.6f;
        cam.gameObject.AddComponent<FitMap>();
        cam.farClipPlane = 100;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(31,49,68,255);
        var light = Group("Directional Light").gameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50,-30,0);
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .55f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.62f,.66f,.74f);
    }

    static void BuildMap(int level)
    {
        var Route = LevelCatalog.Routes[level];
        Transform map = Group("Map");
        var slate = Paint("Slate","25344B");
        var gold = Paint("Light","FFF4BC");
        Shape("Ground", map, new Vector3(0,-.5f,0), new Vector3(20,1,12),
            level==0 ? Paint("Ground","66AF77") : Paint("Mesa","BC6849"), PrimitiveType.Cube, true);
        Shape("Bedrock", map, new Vector3(0,-1,0), new Vector3(19.8f,.55f,11.8f),slate);
        Transform road = Group("Road",map);
        var sand = level==0 ? Paint("Road","DBB780") : Paint("Sand","FFCD84");
        // Горизонтальные участки включают углы, вертикальные заполняют промежутки.
        for (int i=1; i<Route.Length; i++)
        {
            Vector3 diff = Route[i] - Route[i-1];
            Vector3 center = (Route[i]+Route[i-1])*.5f;
            center.y = .025f;
            Vector3 size = diff.x != 0 ? new Vector3(Mathf.Abs(diff.x)+1.5f,.05f,1.5f)
                : new Vector3(1.5f,.05f,Mathf.Abs(diff.z)-1.5f);
            Shape($"Road_{i:00}",road,center,size,sand);
        }
        Transform decor = Group("Decor", map);
        for (int i=0; i<2; i++)
        {
            Vector3 p = Route[i==0 ? 0 : Route.Length-1];
            p.y = 0;
            var tint = i==0 ? Paint("Spawn","924DC7") : Paint("Base","329CFF");
            Shape(i==0 ? "SpawnPoint" : "PlayerBase",map,p+Vector3.up*.1f,
                new Vector3(1.7f,.1f,1.7f),tint,PrimitiveType.Cylinder);
            for (int s=-1; s<=1; s+=2)
            {
                Vector3 foot = p + Vector3.forward*(s*.76f);
                Shape("Pillar",decor,foot+Vector3.up*.72f,new Vector3(.55f,1.44f,.42f),slate);
                Shape("Beacon",decor,foot+Vector3.up*1.52f,new Vector3(.58f,.2f,.45f),tint);
                Shape("Lamp",decor,foot+Vector3.up*1.68f,Vector3.one*.22f,gold);
            }
            if (i==1)
                Shape("Core",decor,p+Vector3.up*.84f,Vector3.one*.76f,tint).localRotation =
                    Quaternion.Euler(35,45,45);
        }
        if (level == 2) return;
        if (level == 1)
        {
            var rock = Paint("Basalt","773D36");
            var cap = Paint("Ochre","E49151");
            foreach (Vector2 at in new[] {new Vector2(-9,-4.6f),new Vector2(-7.8f,-5),
                new Vector2(-8.6f,-.5f),new Vector2(-5.6f,4.9f),new Vector2(-.8f,4.9f),
                new Vector2(0,-5),new Vector2(1.3f,-4.6f),new Vector2(4.5f,4.9f),
                new Vector2(7.5f,4.3f),new Vector2(8.9f,3.8f),new Vector2(9,1.8f)})
            {
                float height = .85f + .38f*Mathf.Sin(at.x*3);
                var mesa = Group("Mesa",decor);
                mesa.localPosition = new Vector3(at.x,0,at.y);
                mesa.localRotation = Quaternion.Euler(0,at.x*8,0);
                Shape("Stone",mesa,Vector3.up*height*.5f,new Vector3(1,height,1),rock);
                Shape("Rim",mesa,Vector3.up*(height+.1f),new Vector3(1.15f,.2f,1.15f),cap);
            }
            return;
        }
        var leaves = Paint("Pine","227660");
        var tips = Paint("Mint","43A176");
        var bark = Paint("Bark","865744");
        foreach (Vector2 v in Landscape.Pines)
        {
            Transform tree = Group("Tree",decor);
            tree.localPosition = new Vector3(v.x,0,v.y);
            tree.localScale = Vector3.one*(.84f+.18f*Mathf.Sin(v.x*4));
            Shape("Trunk",tree,Vector3.up*.4f,new Vector3(.3f,.4f,.3f),bark,PrimitiveType.Cylinder);
            Shape("Crown",tree,Vector3.up*1.1f,Vector3.one*1.12f,leaves).Rotate(0,25,0);
            Shape("Top",tree,Vector3.up*1.8f,Vector3.one*.76f,tips).Rotate(0,25,0);
        }
    }
}
