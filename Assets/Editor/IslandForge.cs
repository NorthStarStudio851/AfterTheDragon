using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Unealta de editor: genereaza insula completa 3000x3000 dintr-un click.
// Meniu: AfterTheDragon -> Genereaza Insula (3000x3000)
public class IslandForge
{
    // ----- dimensiuni si niveluri -----
    const int Res = 2049;            // rezolutia heightmap
    const float SizeXZ = 5000f;      // latura terenului (m)
    const float SizeY = 600f;        // inaltimea maxima (m)
    const float SeaY = 90f;          // nivelul marii (m)
    static Vector2 C = new Vector2(2500f, 2500f);   // centrul insulei
    static Vector2 M = new Vector2(2500f, 3400f);   // inima muntelui (nord)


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

            // (drumul in serpentina: scos la cererea userului — metoda CarveMountainRoad ramane in cod daca ne razgandim)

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

            EditorUtility.DisplayProgressBar("IslandForge AI", "Configurez generatoarele...", 0.88f);
            SetupGenerators(terrain);

            EditorUtility.DisplayProgressBar("IslandForge AI", "Plantez lumea (poate dura)...", 0.93f);
            PopulateVegetation(terrain);

            EditorUtility.DisplayProgressBar("IslandForge AI", "Atmosfera finala...", 0.98f);
            FinishingTouches(terrain);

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
                // media pe 3x3 pixeli din imagine (tunde acele, pastreaza formele)
                float g = 0f;
                float step = 1f / 900f;
                for (int oz = -1; oz <= 1; oz++)
                    for (int ox = -1; ox <= 1; ox++)
                        g += tex.GetPixelBilinear(u + ox * step, v + oz * step).grayscale;
                g /= 9f;

