using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Membangun seluruh scene Battlefield Mini 3D otomatis lewat menu:
/// Battlefield Mini 3D > 1. Bangun Scene Otomatis
/// Semua objek dibuat dari bentuk dasar Unity (cube, sphere, capsule) jadi ringan & tanpa aset luar.
/// </summary>
public static class BattlefieldSetup
{
    const string Root = "Assets/BattlefieldMini3D";
    const string GenDir = Root + "/Generated";
    const string SceneDir = Root + "/Scenes";
    const string ScenePath = SceneDir + "/BattlefieldMini3D.unity";

    const float TerrainSize = 200f;
    const float TerrainHeight = 40f;
    const int EnemyCount = 8;

    static Terrain terrain;
    // x = posisi X, y = posisi Z, z = radius
    static readonly List<Vector3> obstacles = new List<Vector3>();

    class Soldier
    {
        public GameObject model;
        public Transform leftLeg, rightLeg, upper, gun, muzzle;
        public GameObject flash;
    }

    // =====================================================================
    //  MENU
    // =====================================================================

    [MenuItem("Battlefield Mini 3D/0. Aktifkan Input Lama (Legacy Input)")]
    public static void FixInputMenu()
    {
        if (!EnsureLegacyInput(true))
        {
            EditorUtility.DisplayDialog("Battlefield Mini 3D", "Input sudah benar (Old / Both). Tidak perlu diubah.", "OK");
        }
    }

    [MenuItem("Battlefield Mini 3D/1. Bangun Scene Otomatis")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Battlefield Mini 3D", "Hentikan mode Play dulu, lalu jalankan lagi.", "OK");
            return;
        }

        if (TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("Battlefield Mini 3D",
                "TextMeshPro belum siap.\n\nBuka menu: Window > TextMeshPro > Import TMP Essential Resources, " +
                "klik Import, lalu jalankan menu ini lagi.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureLegacyInput(false);

        obstacles.Clear();
        CreateFolders();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        SetupLighting();

        Transform env = new GameObject("Environment").transform;
        BuildTerrain(env);
        BuildBuildings(env);
        BuildProps(env);
        SetStaticRecursive(env.gameObject);

        GameObject player = BuildPlayer();
        SetupCamera(player);
        BuildEnemies();
        GameManager gm = BuildGameManager(env, player);
        BuildUI(gm);

        AssetDatabase.SaveAssets();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Battlefield Mini 3D",
            "Scene berhasil dibuat!\n\nTekan tombol Play (segitiga) di atas editor untuk bermain.\n" +
            "Scene tersimpan di:\n" + ScenePath, "OK");
    }

    // =====================================================================
    //  INPUT SETTING
    // =====================================================================

    // Mengembalikan true jika ada perubahan yang dilakukan.
    static bool EnsureLegacyInput(bool silent)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return false;

        SerializedObject so = new SerializedObject(assets[0]);
        SerializedProperty p = so.FindProperty("activeInputHandler");
        if (p == null) return false;

        // 0 = Input Manager (Old), 1 = Input System (New), 2 = Both
        if (p.intValue != 1) return false;

        bool ok = silent || EditorUtility.DisplayDialog("Battlefield Mini 3D",
            "Project ini memakai 'Input System' baru, sedangkan game ini memakai Input lama.\n\n" +
            "Ubah ke 'Both' sekarang? (Editor akan meminta restart.)", "Ubah", "Lewati");
        if (!ok) return false;

