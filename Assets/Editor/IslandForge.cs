using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Unealta de editor: genereaza insula completa 3000x3000 dintr-un click.
// Meniu: AfterTheDragon -> Genereaza Insula (3000x3000)
public class IslandForge
{
    // ----- dimensiuni si niveluri -----
    const int Res = 1025;            // rezolutia heightmap
    const float SizeXZ = 3000f;      // latura terenului (m)
    const float SizeY = 600f;        // inaltimea maxima (m)
    const float SeaY = 90f;          // nivelul marii (m)
    static Vector2 C = new Vector2(1500f, 1500f);   // centrul insulei
    static Vector2 M = new Vector2(1500f, 2060f);   // inima muntelui (nord)

    [MenuItem("AfterTheDragon/🏝️ Genereaza Insula (3000x3000)")]
    public static void Generate()
    {
        try
        {
            EditorUtility.DisplayProgressBar("IslandForge", "Creez datele terenului...", 0.05f);

            // 1. TerrainData NOU (vechiul asset ramane pe disc, ca plasa de siguranta)
            TerrainData td = new TerrainData();
            td.heightmapResolution = Res;
            td.alphamapResolution = 1024;
            td.size = new Vector3(SizeXZ, SizeY, SizeXZ);

            AssetDatabase.DeleteAsset("Assets/IslandTerrainData.asset");
            AssetDatabase.CreateAsset(td, "Assets/IslandTerrainData.asset");

            // 2. Inaltimile
            EditorUtility.DisplayProgressBar("IslandForge", "Sculptez insula si muntele...", 0.2f);
            float[,] h = BuildHeights();
            td.SetHeights(0, 0, h);

            // 3. Terenul din scena (refolosim obiectul daca exista)
            Terrain terrain = Object.FindFirstObjectByType<Terrain>();
            GameObject tgo;
            if (terrain != null) { tgo = terrain.gameObject; }
            else { tgo = Terrain.CreateTerrainGameObject(td); terrain = tgo.GetComponent<Terrain>(); }
            tgo.name = "WorldTerrain";
            tgo.transform.position = Vector3.zero;
            terrain.terrainData = td;
            TerrainCollider tc = tgo.GetComponent<TerrainCollider>();
            if (tc != null) { tc.terrainData = td; }

            // 4. Straturile de textura + pictura automata
            EditorUtility.DisplayProgressBar("IslandForge", "Pictez terenul...", 0.45f);
            ApplyLayers(td);
            ApplySplat(td);

            // 5. Apele + cascada + volumele
            EditorUtility.DisplayProgressBar("IslandForge", "Asez apele si cascada...", 0.7f);
            SetupWater();

            // 6. Configurarea generatoarelor de vegetatie + spawner
            EditorUtility.DisplayProgressBar("IslandForge", "Configurez generatoarele...", 0.85f);
            SetupGenerators(terrain);

            EditorSceneManager.MarkAllScenesDirty();
            AssetDatabase.SaveAssets();
            Debug.Log("🏝️ IslandForge: insula 3000x3000 generata! Apasa Play si nu uita Ctrl+S.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // ================= MODUL AI: heightmap generat de imagine =================
    [MenuItem("AfterTheDragon/🗺️ Genereaza Insula din Heightmap (AI)")]
    public static void GenerateFromImage()
    {
        try
        {
            EditorUtility.DisplayProgressBar("IslandForge AI", "Citesc heightmap-ul...", 0.05f);
            float[,] worldH = LoadImageHeights();
            if (worldH == null) { return; }

            EditorUtility.DisplayProgressBar("IslandForge AI", "Sap raul si cascada pe drumul natural...", 0.25f);
            Vector2 pondPos; float pondSurfaceY; Vector2 lipPos; float lipY; float fallH;
            CarveWaterPath(worldH, out pondPos, out pondSurfaceY, out lipPos, out lipY, out fallH);

            EditorUtility.DisplayProgressBar("IslandForge AI", "Construiesc terenul...", 0.45f);
            TerrainData td = new TerrainData();
            td.heightmapResolution = Res;
            td.alphamapResolution = 1024;
            td.size = new Vector3(SizeXZ, SizeY, SizeXZ);
            AssetDatabase.DeleteAsset("Assets/IslandTerrainData.asset");
            AssetDatabase.CreateAsset(td, "Assets/IslandTerrainData.asset");

            float[,] norm = new float[Res, Res];
            for (int zi = 0; zi < Res; zi++)
                for (int xi = 0; xi < Res; xi++)
                    norm[zi, xi] = Mathf.Clamp01(worldH[zi, xi] / SizeY);
            td.SetHeights(0, 0, norm);

            Terrain terrain = Object.FindFirstObjectByType<Terrain>();
            GameObject tgo;
            if (terrain != null) { tgo = terrain.gameObject; }
            else { tgo = Terrain.CreateTerrainGameObject(td); terrain = tgo.GetComponent<Terrain>(); }
            tgo.name = "WorldTerrain";
            tgo.transform.position = Vector3.zero;
            terrain.terrainData = td;
            TerrainCollider tc = tgo.GetComponent<TerrainCollider>();
            if (tc != null) { tc.terrainData = td; }

            EditorUtility.DisplayProgressBar("IslandForge AI", "Pictez terenul...", 0.65f);
            ApplyLayers(td);
            ApplySplat(td);

            EditorUtility.DisplayProgressBar("IslandForge AI", "Asez apele si cascada...", 0.8f);
            SetupWaterAt(pondPos, pondSurfaceY, lipPos, lipY, fallH);

            EditorUtility.DisplayProgressBar("IslandForge AI", "Configurez generatoarele...", 0.9f);
            SetupGenerators(terrain);

            EditorSceneManager.MarkAllScenesDirty();
            AssetDatabase.SaveAssets();
            Debug.Log("🗺️ IslandForge AI: insula din heightmap generata! Cascada la " + lipPos + ", cadere " + fallH.ToString("F0") + "m. Ctrl+S!");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static float[,] LoadImageHeights()
    {
        string path = "Assets/5.Images/T_IslandHeightmap.png";
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            EditorUtility.DisplayDialog("IslandForge", "Nu gasesc " + path, "OK");
            return null;
        }
        if (!ti.isReadable || ti.textureCompression != TextureImporterCompression.Uncompressed)
        {
            ti.isReadable = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        float[,] h = new float[Res, Res];
        for (int zi = 0; zi < Res; zi++)
        {
            for (int xi = 0; xi < Res; xi++)
            {
                float u = xi / (float)(Res - 1);
                float v = zi / (float)(Res - 1);
                float g = tex.GetPixelBilinear(u, v).grayscale;
                // negru=fund de mare(70m), alb=varf(~420m); curba tine campiile joase
                h[zi, xi] = 70f + Mathf.Pow(g, 2.2f) * 350f;
            }
        }

        // o trecere de netezire (AI-ul lasa zgomot fin)
        float[,] s = new float[Res, Res];
        for (int zi = 1; zi < Res - 1; zi++)
            for (int xi = 1; xi < Res - 1; xi++)
                s[zi, xi] = (h[zi, xi] * 4f + h[zi - 1, xi] + h[zi + 1, xi] + h[zi, xi - 1] + h[zi, xi + 1]) / 8f;
        for (int i = 0; i < Res; i++) { s[0, i] = h[0, i]; s[Res - 1, i] = h[Res - 1, i]; s[i, 0] = h[i, 0]; s[i, Res - 1] = h[i, Res - 1]; }
        return s;
    }

    // Sapa iezer la varf + coboara pe panta naturala pana la mare; gaseste buza cascadei
    static void CarveWaterPath(float[,] h, out Vector2 pondPos, out float pondSurfaceY, out Vector2 lipPos, out float lipY, out float fallH)
    {
        float px2m = SizeXZ / (Res - 1);

        // 1. varful insulei
        int pz = 0, px = 0; float peak = 0f;
        for (int zi = 0; zi < Res; zi++)
            for (int xi = 0; xi < Res; xi++)
                if (h[zi, xi] > peak) { peak = h[zi, xi]; pz = zi; px = xi; }

        // 2. iezerul: crater plat sub varf
        int pondR = 8;
        float pondFloor = peak - 12f;
        for (int dz = -pondR; dz <= pondR; dz++)
            for (int dx = -pondR; dx <= pondR; dx++)
            {
                int zi = pz + dz, xi = px + dx;
                if (zi < 0 || xi < 0 || zi >= Res || xi >= Res) continue;
                float d = Mathf.Sqrt(dz * dz + dx * dx);
                if (d < pondR) h[zi, xi] = Mathf.Min(h[zi, xi], pondFloor + (d / pondR) * 4f);
            }
        pondPos = new Vector2(px * px2m, pz * px2m);
        pondSurfaceY = pondFloor + 3f;

        // 3. coborarea: pas cu pas spre vecinul cel mai jos, sapand albia
        int cz = pz, cx = px;
        float bed = pondFloor - 1f;
        float bestDrop = 0f; int lipZ = pz, lipX = px; float lipBed = bed; float afterDropBed = bed;
        int guard = 0;

        while (h[cz, cx] > 86f && guard++ < 4000)
        {
            // vecinul cel mai jos (raza 2px)
            int bz = cz, bx = cx; float bh = float.MaxValue;
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (dz == 0 && dx == 0) continue;
                    int zi = cz + dz, xi = cx + dx;
                    if (zi < 1 || xi < 1 || zi >= Res - 1 || xi >= Res - 1) continue;
                    if (h[zi, xi] < bh) { bh = h[zi, xi]; bz = zi; bx = xi; }
                }
            if (bh >= h[cz, cx]) break; // fundatura (nu ar trebui pe insula)

            float newBed = Mathf.Min(bh - 3f, bed - 0.1f);
            float drop = bed - newBed;
            if (drop > bestDrop) { bestDrop = drop; lipZ = cz; lipX = cx; lipBed = bed; afterDropBed = newBed; }
            bed = newBed;

            // sapa albia in jurul punctului
            int r = 5;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int zi = bz + dz, xi = bx + dx;
                    if (zi < 0 || xi < 0 || zi >= Res || xi >= Res) continue;
                    float d = Mathf.Sqrt(dz * dz + dx * dx);
                    if (d < r)
                    {
                        float blend = Mathf.Pow(1f - d / r, 0.5f);
                        h[zi, xi] = Mathf.Min(h[zi, xi], Mathf.Lerp(h[zi, xi], bed, blend));
                    }
                }

            cz = bz; cx = bx;
        }

        // 4. caldarea la baza celei mai mari caderi
        lipPos = new Vector2(lipX * px2m, lipZ * px2m);
        lipY = lipBed;
        fallH = Mathf.Clamp(lipBed - Mathf.Max(afterDropBed, SeaY), 15f, 250f);

        int bowlZ = Mathf.Clamp(lipZ - 4, 1, Res - 2), bowlX = lipX;
        int br = 12;
        for (int dz = -br; dz <= br; dz++)
            for (int dx = -br; dx <= br; dx++)
            {
                int zi = bowlZ + dz, xi = bowlX + dx;
                if (zi < 0 || xi < 0 || zi >= Res || xi >= Res) continue;
                float d = Mathf.Sqrt(dz * dz + dx * dx);
                if (d < br) h[zi, xi] = Mathf.Min(h[zi, xi], (lipBed - fallH) - 4f + (d / br) * 6f);
            }
    }

    // Apele asezate la pozitii DETECTATE (folosit de modul AI)
    static void SetupWaterAt(Vector2 pondPos, float pondSurfaceY, Vector2 lipPos, float lipY, float fallH)
    {
        Material waterMat = FindMaterial("Stylize Water");

        GameObject ocean = GameObject.Find("Ocean");
        if (ocean != null)
        {
            ocean.transform.position = new Vector3(1500f, SeaY, 1500f);
            OceanWaves ow = ocean.GetComponent<OceanWaves>();
            if (ow != null) { ow.size = 3400f; EditorUtility.SetDirty(ow); }
        }

        GameObject vol = GameObject.Find("WaterVolume_Ocean");
        if (vol == null) { vol = new GameObject("WaterVolume_Ocean"); vol.AddComponent<BoxCollider>(); }
        vol.layer = LayerMask.NameToLayer("Water");
        BoxCollider bc = vol.GetComponent<BoxCollider>();
        bc.isTrigger = true;
        vol.transform.position = new Vector3(1500f, 72f, 1500f);
        bc.center = Vector3.zero;
        bc.size = new Vector3(3400f, 40f, 3400f);

        GameObject pond = GameObject.Find("Iezer_Apa");
        if (pond == null)
        {
            pond = GameObject.CreatePrimitive(PrimitiveType.Plane);
            pond.name = "Iezer_Apa";
            Object.DestroyImmediate(pond.GetComponent<Collider>());
        }
        pond.transform.position = new Vector3(pondPos.x, pondSurfaceY, pondPos.y);
        pond.transform.localScale = new Vector3(6f, 1f, 6f);
        if (waterMat != null) { pond.GetComponent<MeshRenderer>().sharedMaterial = waterMat; }

        GameObject pondVol = GameObject.Find("WaterVolume_Iezer");
        if (pondVol == null) { pondVol = new GameObject("WaterVolume_Iezer"); pondVol.AddComponent<BoxCollider>(); }
        pondVol.layer = LayerMask.NameToLayer("Water");
        BoxCollider pbc = pondVol.GetComponent<BoxCollider>();
        pbc.isTrigger = true;
        pondVol.transform.position = new Vector3(pondPos.x, pondSurfaceY - 4f, pondPos.y);
        pbc.size = new Vector3(70f, 12f, 70f);

        GameObject casc = GameObject.Find("Cascada");
        if (casc != null)
        {
            casc.transform.position = new Vector3(lipPos.x, lipY + 1f, lipPos.y);
            Waterfall wf = casc.GetComponent<Waterfall>();
            if (wf != null) { wf.width = 18f; wf.fallHeight = fallH; EditorUtility.SetDirty(wf); }
        }

        GameObject curtain = GameObject.Find("Falling Water");
        if (curtain != null)
        {
            curtain.transform.position = new Vector3(lipPos.x, lipY - fallH * 0.5f, lipPos.y - 8f);
            curtain.transform.localScale = new Vector3(20f, fallH + 6f, 2f);
        }

        DeactivateIfExists("Water");
        DeactivateIfExists("Water (1)");
    }

    // ================= INALTIMI =================
    static float[,] BuildHeights()
    {
        float[,] h = new float[Res, Res];
        float px2m = SizeXZ / (Res - 1);

        for (int zi = 0; zi < Res; zi++)
        {
            for (int xi = 0; xi < Res; xi++)
            {
                float x = xi * px2m;
                float z = zi * px2m;

                float world = HeightAt(x, z);
                h[zi, xi] = Mathf.Clamp01(world / SizeY);
            }
        }
        return h;
    }

    static float HeightAt(float x, float z)
    {
        // --- masca insulei: coasta neregulata cu Perlin pe unghi ---
        Vector2 p = new Vector2(x, z);
        float d = Vector2.Distance(p, C);
        float ang = Mathf.Atan2(z - C.y, x - C.x);
        float coastNoise = Mathf.PerlinNoise(Mathf.Cos(ang) * 1.7f + 10f, Mathf.Sin(ang) * 1.7f + 10f);
        float coastR = 1050f + 220f * (coastNoise - 0.5f) * 2f;
        float land = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(coastR + 140f, coastR - 170f, d));

        // --- fundul marii ---
        float seaFloor = 70f + Fractal(x, z, 0.002f, 2) * 6f;

        // --- campia insulei, usor ondulata ---
        float plains = 102f + (Fractal(x, z, 0.004f, 3) - 0.5f) * 10f;

        // --- muntele din nord (ridged noise) ---
        float dm = Vector2.Distance(p, M);
        float mm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(620f, 150f, dm));
        float ridged = 1f - Mathf.Abs(2f * Fractal(x, z, 0.006f, 3) - 1f);
        float mountain = mm * (110f + ridged * 170f) + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(170f, 0f, dm)) * 40f;

        float landH = plains + mountain;

        // --- iezerul din varf (crater mic) ---
        float dp = Vector2.Distance(p, M);
        if (dp < 52f) { landH = Mathf.Min(landH, 296f); }
        else if (dp < 88f) { landH += (1f - Mathf.Abs(dp - 70f) / 18f) * 6f; }

        // --- jgheabul cascadei (de la iezer, spre sud) ---
        if (x > 1470f && x < 1530f && z > 1952f && z < 2010f)
        {
            float t = Mathf.InverseLerp(2010f, 1952f, z);
            float bed = Mathf.Lerp(293f, 84f, Mathf.Pow(t, 1.2f));
            float dc = Mathf.Abs(x - 1500f);
            if (dc < 14f)
            {
                float blend = 1f - (dc / 14f);
                landH = Mathf.Min(landH, Mathf.Lerp(landH, bed, Mathf.Pow(blend, 0.6f)));
            }
        }

        // --- caldarea de la baza cascadei ---
        float db = Vector2.Distance(p, new Vector2(1500f, 1936f));
        if (db < 50f)
        {
            float bowl = 79f + Mathf.Pow(db / 50f, 2f) * 16f;
            landH = Mathf.Min(landH, bowl);
        }

        // --- raul serpuit: de la caldare spre marea din sud ---
        if (z > 330f && z < 1936f)
        {
            float t = Mathf.InverseLerp(1936f, 330f, z);
            float centerX = 1500f + Mathf.Sin((1936f - z) * 0.004f) * 165f
                          + (Mathf.PerlinNoise(z * 0.0015f, 4.7f) - 0.5f) * 220f;
            float bed = Mathf.Lerp(82f, 72f, t);
            float halfW = Mathf.Lerp(11f, 26f, t);
            float dr = Mathf.Abs(x - centerX);
            if (dr < halfW)
            {
                float blend = 1f - (dr / halfW);
                landH = Mathf.Min(landH, Mathf.Lerp(landH, bed, Mathf.Pow(blend, 0.5f)));
            }
            else if (dr < halfW + 35f)
            {
                // lunca: maluri coborate lin
                float blend = 1f - ((dr - halfW) / 35f);
                landH = Mathf.Lerp(landH, Mathf.Max(bed + 12f, 96f), blend * 0.35f);
            }
        }

        return Mathf.Lerp(seaFloor, landH, land);
    }