                // negru=fund de mare(60m), alb=varf(~400m): relief serios pe insula de 5km
                h[zi, xi] = 60f + Mathf.Pow(g, 1.55f) * 345f;
            }
        }

        // 4 treceri de netezire (destul cat sa nu fie ace, dar sa ramana munte)
        float[,] s = new float[Res, Res];
        for (int pass = 0; pass < 4; pass++)
        {
            for (int zi = 1; zi < Res - 1; zi++)
                for (int xi = 1; xi < Res - 1; xi++)
                    s[zi, xi] = (h[zi, xi] + h[zi - 1, xi] + h[zi + 1, xi] + h[zi, xi - 1] + h[zi, xi + 1]
                               + h[zi - 1, xi - 1] + h[zi + 1, xi + 1] + h[zi - 1, xi + 1] + h[zi + 1, xi - 1]) / 9f;
            for (int i = 0; i < Res; i++) { s[0, i] = h[0, i]; s[Res - 1, i] = h[Res - 1, i]; s[i, 0] = h[i, 0]; s[i, Res - 1] = h[i, Res - 1]; }
            System.Array.Copy(s, h, s.Length);
        }

        // EROZIUNE TERMICA: pantele prea abrupte se surpa => versanti naturali + grohotis
        ThermalErosion(h, 18);
        return h;
    }

    // Eroziune termica: materialul curge de pe pantele peste unghiul de repaus
    static void ThermalErosion(float[,] h, int iterations)
    {
        float px2m = SizeXZ / (Res - 1);
        float talus = Mathf.Tan(38f * Mathf.Deg2Rad) * px2m; // panta max stabila per pixel
        for (int it = 0; it < iterations; it++)
        {
            for (int zi = 1; zi < Res - 1; zi++)
            {
                for (int xi = 1; xi < Res - 1; xi++)
                {
                    float here = h[zi, xi];
                    if (here < SeaY) continue; // sub apa nu erodam

                    // cel mai jos vecin (4-conectat)
                    int bz = zi, bx = xi; float low = here;
                    if (h[zi - 1, xi] < low) { low = h[zi - 1, xi]; bz = zi - 1; bx = xi; }
                    if (h[zi + 1, xi] < low) { low = h[zi + 1, xi]; bz = zi + 1; bx = xi; }
                    if (h[zi, xi - 1] < low) { low = h[zi, xi - 1]; bz = zi; bx = xi - 1; }
                    if (h[zi, xi + 1] < low) { low = h[zi, xi + 1]; bz = zi; bx = xi + 1; }

                    float diff = here - low;
                    if (diff > talus)
                    {
                        float move = (diff - talus) * 0.35f;
                        h[zi, xi] -= move;
                        h[bz, bx] += move;
                    }
                }
            }
        }
    }

    // masca drumului (1 = drum), folosita si la pictura
    static float[,] roadMask;

    // gura pesterii din care izvoraste raul (la jumatatea muntelui)
    static Vector2 caveMouth;
    static float caveMouthY;

    // traseul raului (x, inaltimea albiei, z) — din el se face mesh-ul de apa
    static System.Collections.Generic.List<Vector3> riverPath = new System.Collections.Generic.List<Vector3>();

    // Sapa pestera-izvor in versant si intoarce gura ei
    static void CarveCaveSpring(float[,] h, int pz, int px, float peak)
    {
        float px2m = SizeXZ / (Res - 1);
        Vector2 summit = new Vector2(px * px2m, pz * px2m);

        // tinta: jumatatea dintre mare si varf
        float targetY = (peak + SeaY) * 0.5f;

        // coboram spre sud (spre vale) pana ajungem la inaltimea dorita
        Vector2 dir = new Vector2(0.15f, -1f).normalized;
        Vector2 p = summit;
        for (int step = 0; step < 900; step++)
        {
            p += dir * 3f;
            float hy = SampleAt(h, p, px2m);
            if (hy <= targetY) { break; }
        }

        caveMouth = p;
        caveMouthY = SampleAt(h, p, px2m);

        int cx = Mathf.RoundToInt(p.x / px2m);
        int cz = Mathf.RoundToInt(p.y / px2m);

        // 1. GALERIA: un tunel sapat inapoi in munte (spre varf)
        Vector2 into = -dir;
        for (int i = 0; i < 14; i++)
        {
            Vector2 q = p + into * (i * 3f);
            int qx = Mathf.RoundToInt(q.x / px2m);
            int qz = Mathf.RoundToInt(q.y / px2m);
            int rad = Mathf.CeilToInt(9f / px2m);
            float floorY = caveMouthY - 2.5f;

            for (int dz = -rad; dz <= rad; dz++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    int zi = qz + dz, xi = qx + dx;
                    if (zi < 0 || xi < 0 || zi >= Res || xi >= Res) continue;
                    float d = Mathf.Sqrt(dz * dz + dx * dx) * px2m;
                    if (d < 9f)
                    {
                        float k = Mathf.Pow(1f - d / 9f, 0.6f);
                        h[zi, xi] = Mathf.Min(h[zi, xi], Mathf.Lerp(h[zi, xi], floorY, k));
                    }
                }
        }

        // 2. BAZINUL de la gura pesterii
        int br = Mathf.CeilToInt(16f / px2m);
        for (int dz = -br; dz <= br; dz++)
            for (int dx = -br; dx <= br; dx++)
            {
                int zi = cz + dz, xi = cx + dx;
                if (zi < 0 || xi < 0 || zi >= Res || xi >= Res) continue;
                float d = Mathf.Sqrt(dz * dz + dx * dx) * px2m;
                if (d < 16f)
                {
                    float bowl = (caveMouthY - 4f) + Mathf.Pow(d / 16f, 2f) * 5f;
                    h[zi, xi] = Mathf.Min(h[zi, xi], bowl);
                }
            }
    }

    // Drum in serpentina care inconjoara versantul si urca la varf
    static float SampleAt(float[,] h, Vector2 worldPos, float px2m)
    {
        int xi = Mathf.Clamp(Mathf.RoundToInt(worldPos.x / px2m), 0, Res - 1);
        int zi = Mathf.Clamp(Mathf.RoundToInt(worldPos.y / px2m), 0, Res - 1);
        return h[zi, xi];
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

        // (iezerul de pe varf a fost scos — varful ramane intact)
        float pondFloor = peak;
        pondPos = new Vector2(px * px2m, pz * px2m);

        // pestera-izvor la jumatatea muntelui (apa din iezer se infiltreaza si iese aici)
        CarveCaveSpring(h, pz, px, peak);
        pondSurfaceY = pondFloor + 3f;

        // 3. coborarea: pas cu pas spre vecinul cel mai jos, sapand albia
        // raul PORNESTE de la gura pesterii, nu de pe varf
        int cz = Mathf.Clamp(Mathf.RoundToInt(caveMouth.y / px2m), 1, Res - 2);
        int cx = Mathf.Clamp(Mathf.RoundToInt(caveMouth.x / px2m), 1, Res - 2);
        float bed = caveMouthY - 4f;
        float bestDrop = 0f; int lipZ = pz, lipX = px; float lipBed = bed; float afterDropBed = bed;
        int guard = 0;

        riverPath.Clear();
        riverPath.Add(new Vector3(cx * px2m, bed, cz * px2m));

        while (h[cz, cx] > SeaY - 4f && guard++ < 8000)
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

            riverPath.Add(new Vector3(bx * px2m, bed, bz * px2m));

            // sapa albia in jurul punctului
            int r = 7;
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

        BuildOcean(waterMat);

        GameObject vol = GameObject.Find("WaterVolume_Ocean");
        if (vol == null) { vol = new GameObject("WaterVolume_Ocean"); vol.AddComponent<BoxCollider>(); }
        vol.layer = LayerMask.NameToLayer("Water");
        BoxCollider bc = vol.GetComponent<BoxCollider>();
        bc.isTrigger = true;
        vol.transform.position = new Vector3(SizeXZ * 0.5f, SeaY - 25f, SizeXZ * 0.5f);
        bc.center = Vector3.zero;
        bc.size = new Vector3(SizeXZ * 1.3f, 60f, SizeXZ * 1.3f);

        // iezerul de pe varf: scos (userul nu-l vrea) — apa vine acum din pestera
        DeactivateIfExists("Iezer_Apa");
        GameObject oldPondVol = GameObject.Find("WaterVolume_Iezer");
        if (oldPondVol != null) { Object.DestroyImmediate(oldPondVol); }
        GameObject oldPond = GameObject.Find("Iezer_Apa");
        if (oldPond != null) { Object.DestroyImmediate(oldPond); }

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

        SetupCave(waterMat);
        BuildRiverMesh(waterMat);

        DeactivateIfExists("Water");
        DeactivateIfExists("Water (1)");
    }

    // Panglica de apa care urmeaza albia sapata, din pestera pana in mare
    static void BuildRiverMesh(Material waterMat)
    {
        GameObject old = GameObject.Find("Rau");
        if (old != null) { Object.DestroyImmediate(old); }
        if (riverPath.Count < 8) { return; }

        // 1. netezim traseul (mersul pe pixeli e in zig-zag)
        System.Collections.Generic.List<Vector3> pts = new System.Collections.Generic.List<Vector3>();
        int stride = 6;
        for (int i = 0; i < riverPath.Count; i += stride)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            for (int k = Mathf.Max(0, i - 10); k < Mathf.Min(riverPath.Count, i + 11); k++) { sum += riverPath[k]; n++; }
            pts.Add(sum / n);
        }
        pts.Add(riverPath[riverPath.Count - 1]);
        if (pts.Count < 4) { return; }

        // 2. inaltimile scad monoton (apa nu urca la deal)
        for (int i = 1; i < pts.Count; i++)
        {
            Vector3 p = pts[i];
            p.y = Mathf.Min(p.y, pts[i - 1].y - 0.05f);
            pts[i] = p;
        }

        // 3. panglica
        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        Vector3[] verts = new Vector3[pts.Count * 2];
        Vector2[] uvs = new Vector2[verts.Length];
        float uvLen = 0f;

        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 fwd = (i < pts.Count - 1) ? (pts[i + 1] - pts[i]) : (pts[i] - pts[i - 1]);
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) { fwd = Vector3.forward; }
            fwd.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fwd);

            float t = i / (float)(pts.Count - 1);
            float halfW = Mathf.Lerp(7f, 22f, t);          // se lateste spre varsare
            float lift = Mathf.Lerp(2.2f, 3.2f, t);         // luciul apei peste albie

            Vector3 c = pts[i] + Vector3.up * lift;
            verts[i * 2] = c - side * halfW;
            verts[i * 2 + 1] = c + side * halfW;

            if (i > 0) { uvLen += Vector3.Distance(pts[i], pts[i - 1]) * 0.08f; }
            uvs[i * 2] = new Vector2(0f, uvLen);
            uvs[i * 2 + 1] = new Vector2(1f, uvLen);
        }

        int[] tris = new int[(pts.Count - 1) * 6];
        int ti = 0;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            int a = i * 2;
            tris[ti++] = a; tris[ti++] = a + 2; tris[ti++] = a + 1;
            tris[ti++] = a + 1; tris[ti++] = a + 2; tris[ti++] = a + 3;
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.uv = uvs;
        mesh.RecalculateNormals();

        AssetDatabase.DeleteAsset("Assets/RiverMesh.asset");
        AssetDatabase.CreateAsset(mesh, "Assets/RiverMesh.asset");

        GameObject river = new GameObject("Rau");
        river.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = river.AddComponent<MeshRenderer>();
        if (waterMat != null) { mr.sharedMaterial = waterMat; }

        WaterFlow flow = river.AddComponent<WaterFlow>();
        flow.speedX = 0f;
        flow.speedY = -0.25f;   // curge la vale
        EditorUtility.SetDirty(flow);
    }

    // Oceanul: mesh construit ACUM (vizibil in editor), animat de OceanWaves la Play
    static void BuildOcean(Material waterMat)
    {
        GameObject ocean = GameObject.Find("Ocean");
        if (ocean == null)
        {
            ocean = new GameObject("Ocean");
            ocean.AddComponent<MeshFilter>();
            ocean.AddComponent<MeshRenderer>();
            ocean.AddComponent<OceanWaves>();
        }
        ocean.SetActive(true);
        ocean.transform.position = new Vector3(SizeXZ * 0.5f, SeaY, SizeXZ * 0.5f);
        ocean.transform.localScale = Vector3.one;

        OceanWaves ow = ocean.GetComponent<OceanWaves>();
        if (ow == null) { ow = ocean.AddComponent<OceanWaves>(); }
        ow.size = SizeXZ * 1.25f;
        ow.resolution = 120;
        EditorUtility.SetDirty(ow);

        // plasa plata pt. previzualizare in editor
        int vpl = 121;
        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        Vector3[] verts = new Vector3[vpl * vpl];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int z = 0; z < vpl; z++)
            for (int x = 0; x < vpl; x++)
            {
                int i = z * vpl + x;
                verts[i] = new Vector3((x / 120f - 0.5f) * (SizeXZ * 1.25f), 0f, (z / 120f - 0.5f) * (SizeXZ * 1.25f));
                uvs[i] = new Vector2(x / 120f, z / 120f) * 40f;
            }
        int[] tris = new int[120 * 120 * 6];
        int t = 0;
        for (int z = 0; z < 120; z++)
            for (int x = 0; x < 120; x++)
            {
                int i = z * vpl + x;
                tris[t++] = i; tris[t++] = i + vpl; tris[t++] = i + 1;
                tris[t++] = i + 1; tris[t++] = i + vpl; tris[t++] = i + vpl + 1;
            }
        mesh.vertices = verts; mesh.triangles = tris; mesh.uv = uvs;
        mesh.RecalculateNormals();

        AssetDatabase.DeleteAsset("Assets/OceanPreviewMesh.asset");
        AssetDatabase.CreateAsset(mesh, "Assets/OceanPreviewMesh.asset");
        ocean.GetComponent<MeshFilter>().sharedMesh = mesh;
        if (waterMat != null) { ocean.GetComponent<MeshRenderer>().sharedMaterial = waterMat; }
    }

    // Populeaza lumea CU PREFAB-URI, direct in editor (fara Play)
    static void PopulateVegetation(Terrain terrain)
    {
        GameObject old = GameObject.Find("World_Vegetation");
        if (old != null) { Object.DestroyImmediate(old); }
        GameObject root = new GameObject("World_Vegetation");

        TerrainData td = terrain.terrainData;
        int waterLayer = LayerMask.GetMask("Water");
        System.Collections.Generic.List<Vector3> all = new System.Collections.Generic.List<Vector3>();

        VegetationGenerator[] gens = Object.FindObjectsByType<VegetationGenerator>(FindObjectsSortMode.None);
        int totalPlanted = 0;

        foreach (VegetationGenerator g in gens)
        {
            if (g.prefabs == null || g.prefabs.Length == 0) { continue; }

            GameObject group = new GameObject(g.gameObject.name.Replace("_Generator", ""));
            group.transform.SetParent(root.transform, false);

            System.Collections.Generic.List<Vector3> mine = new System.Collections.Generic.List<Vector3>();
            Random.InitState(100 + g.transform.GetSiblingIndex() * 1000);
            int planted = 0;

            for (int attempt = 0; attempt < g.maxAttempts && planted < g.treeCount; attempt++)
            {
                float x = Random.Range(0f, td.size.x);
                float z = Random.Range(0f, td.size.z);
                Vector3 pos = terrain.transform.position + new Vector3(x, 0f, z);
                pos.y = terrain.SampleHeight(pos) + terrain.transform.position.y;

                if (pos.y < g.minHeight || pos.y > g.maxHeight) continue;
                if (td.GetSteepness(x / td.size.x, z / td.size.z) > g.maxSlope) continue;
                if (Physics.CheckSphere(pos, 0.5f, waterLayer)) continue;

                bool tooClose = false;
                foreach (Vector3 o in mine)
                {
                    if ((pos - o).sqrMagnitude < g.minTreeDistance * g.minTreeDistance) { tooClose = true; break; }
                }
                if (tooClose) continue;

                GameObject src = g.prefabs[Random.Range(0, g.prefabs.Length)];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src, group.transform);
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                inst.transform.localScale = Vector3.one * Random.Range(0.8f, 1.3f);

                mine.Add(pos);
                all.Add(pos);
                planted++;
            }

            totalPlanted += planted;
            // generatorul de runtime se stinge: lumea e deja plantata
            g.gameObject.SetActive(false);
        }

        Debug.Log("🌲 IslandForge: " + totalPlanted + " obiecte plantate direct in scena (generatoarele runtime au fost dezactivate).");
    }

    // Bazinul de la gura pesterii + bolovanii care fac rama
    static void SetupCave(Material waterMat)
    {
        GameObject root = GameObject.Find("PesteraIzvor");
        if (root != null) { Object.DestroyImmediate(root); }
        root = new GameObject("PesteraIzvor");
        root.transform.position = new Vector3(caveMouth.x, caveMouthY, caveMouth.y);

        // luciul de apa din bazin — cilindru turtit = disc ROTUND, nu patrat
        GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pool.name = "Pestera_Bazin";
        Object.DestroyImmediate(pool.GetComponent<Collider>());
        pool.transform.SetParent(root.transform, false);
        pool.transform.localPosition = new Vector3(0f, -2.2f, 0f);
        pool.transform.localScale = new Vector3(26f, 0.05f, 26f);
        if (waterMat != null) { pool.GetComponent<MeshRenderer>().sharedMaterial = waterMat; }

        // volumul logic (ca sa nu creasca vegetatie in bazin)
        GameObject vol = new GameObject("WaterVolume_Pestera");
        vol.transform.SetParent(root.transform, false);
        vol.layer = LayerMask.NameToLayer("Water");
        BoxCollider bc = vol.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(34f, 10f, 34f);
        vol.transform.localPosition = new Vector3(0f, -4f, 0f);

        // bolovanii care incadreaza gura pesterii
        GameObject[] rocks = LoadPrefabs(new string[] {
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock1A.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock2.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock3.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock4A.prefab"
        });

        if (rocks.Length > 0)
        {
            Vector3[] spots = new Vector3[] {
                new Vector3(-11f, 1f, 7f), new Vector3(11f, 1.5f, 6f),
                new Vector3(-8f, 3f, 14f), new Vector3(9f, 3.5f, 15f),
                new Vector3(0f, 5f, 19f), new Vector3(-15f, 0f, -2f), new Vector3(14f, 0f, -3f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject src = rocks[i % rocks.Length];
                GameObject r = (GameObject)PrefabUtility.InstantiatePrefab(src);
                r.transform.SetParent(root.transform, false);
                r.transform.localPosition = spots[i];
                r.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                r.transform.localScale = Vector3.one * Random.Range(2.2f, 4.5f);
            }
        }
    }


    static void ApplyLayers(TerrainData td)
    {
        if (!AssetDatabase.IsValidFolder("Assets/TerrainLayers"))
        {
            AssetDatabase.CreateFolder("Assets", "TerrainLayers");
        }

        TerrainLayer[] layers = new TerrainLayer[5];
        layers[0] = MakeLayer("Assets/TerrainTextures/T_Iarba.png", "L_Iarba", 12f);
        layers[1] = MakeLayer("Assets/TerrainTextures/T_IarbaInchisa.png", "L_IarbaInchisa", 12f);
        layers[2] = MakeLayer("Assets/TerrainTextures/T_Piatra.png", "L_Piatra", 18f);
        layers[3] = MakeLayer("Assets/TerrainTextures/T_Nisip.png", "L_Nisip", 10f);
        layers[4] = MakeLayer("Assets/TerrainTextures/T_Pamant.png", "L_Drum", 8f);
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
        float[,,] splat = new float[res, res, 5];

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

                // drumul, citit din masca serpentinei
                float road = 0f;
                if (roadMask != null)
                {
                    int rzi = Mathf.Clamp(Mathf.RoundToInt(v * (Res - 1)), 0, Res - 1);
                    int rxi = Mathf.Clamp(Mathf.RoundToInt(u * (Res - 1)), 0, Res - 1);
                    road = roadMask[rzi, rxi];
                }

                // zgomot multi-scara pt. margini organice (nu pete de vopsea)
                float nBig = Mathf.PerlinNoise(wx * 0.0025f + 11f, wz * 0.0025f + 4f);
                float nMed = Mathf.PerlinNoise(wx * 0.012f + 20f, wz * 0.012f + 30f);
                float nFine = Mathf.PerlinNoise(wx * 0.05f, wz * 0.05f);
                float jitterH = (nMed - 0.5f) * 10f + (nFine - 0.5f) * 4f;
                float jitterS = (nMed - 0.5f) * 8f;

                float hN = height + jitterH;      // inaltime "zdruncinata"
                float sN = slope + jitterS;       // panta "zdruncinata"

                // NISIP: doar la mal, cu margine neregulata
                float sand = Mathf.InverseLerp(96f, 91f, hN);

                // STANCA: pe pante abrupte + pe crestele inalte
                float rockSlope = Mathf.InverseLerp(30f, 46f, sN);
                float rockHigh = Mathf.InverseLerp(240f, 320f, hN);
                float rock = Mathf.Clamp01(Mathf.Max(rockSlope, rockHigh));

                // PAMANT/rupturi: pante medii, sub stanca (folosim layer-ul de drum ca "dirt")
                float dirt = Mathf.Clamp01(Mathf.InverseLerp(22f, 33f, sN)) * (1f - rock) * (1f - sand);

                // ZAPADA nu avem textura -> lasam stanca sa domine sus, e ok

                // doua nuante de iarba in pete mari
                float dark = Mathf.SmoothStep(0.42f, 0.62f, nBig);

                float grass = Mathf.Clamp01(1f - sand - rock - dirt);
                float g0 = grass * (1f - dark);
                float g1 = grass * dark;

                float total = g0 + g1 + rock + sand + dirt;
                if (total < 0.0001f) { total = 1f; g0 = 1f; }

                // drumul are prioritate; restul normalizat
                float rest = 1f - road;
                splat[zi, xi, 0] = g0 / total * rest;
                splat[zi, xi, 1] = g1 / total * rest;
                splat[zi, xi, 2] = rock / total * rest;
                splat[zi, xi, 3] = sand / total * rest;
                splat[zi, xi, 4] = (dirt / total * rest) + road;
            }
        }
        td.SetAlphamaps(0, 0, splat);
    }

    // ================= APE + CASCADA =================
    // Atmosfera + calitate: ceata, vant, camera, setari de teren, playerul pe insula
    static void FinishingTouches(Terrain terrain)
    {
        // 1. CEATA atmosferica — adancime vizuala, ascunde si marginea lumii
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0007f;
        RenderSettings.fogColor = new Color(0.68f, 0.75f, 0.82f);

        // 2. VANTUL — coniferele BOTD se leagana dupa WindZone
        GameObject windGO = GameObject.Find("VantulInsulei");
        if (windGO == null) { windGO = new GameObject("VantulInsulei"); windGO.AddComponent<WindZone>(); }
        WindZone wind = windGO.GetComponent<WindZone>();
        wind.mode = WindZoneMode.Directional;
        wind.windMain = 0.4f;
        wind.windTurbulence = 0.25f;
        wind.windPulseMagnitude = 0.3f;
        wind.windPulseFrequency = 0.12f;

        // 3. CAMERA vede pana la orizont (insula 5km + ocean)
        Camera cam = Camera.main;
        if (cam != null) { cam.farClipPlane = 7000f; }

        // 4. Setari de teren pt. calitate/performanta
        terrain.heightmapPixelError = 6f;
        terrain.basemapDistance = 1500f;
        terrain.drawInstanced = true;

        // 5. Playerul deasupra centrului insulei (spawner-ul il aseaza frumos la Play)
        PlayerSpawner sp = Object.FindFirstObjectByType<PlayerSpawner>();
        if (sp != null)
        {
            Vector3 c = new Vector3(C.x, 0f, C.y);
            float y = terrain.SampleHeight(c) + terrain.transform.position.y;
            CharacterController cc = sp.GetComponent<CharacterController>();
            if (cc != null) { cc.enabled = false; }
            sp.transform.position = new Vector3(c.x, y + 3f, c.z);
            if (cc != null) { cc.enabled = true; }
        }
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
        // prefab-urile realiste, pregatite o singura data
        GameObject[] copaci = MakeChoppableTrees();
        GameObject[] pietre = LoadPrefabs(new string[] {
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock1A.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock2.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock3.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock4A.prefab",
            "Assets/Rocks and Boulders 2/Rocks/Prefabs/Rock5A.prefab"
        });
        GameObject[] tufe = LoadPrefabs(new string[] {
            "Assets/TerrainSampleAssets/Prefabs/Bush_A.prefab",
            "Assets/TerrainSampleAssets/Prefabs/Bush_B.prefab",
            "Assets/TerrainSampleAssets/Prefabs/BushDry_A.prefab",
            "Assets/TerrainSampleAssets/Prefabs/Fern_A.prefab",
            "Assets/TerrainSampleAssets/Prefabs/Fern_B.prefab"
        });
        GameObject[] ierburi = LoadPrefabs(new string[] {
            "Assets/TerrainSampleAssets/Prefabs/Fern_C.prefab",
            "Assets/TerrainSampleAssets/Prefabs/GrassDry_A.prefab",
            "Assets/TerrainSampleAssets/Prefabs/GrassDry_B.prefab"
        });

        VegetationGenerator[] gens = Object.FindObjectsByType<VegetationGenerator>(FindObjectsSortMode.None);
        foreach (VegetationGenerator g in gens)
        {
            string n = g.gameObject.name.ToLower();
            g.terrain = terrain;

            if (n.Contains("tree") && copaci.Length > 0) { g.prefabs = copaci; }
            else if (n.Contains("rock") && pietre.Length > 0) { g.prefabs = pietre; }
            else if (n.Contains("bush") && tufe.Length > 0) { g.prefabs = tufe; }
            else if ((n.Contains("flow") || n.Contains("branch")) && ierburi.Length > 0) { g.prefabs = ierburi; }

            // insula de 5km: mai multe obiecte, praguri de inaltime pt. munte de ~400m
            if (n.Contains("tree"))       { Cfg(g, 3000, 30000, 94f, 300f, 32f, 10f); }
            else if (n.Contains("bush"))  { Cfg(g, 4500, 45000, 94f, 310f, 36f, 4f); }
            else if (n.Contains("flow"))  { Cfg(g, 2000, 20000, 94f, 260f, 28f, 3f); }
            else if (n.Contains("mush"))  { Cfg(g, 600, 6000, 94f, 230f, 22f, 2.5f); }
            else if (n.Contains("rock"))  { Cfg(g, 700, 7000, 86f, 420f, 60f, 12f); }
            else if (n.Contains("branch")){ Cfg(g, 800, 8000, 94f, 260f, 30f, 3.5f); }

            EditorUtility.SetDirty(g);
        }

        PlayerSpawner sp = Object.FindFirstObjectByType<PlayerSpawner>();
        if (sp != null)
        {
            sp.terrain = terrain;
            EditorUtility.SetDirty(sp);
        }
    }

    // Incarca prefab-uri dupa cale, sarind peste cele lipsa
    static GameObject[] LoadPrefabs(string[] paths)
    {
        System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>();
        foreach (string p in paths)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go != null) { list.Add(go); }
        }
        return list.ToArray();
    }

    // Creeaza variante de conifere CU collider pe trunchi + TreeResource (raman taiabile)
    static GameObject[] MakeChoppableTrees()
    {
        string folder = "Assets/2.Prefabs/3. Enviroment prefabs/Trees";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/2.Prefabs/3. Enviroment prefabs", "Trees");
        }

        string[] sources = new string[] {
            "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Tall BOTD URP.prefab",
            "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Medium BOTD URP.prefab",
            "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Small BOTD URP.prefab",
            "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Bare BOTD URP.prefab"
        };
        float[] radii = new float[] { 0.55f, 0.45f, 0.35f, 0.4f };
        float[] heights = new float[] { 16f, 12f, 7f, 11f };

        System.Collections.Generic.List<GameObject> result = new System.Collections.Generic.List<GameObject>();

        for (int i = 0; i < sources.Length; i++)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(sources[i]);
            if (src == null) { continue; }

            string outPath = folder + "/Conifer_" + i + "_Taiabil.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(outPath);
            if (existing != null) { result.Add(existing); continue; }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            CapsuleCollider col = inst.AddComponent<CapsuleCollider>();
            col.radius = radii[i];
            col.height = heights[i];
            col.center = new Vector3(0f, heights[i] * 0.5f, 0f);
            inst.AddComponent<TreeResource>();

            GameObject variant = PrefabUtility.SaveAsPrefabAsset(inst, outPath);
            Object.DestroyImmediate(inst);
            if (variant != null) { result.Add(variant); }
        }

        return result.ToArray();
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