        p.intValue = 2;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Battlefield Mini 3D",
            "Pengaturan input diubah ke 'Both'. Jika editor meminta restart, klik 'Yes'.\n" +
            "Setelah restart, jalankan menu bangun scene lagi bila perlu.", "OK");
        return true;
    }

    // =====================================================================
    //  FOLDER & BUILD SETTINGS
    // =====================================================================

    static void CreateFolders()
    {
        string data = Application.dataPath;
        Directory.CreateDirectory(Path.Combine(data, "BattlefieldMini3D/Generated/Materials"));
        Directory.CreateDirectory(Path.Combine(data, "BattlefieldMini3D/Scenes"));
        AssetDatabase.Refresh();
    }

    static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == ScenePath);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // =====================================================================
    //  MATERIAL
    // =====================================================================

    static Shader GetLitShader()
    {
        if (GraphicsSettings.currentRenderPipeline != null)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp != null) return urp;
        }
        return Shader.Find("Standard");
    }

    static Color Darken(Color c, float f)
    {
        return new Color(c.r * f, c.g * f, c.b * f, 1f);
    }

    static Material Mat(string name, Color color, float smoothness = 0.05f)
    {
        string path = GenDir + "/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(GetLitShader());
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static void SetStaticRecursive(GameObject root)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++) all[i].gameObject.isStatic = true;
    }

    // =====================================================================
    //  LIGHTING
    // =====================================================================

    static void SetupLighting()
    {
        GameObject sunGO = GameObject.Find("Directional Light");
        if (sunGO != null)
        {
            Light sun = sunGO.GetComponent<Light>();
            sunGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            if (sun != null)
            {
                sun.color = new Color(1f, 0.96f, 0.86f);
                sun.intensity = 1.1f;
                sun.shadows = LightShadows.Soft;
            }
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.004f;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.82f);
    }

    // =====================================================================
    //  TERRAIN
    // =====================================================================

    static float GroundY(float x, float z)
    {
        return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
    }

    static Texture2D MakeTexture(string name, Color a, Color b)
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                // Pola halus yang bisa disambung (tileable) + bintik acak
                float low = 0.5f
                    + 0.25f * Mathf.Sin(2f * Mathf.PI * (2f * u + v))
                    + 0.25f * Mathf.Sin(2f * Mathf.PI * (u - 3f * v + 0.3f));
                float n = Mathf.Clamp01(low * 0.5f + Random.value * 0.5f);
                tex.SetPixel(x, y, Color.Lerp(a, b, n));
            }
        }
        tex.Apply();

        string path = GenDir + "/" + name + ".png";
        File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer MakeLayer(string name, Color a, Color b)
    {
        Texture2D tex = MakeTexture(name + "Tex", a, b);
        string path = GenDir + "/" + name + ".terrainlayer";
        AssetDatabase.DeleteAsset(path);

        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = tex;
        layer.tileSize = new Vector2(6f, 6f);
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    static void BuildTerrain(Transform env)
    {
        const int res = 129;
        string dataPath = GenDir + "/TerrainData.asset";
        AssetDatabase.DeleteAsset(dataPath);

        TerrainData data = new TerrainData();
        AssetDatabase.CreateAsset(data, dataPath);
        data.heightmapResolution = res;
        data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);

        // Tinggi tanah: area tengah datar, makin ke tepi makin berbukit, tepi sangat tinggi (tembok alami)
        float[,] heights = new float[res, res];
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = x / (float)(res - 1);
                float nz = z / (float)(res - 1);
                float wx = (nx - 0.5f) * TerrainSize;
                float wz = (nz - 0.5f) * TerrainSize;
                float d = Mathf.Sqrt(wx * wx + wz * wz);

                float hillFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 70f, d));
                float noise = Mathf.PerlinNoise(nx * 4f + 13.7f, nz * 4f + 7.3f) * 0.6f
                            + Mathf.PerlinNoise(nx * 10f, nz * 10f) * 0.2f;
                float meters = noise * 9f * hillFactor;

                float edge = Mathf.Max(Mathf.Abs(nx - 0.5f), Mathf.Abs(nz - 0.5f)) * 2f;
                meters += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, edge)) * 30f;

                heights[z, x] = Mathf.Clamp01(meters / TerrainHeight);
            }
        }
        data.SetHeights(0, 0, heights);

        // Tekstur rumput & tanah
        TerrainLayer grass = MakeLayer("Grass", new Color(0.30f, 0.50f, 0.20f), new Color(0.17f, 0.34f, 0.11f));
        TerrainLayer dirt = MakeLayer("Dirt", new Color(0.47f, 0.35f, 0.22f), new Color(0.31f, 0.22f, 0.13f));
        data.terrainLayers = new TerrainLayer[] { grass, dirt };

        int ar = 128;
        data.alphamapResolution = ar;
        float[,,] alpha = new float[ar, ar, 2];
        for (int z = 0; z < ar; z++)
        {
            for (int x = 0; x < ar; x++)
            {
                float nx = x / (float)(ar - 1);
                float nz = z / (float)(ar - 1);
                float wx = (nx - 0.5f) * TerrainSize;
                float wz = (nz - 0.5f) * TerrainSize;
                float d = Mathf.Sqrt(wx * wx + wz * wz);

                float patch = Mathf.Clamp01((Mathf.PerlinNoise(nx * 12f, nz * 12f) - 0.45f) * 3f) * 0.6f;
                float center = 1f - Mathf.InverseLerp(14f, 32f, d); // tanah lebih banyak di medan perang tengah
                float dirtAmount = Mathf.Clamp01(Mathf.Max(patch, center * 0.85f));

                alpha[z, x, 0] = 1f - dirtAmount;
                alpha[z, x, 1] = dirtAmount;
            }
        }
        data.SetAlphamaps(0, 0, alpha);

        GameObject tgo = Terrain.CreateTerrainGameObject(data);
        tgo.name = "Terrain";
        tgo.transform.SetParent(env, false);
        tgo.transform.position = new Vector3(-TerrainSize / 2f, 0f, -TerrainSize / 2f);

        terrain = tgo.GetComponent<Terrain>();
        terrain.heightmapPixelError = 10f; // lebih ringan untuk laptop

        EditorUtility.SetDirty(data);
    }

    // =====================================================================
    //  BANGUNAN & PROPS
    // =====================================================================

    static bool Free(float x, float z, float r)
    {
        if (Mathf.Abs(x) > 92f || Mathf.Abs(z) > 92f) return false;
        float pr = r + 5f;
        if (x * x + z * z < pr * pr) return false; // area spawn pemain tetap kosong

        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            float dx = x - o.x;
            float dz = z - o.y;
            float rr = o.z + r;
            if (dx * dx + dz * dz < rr * rr) return false;
        }
        return true;
    }

    static void AddObstacle(float x, float z, float r)
    {
        obstacles.Add(new Vector3(x, z, r));
    }

    static void BuildBuildings(Transform env)
    {
        Material wall = Mat("BuildingWall", new Color(0.62f, 0.60f, 0.55f));
        Material roof = Mat("BuildingRoof", new Color(0.36f, 0.22f, 0.19f));

        CreateBuilding(env, "Barak_1", new Vector2(-16f, 14f), 9f, 7f, 20f, wall, roof);
        CreateBuilding(env, "Barak_2", new Vector2(18f, 10f), 8f, 8f, -30f, wall, roof);
        CreateBuilding(env, "Barak_3", new Vector2(4f, 32f), 10f, 6f, 0f, wall, roof);
        CreateBuilding(env, "Barak_4", new Vector2(-28f, -16f), 7f, 7f, 45f, wall, roof);
        CreateBuilding(env, "Barak_5", new Vector2(24f, -18f), 8f, 6f, 70f, wall, roof);
    }

    static void CreateBuilding(Transform env, string name, Vector2 pos, float w, float d, float rotY, Material wall, Material roof)
    {
        const float t = 0.4f;     // tebal dinding
        const float h = 3.2f;     // tinggi dinding
        const float doorW = 2.4f; // lebar pintu
        const float doorH = 2.4f; // tinggi pintu

        Transform b = new GameObject(name).transform;
        b.SetParent(env, false);
        b.position = new Vector3(pos.x, GroundY(pos.x, pos.y), pos.y);
        b.rotation = Quaternion.Euler(0f, rotY, 0f);

        Prim(PrimitiveType.Cube, "WallBack", b, new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, t), wall, true);
        Prim(PrimitiveType.Cube, "WallLeft", b, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(t, h, d), wall, true);
        Prim(PrimitiveType.Cube, "WallRight", b, new Vector3(w / 2f, h / 2f, 0f), new Vector3(t, h, d), wall, true);

        float seg = (w - doorW) / 2f;
        float segX = doorW / 2f + seg / 2f;
        Prim(PrimitiveType.Cube, "WallFrontL", b, new Vector3(-segX, h / 2f, d / 2f), new Vector3(seg, h, t), wall, true);
        Prim(PrimitiveType.Cube, "WallFrontR", b, new Vector3(segX, h / 2f, d / 2f), new Vector3(seg, h, t), wall, true);
        Prim(PrimitiveType.Cube, "Lintel", b, new Vector3(0f, doorH + (h - doorH) / 2f, d / 2f), new Vector3(doorW, h - doorH, t), wall, true);

        Prim(PrimitiveType.Cube, "Roof", b, new Vector3(0f, h + 0.15f, 0f), new Vector3(w + 0.6f, 0.3f, d + 0.6f), roof, true);

        AddObstacle(pos.x, pos.y, Mathf.Max(w, d) * 0.7f + 1.5f);
    }

    static void BuildProps(Transform env)
    {
        Random.InitState(2024);

        Material sand = Mat("Sandbag", new Color(0.62f, 0.55f, 0.38f));
        Material concrete = Mat("Concrete", new Color(0.55f, 0.55f, 0.56f));
        Material crate = Mat("Crate", new Color(0.50f, 0.35f, 0.18f));
        Material rock = Mat("Rock", new Color(0.40f, 0.40f, 0.42f));
        Material trunk = Mat("Trunk", new Color(0.35f, 0.22f, 0.12f));
        Material leaf1 = Mat("Leaf1", new Color(0.12f, 0.40f, 0.14f));
        Material leaf2 = Mat("Leaf2", new Color(0.18f, 0.50f, 0.18f));

        Transform cover = new GameObject("Cover").transform;
        cover.SetParent(env, false);
        Transform rocks = new GameObject("Rocks").transform;
        rocks.SetParent(env, false);
        Transform trees = new GameObject("Trees").transform;
        trees.SetParent(env, false);

        // ---- Tempat berlindung (karung pasir, beton, peti) ----
        int placed = 0;
        int tries = 0;
        while (placed < 18 && tries < 800)
        {
            tries++;
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(7f, 48f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            if (!Free(x, z, 3f)) continue;

            placed++;
            Transform c = new GameObject("CoverGroup_" + placed).transform;
            c.SetParent(cover, false);
            c.position = new Vector3(x, GroundY(x, z), z);
            c.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            int kind = placed % 3;
            if (kind == 0)
            {
                Prim(PrimitiveType.Cube, "Sandbags", c, new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1f, 0.8f), sand, true);
                Prim(PrimitiveType.Cube, "SandbagsTop", c, new Vector3(0f, 1.25f, 0f), new Vector3(2.4f, 0.5f, 0.7f), sand, true);
            }
            else if (kind == 1)
            {
                Prim(PrimitiveType.Cube, "Barrier", c, new Vector3(0f, 0.65f, 0f), new Vector3(3f, 1.3f, 0.6f), concrete, true);
            }
            else
            {
                Prim(PrimitiveType.Cube, "Crate1", c, new Vector3(0f, 0.65f, 0f), new Vector3(1.3f, 1.3f, 1.3f), crate, true);
                GameObject c2 = Prim(PrimitiveType.Cube, "Crate2", c, new Vector3(1.4f, 0.65f, 0.2f), new Vector3(1.3f, 1.3f, 1.3f), crate, true);
                c2.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                Prim(PrimitiveType.Cube, "Crate3", c, new Vector3(0.6f, 1.85f, 0.1f), new Vector3(1.1f, 1.1f, 1.1f), crate, true);
            }
            AddObstacle(x, z, 2.6f);
        }

        // ---- Batu ----
        placed = 0;
        tries = 0;
        while (placed < 28 && tries < 800)
        {
            tries++;
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(10f, 92f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            float s = Random.Range(1.2f, 3.2f);
            if (!Free(x, z, s * 0.8f)) continue;

            placed++;
            GameObject r = Prim(PrimitiveType.Sphere, "Rock_" + placed, rocks,
                new Vector3(x, GroundY(x, z) + s * 0.2f, z),
                new Vector3(s, s * 0.7f, s * 1.1f), rock, true);
            r.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            AddObstacle(x, z, s * 0.8f);
        }

        // ---- Pohon ----
        placed = 0;
        tries = 0;
        while (placed < 80 && tries < 1500)
        {
            tries++;
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(14f, 92f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            if (!Free(x, z, 1.5f)) continue;

            placed++;
            float height = Random.Range(3.5f, 5.5f);
            Transform tr = new GameObject("Tree_" + placed).transform;
            tr.SetParent(trees, false);
            tr.position = new Vector3(x, GroundY(x, z), z);

            Prim(PrimitiveType.Cylinder, "Trunk", tr, new Vector3(0f, height / 2f, 0f), new Vector3(0.45f, height / 2f, 0.45f), trunk, true);
            Prim(PrimitiveType.Sphere, "Leaves1", tr, new Vector3(0f, height + 0.6f, 0f), new Vector3(3f, 3.2f, 3f), leaf1, false);
            Prim(PrimitiveType.Sphere, "Leaves2", tr, new Vector3(0f, height + 2.2f, 0f), new Vector3(2.1f, 2.4f, 2.1f), leaf2, false);
            AddObstacle(x, z, 1.5f);
        }
    }

    // =====================================================================
    //  KARAKTER TENTARA (dari bentuk dasar)
    // =====================================================================

    static Soldier BuildSoldier(Transform parent, string prefix, Color uniform, Color helmet)
    {
        Material mUni = Mat(prefix + "_Uniform", uniform);
        Material mPants = Mat(prefix + "_Pants", Darken(uniform, 0.7f));
        Material mHel = Mat(prefix + "_Helmet", helmet);
        Material mSkin = Mat("Skin", new Color(0.87f, 0.70f, 0.55f));
        Material mGun = Mat("GunMetal", new Color(0.12f, 0.12f, 0.13f));
        Material mFlash = Mat("MuzzleFlash", new Color(1f, 0.85f, 0.3f));

        Soldier s = new Soldier();
        GameObject model = new GameObject("Model");
        model.transform.SetParent(parent, false);
        s.model = model;
        Transform m = model.transform;

        // Kaki (pivot di pinggul supaya bisa diayun)
        s.leftLeg = MakeLeg(m, "LeftLeg", -0.15f, mPants);
        s.rightLeg = MakeLeg(m, "RightLeg", 0.15f, mPants);

        // Badan atas
        Transform upper = new GameObject("Upper").transform;
        upper.SetParent(m, false);
        s.upper = upper;

        Prim(PrimitiveType.Cube, "Torso", upper, new Vector3(0f, 1.25f, 0f), new Vector3(0.6f, 0.7f, 0.35f), mUni, false);
        Prim(PrimitiveType.Sphere, "Head", upper, new Vector3(0f, 1.72f, 0f), new Vector3(0.28f, 0.3f, 0.28f), mSkin, false);
        Prim(PrimitiveType.Sphere, "Helmet", upper, new Vector3(0f, 1.80f, 0f), new Vector3(0.34f, 0.24f, 0.34f), mHel, false);

        GameObject armR = Prim(PrimitiveType.Cube, "ArmRight", upper, new Vector3(0.38f, 1.28f, 0.18f), new Vector3(0.14f, 0.55f, 0.14f), mUni, false);
        armR.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);
        GameObject armL = Prim(PrimitiveType.Cube, "ArmLeft", upper, new Vector3(-0.30f, 1.28f, 0.28f), new Vector3(0.14f, 0.55f, 0.14f), mUni, false);
        armL.transform.localRotation = Quaternion.Euler(80f, 20f, 0f);

        // Senjata
        Transform gun = new GameObject("Gun").transform;
        gun.SetParent(upper, false);
        gun.localPosition = new Vector3(0.18f, 1.27f, 0.3f);
        s.gun = gun;
        Prim(PrimitiveType.Cube, "Body", gun, new Vector3(0f, 0f, 0.15f), new Vector3(0.07f, 0.12f, 0.7f), mGun, false);
        Prim(PrimitiveType.Cube, "Grip", gun, new Vector3(0f, -0.12f, 0f), new Vector3(0.06f, 0.16f, 0.08f), mGun, false);
        Prim(PrimitiveType.Cube, "Stock", gun, new Vector3(0f, -0.02f, -0.28f), new Vector3(0.06f, 0.10f, 0.25f), mHel, false);

        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(gun, false);
        muzzle.localPosition = new Vector3(0f, 0f, 0.55f);
        s.muzzle = muzzle;

        GameObject flash = new GameObject("Flash");
        flash.transform.SetParent(muzzle, false);
        Prim(PrimitiveType.Sphere, "FlashMesh", flash.transform, Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), mFlash, false);
        Light l = flash.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.8f, 0.4f);
        l.range = 6f;
        l.intensity = 2.5f;
        l.shadows = LightShadows.None;
        s.flash = flash;

        return s;
    }

    static Transform MakeLeg(Transform parent, string name, float x, Material mat)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(x, 0.9f, 0f);
        Prim(PrimitiveType.Cube, "Mesh", pivot, new Vector3(0f, -0.45f, 0f), new Vector3(0.22f, 0.9f, 0.25f), mat, false);
        return pivot;
    }

    // =====================================================================
    //  PLAYER, KAMERA, MUSUH
    // =====================================================================

    static GameObject BuildPlayer()
    {
        GameObject p = new GameObject("Player");
        p.tag = "Player";
        p.transform.position = new Vector3(0f, 0.1f, 0f);

        CharacterController cc = p.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.4f;
        cc.slopeLimit = 50f;

        Health hp = p.AddComponent<Health>();
        hp.maxHealth = 100f;

        Soldier s = BuildSoldier(p.transform, "Player", new Color(0.25f, 0.38f, 0.20f), new Color(0.15f, 0.25f, 0.12f));

        SoldierAnimator anim = s.model.AddComponent<SoldierAnimator>();
        anim.leftLeg = s.leftLeg;
        anim.rightLeg = s.rightLeg;
        anim.upper = s.upper;

        Weapon w = p.AddComponent<Weapon>();
        w.muzzle = s.muzzle;
        w.gunModel = s.gun;
        w.muzzleFlash = s.flash;

        p.AddComponent<PlayerController>();
        return p;
    }

    static void SetupCamera(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            cam = camGO.GetComponent<Camera>();
        }
        cam.farClipPlane = 300f;

        ThirdPersonCamera rig = cam.gameObject.AddComponent<ThirdPersonCamera>();
        rig.target = player.transform;

        player.GetComponent<PlayerController>().cameraRig = rig;
        player.GetComponent<Weapon>().cam = cam;
    }

    static void BuildEnemies()
    {
        Transform parent = new GameObject("Enemies").transform;

        for (int i = 0; i < EnemyCount; i++)
        {
            float x = 0f, z = 0f;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float ang = (i / (float)EnemyCount * 360f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                float rad = Random.Range(32f, 62f);
                x = Mathf.Cos(ang) * rad;
                z = Mathf.Sin(ang) * rad;
                if (Free(x, z, 2.5f)) break;
            }
            AddObstacle(x, z, 2.5f);

            GameObject e = new GameObject("Enemy_" + (i + 1));
            e.transform.SetParent(parent, false);
            e.transform.position = new Vector3(x, GroundY(x, z), z);
            e.transform.rotation = Quaternion.LookRotation(new Vector3(-x, 0f, -z));

            CapsuleCollider col = e.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.4f;
            col.height = 1.8f;

            Health hp = e.AddComponent<Health>();
            hp.maxHealth = 75f;

            UnityEngine.AI.NavMeshAgent agent = e.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.speed = 3.5f;
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.5f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            Soldier s = BuildSoldier(e.transform, "Enemy", new Color(0.55f, 0.20f, 0.15f), new Color(0.22f, 0.12f, 0.10f));

            SoldierAnimator anim = s.model.AddComponent<SoldierAnimator>();
            anim.leftLeg = s.leftLeg;
            anim.rightLeg = s.rightLeg;
            anim.upper = s.upper;

            EnemyAI ai = e.AddComponent<EnemyAI>();
            ai.muzzle = s.muzzle;
        }
    }

    static GameManager BuildGameManager(Transform env, GameObject player)
    {
        GameObject go = new GameObject("GameManager");
        GameManager gm = go.AddComponent<GameManager>();
        gm.playerHealth = player.GetComponent<Health>();
        gm.playerWeapon = player.GetComponent<Weapon>();

        NavMeshBaker baker = go.AddComponent<NavMeshBaker>();
        baker.environmentRoot = env;
        return gm;
    }

    // =====================================================================
    //  UI (Unity UI + TextMeshPro)
    // =====================================================================

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static GameObject UIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        GameObject go = UIObject(name, parent);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static GameObject MakePanel(Transform parent, string name, Color color)
    {
        Image img = MakeImage(parent, name, color);
        Stretch(img.rectTransform);
        img.raycastTarget = color.a > 0.01f; // panel gelap menahan klik ke belakang
        return img.gameObject;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, int size, TextAlignmentOptions align, Color color)
    {
        GameObject go = UIObject(name, parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize)
    {
        Image img = MakeImage(parent, name, color);
        img.raycastTarget = true;
        Anchor(img.rectTransform, anchor, anchor, pos, size);

        Button btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = MakeText(img.transform, "Label", label, fontSize, TextAlignmentOptions.Center, Color.white);
        Stretch(txt.rectTransform);
        return btn;
    }

    static void BuildUI(GameManager gm)
    {
        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Transform root = canvasGO.transform;
        Color white = Color.white;

        // ---------------- HUD ----------------
        GameObject hud = MakePanel(root, "HUD", new Color(0f, 0f, 0f, 0f));
        gm.hudPanel = hud;

        // Bar HP
        Image hpBg = MakeImage(hud.transform, "HPBar", new Color(0f, 0f, 0f, 0.55f));
        Anchor(hpBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(420f, 38f));
        Image fill = MakeImage(hpBg.transform, "Fill", new Color(0.25f, 0.8f, 0.25f));
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = new Vector2(4f, 4f);
        fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
        gm.hpFill = fill.rectTransform;

        TextMeshProUGUI hpText = MakeText(hpBg.transform, "HPText", "HP  100 / 100", 26, TextAlignmentOptions.Center, white);
        Stretch(hpText.rectTransform);
        gm.hpText = hpText;

        // Amunisi
        TextMeshProUGUI ammo = MakeText(hud.transform, "AmmoText", "30 / 210", 56, TextAlignmentOptions.Right, white);
        Anchor(ammo.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(420f, 80f));
        gm.ammoText = ammo;

        // Jumlah musuh
        TextMeshProUGUI enemy = MakeText(hud.transform, "EnemyText", "Musuh tersisa: 8 / 8", 40, TextAlignmentOptions.Left, white);
        Anchor(enemy.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(700f, 60f));
        gm.enemyText = enemy;

        // Misi
        TextMeshProUGUI mission = MakeText(hud.transform, "MissionText", "MISI: Kalahkan seluruh pasukan musuh!", 32, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.4f));
        Anchor(mission.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 50f));
        gm.missionText = mission;

        // Petunjuk kontrol
        TextMeshProUGUI hint = MakeText(hud.transform, "Hint",
            "WASD: Gerak  |  SHIFT: Lari  |  SPASI: Lompat  |  KLIK KIRI: Tembak  |  R: Reload  |  ESC: Pause  |  Tahan ALT: Mouse",
            22, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.75f));
        Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(1500f, 34f));

        // Tombol Pause
        gm.pauseButton = MakeButton(hud.transform, "PauseButton", "PAUSE", new Vector2(1f, 1f),
            new Vector2(-30f, -30f), new Vector2(180f, 56f), new Color(0.15f, 0.15f, 0.2f, 0.85f), 28);
        gm.pauseButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        // Crosshair
        Image ch1 = MakeImage(hud.transform, "CrosshairH", new Color(1f, 1f, 1f, 0.9f));
        Anchor(ch1.rectTransform, Center, Center, Vector2.zero, new Vector2(24f, 3f));
        Image ch2 = MakeImage(hud.transform, "CrosshairV", new Color(1f, 1f, 1f, 0.9f));
        Anchor(ch2.rectTransform, Center, Center, Vector2.zero, new Vector2(3f, 24f));

        // Efek layar merah saat terkena tembakan
        Image flash = MakeImage(hud.transform, "DamageFlash", new Color(0.8f, 0f, 0f, 0f));
        Stretch(flash.rectTransform);
        gm.damageFlash = flash;

        // ---------------- PAUSE ----------------
        GameObject pause = MakePanel(root, "PausePanel", new Color(0f, 0f, 0f, 0.65f));
        gm.pausePanel = pause;
        TextMeshProUGUI pTitle = MakeText(pause.transform, "Title", "PAUSE", 100, TextAlignmentOptions.Center, white);
        Anchor(pTitle.rectTransform, Center, Center, new Vector2(0f, 200f), new Vector2(900f, 140f));
        gm.resumeButton = MakeButton(pause.transform, "ResumeButton", "LANJUTKAN", Center, new Vector2(0f, 40f), new Vector2(380f, 90f), new Color(0.2f, 0.55f, 0.25f), 38);
        gm.pauseRestartButton = MakeButton(pause.transform, "RestartButton", "RESTART", Center, new Vector2(0f, -80f), new Vector2(380f, 90f), new Color(0.6f, 0.4f, 0.1f), 38);

        // ---------------- GAME OVER ----------------
        GameObject over = MakePanel(root, "GameOverPanel", new Color(0.35f, 0f, 0f, 0.75f));
        gm.gameOverPanel = over;
        TextMeshProUGUI oTitle = MakeText(over.transform, "Title", "GAME OVER", 120, TextAlignmentOptions.Center, new Color(1f, 0.3f, 0.3f));
        Anchor(oTitle.rectTransform, Center, Center, new Vector2(0f, 180f), new Vector2(1200f, 160f));
        TextMeshProUGUI oSub = MakeText(over.transform, "Sub", "Kamu gugur di medan perang.", 36, TextAlignmentOptions.Center, white);
        Anchor(oSub.rectTransform, Center, Center, new Vector2(0f, 70f), new Vector2(1000f, 60f));
        gm.gameOverRestartButton = MakeButton(over.transform, "RestartButton", "RESTART", Center, new Vector2(0f, -60f), new Vector2(380f, 90f), new Color(0.6f, 0.4f, 0.1f), 38);

        // ---------------- VICTORY ----------------
        GameObject win = MakePanel(root, "VictoryPanel", new Color(0f, 0.25f, 0.05f, 0.75f));
        gm.victoryPanel = win;
        TextMeshProUGUI wTitle = MakeText(win.transform, "Title", "VICTORY!", 130, TextAlignmentOptions.Center, new Color(0.5f, 1f, 0.5f));
        Anchor(wTitle.rectTransform, Center, Center, new Vector2(0f, 180f), new Vector2(1200f, 170f));
        TextMeshProUGUI wSub = MakeText(win.transform, "Sub", "Misi selesai! Semua musuh berhasil dikalahkan.", 36, TextAlignmentOptions.Center, white);
        Anchor(wSub.rectTransform, Center, Center, new Vector2(0f, 70f), new Vector2(1200f, 60f));
        gm.victoryRestartButton = MakeButton(win.transform, "RestartButton", "MAIN LAGI", Center, new Vector2(0f, -60f), new Vector2(380f, 90f), new Color(0.2f, 0.55f, 0.25f), 38);

        // ---------------- MENU UTAMA (paling atas) ----------------
        GameObject menu = MakePanel(root, "MainMenuPanel", new Color(0.04f, 0.07f, 0.12f, 0.80f));
        gm.mainMenuPanel = menu;
        TextMeshProUGUI mTitle = MakeText(menu.transform, "Title", "BATTLEFIELD MINI 3D", 110, TextAlignmentOptions.Center, white);
        Anchor(mTitle.rectTransform, Center, Center, new Vector2(0f, 260f), new Vector2(1600f, 150f));
        TextMeshProUGUI mSub = MakeText(menu.transform, "Sub", "Third Person Shooter  -  Kalahkan semua pasukan musuh!", 36, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.4f));
        Anchor(mSub.rectTransform, Center, Center, new Vector2(0f, 160f), new Vector2(1400f, 60f));
        gm.playButton = MakeButton(menu.transform, "PlayButton", "PLAY", Center, new Vector2(0f, 20f), new Vector2(380f, 100f), new Color(0.2f, 0.55f, 0.25f), 46);
        gm.quitButton = MakeButton(menu.transform, "QuitButton", "KELUAR", Center, new Vector2(0f, -110f), new Vector2(380f, 90f), new Color(0.5f, 0.15f, 0.15f), 38);
        TextMeshProUGUI controls = MakeText(menu.transform, "Controls",
            "WASD: Gerak   |   SHIFT: Lari   |   SPASI: Lompat\nKLIK KIRI: Tembak   |   R: Reload   |   ESC: Pause   |   Tahan ALT: Pakai Mouse",
            28, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.85f));
        Anchor(controls.rectTransform, Center, Center, new Vector2(0f, -280f), new Vector2(1600f, 110f));
    }
}