    static float Fractal(float x, float z, float freq, int octaves)
    {
        float sum = 0f, amp = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x * freq + i * 17.3f, z * freq + i * 9.1f) * amp;
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        return sum / norm;
    }

    // ================= TEXTURI =================
    static void ApplyLayers(TerrainData td)
    {
        if (!AssetDatabase.IsValidFolder("Assets/TerrainLayers"))
        {
            AssetDatabase.CreateFolder("Assets", "TerrainLayers");
        }

        TerrainLayer[] layers = new TerrainLayer[4];
        layers[0] = MakeLayer("Assets/TerrainTextures/T_Iarba.png", "L_Iarba", 12f);
        layers[1] = MakeLayer("Assets/TerrainTextures/T_IarbaInchisa.png", "L_IarbaInchisa", 12f);
        layers[2] = MakeLayer("Assets/TerrainTextures/T_Piatra.png", "L_Piatra", 18f);
        layers[3] = MakeLayer("Assets/TerrainTextures/T_Nisip.png", "L_Nisip", 10f);
        td.terrainLayers = layers;
    }

    static TerrainLayer MakeLayer(string texPath, string name, float tile)
    {
        string layerPath = "Assets/TerrainLayers/" + name + ".terrainlayer";
        TerrainLayer existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if (existing != null) { return existing; }

        TerrainLayer l = new TerrainLayer();
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        l.tileSize = new Vector2(tile, tile);
        AssetDatabase.CreateAsset(l, layerPath);
        return l;
    }

    static void ApplySplat(TerrainData td)
    {
        int res = td.alphamapResolution;
        float[,,] splat = new float[res, res, 4];

        for (int zi = 0; zi < res; zi++)
        {
            for (int xi = 0; xi < res; xi++)
            {
                float u = xi / (float)(res - 1);
                float v = zi / (float)(res - 1);
                float height = td.GetInterpolatedHeight(u, v);
                float slope = td.GetSteepness(u, v);
                float wx = u * SizeXZ;
                float wz = v * SizeXZ;

                float sand = Mathf.InverseLerp(97f, 92f, height);
                float rock = Mathf.Clamp01((slope - 32f) / 12f) + Mathf.InverseLerp(245f, 300f, height);
                rock = Mathf.Clamp01(rock);
                float dark = Mathf.PerlinNoise(wx * 0.006f + 3f, wz * 0.006f + 8f) > 0.62f ? 0.7f : 0f;

                float grass = Mathf.Clamp01(1f - sand - rock);
                float g0 = grass * (1f - dark);
                float g1 = grass * dark;

                float total = g0 + g1 + rock + sand;
                splat[zi, xi, 0] = g0 / total;
                splat[zi, xi, 1] = g1 / total;
                splat[zi, xi, 2] = rock / total;
                splat[zi, xi, 3] = sand / total;
            }
        }
        td.SetAlphamaps(0, 0, splat);
    }

    // ================= APE + CASCADA =================
    static void SetupWater()
    {
        Material waterMat = FindMaterial("Stylize Water");

        // Oceanul cu valuri (mesh-ul generat de OceanWaves)
        GameObject ocean = GameObject.Find("Ocean");
        if (ocean != null)
        {
            ocean.transform.position = new Vector3(1500f, SeaY, 1500f);
            OceanWaves ow = ocean.GetComponent<OceanWaves>();
            if (ow != null) { ow.size = 3400f; EditorUtility.SetDirty(ow); }
        }

        // Volumul logic al oceanului (acopera si raul/caldarea, toate sub Y=92)
        GameObject vol = GameObject.Find("WaterVolume_Ocean");
        if (vol == null)
        {
            vol = new GameObject("WaterVolume_Ocean");
            vol.AddComponent<BoxCollider>();
        }
        vol.layer = LayerMask.NameToLayer("Water");
        BoxCollider bc = vol.GetComponent<BoxCollider>();
        bc.isTrigger = true;
        vol.transform.position = new Vector3(1500f, 72f, 1500f);
        bc.center = Vector3.zero;
        bc.size = new Vector3(3400f, 40f, 3400f);

        // Iezerul din varful muntelui
        GameObject pond = GameObject.Find("Iezer_Apa");
        if (pond == null)
        {
            pond = GameObject.CreatePrimitive(PrimitiveType.Plane);
            pond.name = "Iezer_Apa";
            Object.DestroyImmediate(pond.GetComponent<Collider>());
        }
        pond.transform.position = new Vector3(M.x, 297f, M.y);
        pond.transform.localScale = new Vector3(7f, 1f, 7f);
        if (waterMat != null) { pond.GetComponent<MeshRenderer>().sharedMaterial = waterMat; }

        // Volumul iezerului
        GameObject pondVol = GameObject.Find("WaterVolume_Iezer");
        if (pondVol == null)
        {
            pondVol = new GameObject("WaterVolume_Iezer");
            pondVol.AddComponent<BoxCollider>();
        }
        pondVol.layer = LayerMask.NameToLayer("Water");
        BoxCollider pbc = pondVol.GetComponent<BoxCollider>();
        pbc.isTrigger = true;
        pondVol.transform.position = new Vector3(M.x, 292f, M.y);
        pbc.size = new Vector3(115f, 14f, 115f);

        // Emitorul cascadei (scriptul Waterfall al userului)
        GameObject casc = GameObject.Find("Cascada");
        if (casc != null)
        {
            casc.transform.position = new Vector3(1500f, 294f, 2008f);
            Waterfall wf = casc.GetComponent<Waterfall>();
            if (wf != null)
            {
                wf.width = 22f;
                wf.fallHeight = 204f;
                EditorUtility.SetDirty(wf);
            }
        }

        // Perdeaua vizuala a cascadei
        GameObject curtain = GameObject.Find("Falling Water");
        if (curtain != null)
        {
            curtain.transform.position = new Vector3(1500f, 192f, 1990f);
            curtain.transform.localScale = new Vector3(24f, 206f, 2f);
        }

        // Planurile vechi cat toata harta -> pensionate
        DeactivateIfExists("Water");
        DeactivateIfExists("Water (1)");
    }

    static void DeactivateIfExists(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) { go.SetActive(false); }
    }

    static Material FindMaterial(string name)
    {
        string[] guids = AssetDatabase.FindAssets(name + " t:Material");
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.name == name) { return m; }
        }
        return null;
    }

    // ================= GENERATOARE =================
    static void SetupGenerators(Terrain terrain)
    {
        VegetationGenerator[] gens = Object.FindObjectsByType<VegetationGenerator>(FindObjectsSortMode.None);
        foreach (VegetationGenerator g in gens)
        {
            string n = g.gameObject.name.ToLower();
            g.terrain = terrain;

            if (n.Contains("tree"))       { Cfg(g, 2200, 22000, 96f, 245f, 32f, 4f); }
            else if (n.Contains("bush"))  { Cfg(g, 4000, 40000, 96f, 245f, 36f, 1.6f); }
            else if (n.Contains("flow"))  { Cfg(g, 600, 6000, 96f, 200f, 26f, 1.6f); }
            else if (n.Contains("mush"))  { Cfg(g, 300, 3000, 96f, 185f, 22f, 2f); }
            else if (n.Contains("rock"))  { Cfg(g, 250, 2500, 88f, 430f, 60f, 8f); }
            else if (n.Contains("branch")){ Cfg(g, 150, 1500, 96f, 220f, 30f, 3f); }

            EditorUtility.SetDirty(g);
        }

        PlayerSpawner sp = Object.FindFirstObjectByType<PlayerSpawner>();
        if (sp != null)
        {
            sp.terrain = terrain;
            EditorUtility.SetDirty(sp);
        }
    }

    static void Cfg(VegetationGenerator g, int count, int attempts, float minH, float maxH, float slope, float dist)
    {
        g.treeCount = count;
        g.maxAttempts = attempts;
        g.minHeight = minH;
        g.maxHeight = maxH;
        g.maxSlope = slope;
        g.minTreeDistance = dist;
    }
}
