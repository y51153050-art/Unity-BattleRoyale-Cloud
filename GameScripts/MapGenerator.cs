using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Procedural Battle Royale map generator: rolling island hills, simple buildings,
/// shipping containers, low-poly trees and rocks. No 3D grass, no textures and
/// combined meshes to stay light on mid-range devices.
/// Put this on an empty GameObject in an empty scene and press Play.
/// </summary>
public class MapGenerator : MonoBehaviour
{
    [Header("World")]
    public int seed = 20251;
    public float mapSize = 240f;
    public int resolution = 96;
    public float hillHeight = 15f;
    public float noiseScale = 0.02f;
    public float waterLevel = 0.15f;

    [Header("Props")]
    public int buildingCount = 12;
    public int containerCount = 22;
    public int treeCount = 130;
    public int rockCount = 36;

    [Header("Player")]
    public bool spawnPlayerIfMissing = true;

    float[,] heights;
    Transform worldRoot;
    Transform propsRoot;
    System.Random rng;
    readonly List<Vector3> occupied = new List<Vector3>(); // x, z, radius

    Material matGrass, matConcrete, matWood, matFoundation, matRoofRed, matRoofGray;
    Material matGlass, matRed, matBlue, matYellow, matGreen, matTeal;
    Material matTrunk, matLeafA, matLeafB, matRock, matWater;

    void Start()
    {
        Generate();
    }

    public void Generate()
    {
        rng = new System.Random(seed);
        Random.InitState(seed);
        occupied.Clear();

        GameObject existing = GameObject.Find("GeneratedWorld");
        if (existing != null) DestroyImmediate(existing);

        worldRoot = new GameObject("GeneratedWorld").transform;
        propsRoot = new GameObject("Props").transform;
        propsRoot.SetParent(worldRoot, false);

        ConfigureRendering();
        CreateMaterials();
        GenerateTerrain();
        GenerateWater();
        occupied.Add(new Vector3(0f, -4f, 6.5f)); // protect spawn area
        ScatterBuildings();
        ScatterContainers();
        ScatterTrees();
        ScatterRocks();
        if (spawnPlayerIfMissing) EnsurePlayer();
        EnsureHUD();
        ApplyPerformanceSettings();
    }

    void ConfigureRendering()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.68f, 0.80f, 0.92f);
        RenderSettings.fogStartDistance = 75f;
        RenderSettings.fogEndDistance = 210f;

        if (RenderSettings.skybox == null)
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.85f));
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
                RenderSettings.skybox = sky;
            }
        }

        Light sun = null;
        foreach (Light l in FindObjectsOfType<Light>())
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(worldRoot, false);
            sunGo.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.52f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.21f, 0.17f);
    }

    void CreateMaterials()
    {
        matGrass = MakeMat(new Color(0.34f, 0.52f, 0.23f), 0.05f);
        matConcrete = MakeMat(new Color(0.68f, 0.66f, 0.60f), 0.08f);
        matWood = MakeMat(new Color(0.56f, 0.42f, 0.27f), 0.06f);
        matFoundation = MakeMat(new Color(0.42f, 0.40f, 0.36f), 0.05f);
        matRoofRed = MakeMat(new Color(0.56f, 0.25f, 0.18f), 0.12f);
        matRoofGray = MakeMat(new Color(0.45f, 0.46f, 0.48f), 0.15f);
        matGlass = MakeMat(new Color(0.10f, 0.18f, 0.26f), 0.85f);
        matRed = MakeMat(new Color(0.62f, 0.17f, 0.13f), 0.18f);
        matBlue = MakeMat(new Color(0.15f, 0.32f, 0.55f), 0.18f);
        matYellow = MakeMat(new Color(0.80f, 0.62f, 0.14f), 0.18f);
        matGreen = MakeMat(new Color(0.16f, 0.42f, 0.24f), 0.18f);
        matTeal = MakeMat(new Color(0.12f, 0.45f, 0.48f), 0.18f);
        matTrunk = MakeMat(new Color(0.34f, 0.24f, 0.15f), 0.03f);
        matLeafA = MakeMat(new Color(0.22f, 0.44f, 0.17f), 0.03f);
        matLeafB = MakeMat(new Color(0.30f, 0.52f, 0.20f), 0.03f);
        matRock = MakeMat(new Color(0.46f, 0.46f, 0.44f), 0.04f);
        matWater = MakeMat(new Color(0.13f, 0.40f, 0.58f), 0.75f);
    }

    Material MakeMat(Color color, float smoothness = 0.08f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
        Material m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    void GenerateTerrain()
    {
        int res = Mathf.Clamp(resolution, 32, 160);
        int verts = res + 1;
        heights = new float[verts, verts];

        float plateauHeight = 3.2f;
        float half = mapSize * 0.5f;
        float ox = (seed % 997) * 0.37f + 13.1f;
        float oz = (seed % 577) * 0.53f + 7.7f;

        for (int z = 0; z < verts; z++)
        {
            for (int x = 0; x < verts; x++)
            {
                float wx = (x / (float)res - 0.5f) * mapSize;
                float wz = (z / (float)res - 0.5f) * mapSize;

                float n = 0.55f * Mathf.PerlinNoise(ox + wx * noiseScale, oz + wz * noiseScale);
                n += 0.30f * Mathf.PerlinNoise(ox * 1.7f + wx * noiseScale * 2.1f, oz * 1.7f + wz * noiseScale * 2.1f);
                n += 0.15f * Mathf.PerlinNoise(ox * 2.3f + wx * noiseScale * 4.2f, oz * 2.3f + wz * noiseScale * 4.2f);

                float h = 1.8f + (n - 0.45f) * 2f * hillHeight;

                // Island falloff so the map is surrounded by sea.
                float edge = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) / half;
                float island = 1f - Mathf.SmoothStep(0.72f, 1f, edge);
                h = Mathf.Lerp(-4f, h, island);

                // Flat spawn plateau in the centre.
                float d = Mathf.Sqrt(wx * wx + wz * wz);
                float flat = 1f - Mathf.SmoothStep(16f, 38f, d);
                h = Mathf.Lerp(h, plateauHeight, flat);

                heights[z, x] = h;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Terrain";
        mesh.indexFormat = IndexFormat.UInt32;

        Vector3[] v = new Vector3[verts * verts];
        Vector2[] uv = new Vector2[verts * verts];
        int[] tris = new int[res * res * 6];

        for (int z = 0; z < verts; z++)
        {
            for (int x = 0; x < verts; x++)
            {
                int i = z * verts + x;
                v[i] = new Vector3((x / (float)res - 0.5f) * mapSize, heights[z, x], (z / (float)res - 0.5f) * mapSize);
                uv[i] = new Vector2(x / (float)res * 12f, z / (float)res * 12f);
            }
        }

        int ti = 0;
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                int a = z * verts + x;
                int b = a + 1;
                int c = a + verts;
                int d = c + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
            }
        }

        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = tris;
        mesh.RecalculateNormals();

        // Make sure the surface faces up regardless of winding convention.
        if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                int tmp = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = tmp;
            }
            mesh.triangles = tris;
            mesh.RecalculateNormals();
        }
        mesh.RecalculateBounds();

        GameObject terrain = new GameObject("Terrain");
        terrain.transform.SetParent(worldRoot, false);
        terrain.isStatic = true;
        terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = terrain.AddComponent<MeshRenderer>();
        mr.sharedMaterial = matGrass;
        mr.shadowCastingMode = ShadowCastingMode.On;
        terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    void GenerateWater()
    {
        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Sea";
        water.transform.SetParent(worldRoot, false);
        water.transform.position = new Vector3(0f, waterLevel, 0f);
        water.transform.localScale = new Vector3(mapSize * 4f, 1f, mapSize * 4f);
        Collider col = water.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer mr = water.GetComponent<MeshRenderer>();
        mr.sharedMaterial = matWater;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    public float SampleHeight(float worldX, float worldZ)
    {
        if (heights == null) return 0f;
        int res = heights.GetLength(1) - 1;
        float fx = Mathf.Clamp01((worldX / mapSize + 0.5f) * res);
        float fz = Mathf.Clamp01((worldZ / mapSize + 0.5f) * res);
        int x0 = Mathf.Min((int)fx, res - 1);
        int z0 = Mathf.Min((int)fz, res - 1);
        float tx = fx - x0;
        float tz = fz - z0;
        float h00 = heights[z0, x0];
        float h10 = heights[z0, x0 + 1];
        float h01 = heights[z0 + 1, x0];
        float h11 = heights[z0 + 1, x0 + 1];
        return Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
    }

    float SlopeAt(float x, float z)
    {
        float h = SampleHeight(x, z);
        float hx = SampleHeight(x + 1.5f, z);
        float hz = SampleHeight(x, z + 1.5f);
        return Mathf.Max(Mathf.Abs(hx - h), Mathf.Abs(hz - h));
    }

    // ------------------------------------------------------------------ scatter

    bool IsFree(float x, float z, float radius)
    {
        for (int i = 0; i < occupied.Count; i++)
        {
            Vector3 o = occupied[i];
            float dx = o.x - x;
            float dz = o.y - z;
            float min = radius + o.z;
            if (dx * dx + dz * dz < min * min) return false;
        }
        return true;
    }

    void ScatterBuildings()
    {
        int placed = 0, attempts = 0;
        while (placed < buildingCount && attempts < buildingCount * 40)
        {
            attempts++;
            float ang = Range(0f, Mathf.PI * 2f);
            float rad = Range(36f, mapSize * 0.34f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            float h = SampleHeight(x, z);
            if (h < 1.7f || SlopeAt(x, z) > 0.9f || !IsFree(x, z, 8.5f)) continue;

            float yaw = Range(0f, 360f);
            Vector3 size = new Vector3(Range(7f, 11f), Range(2.9f, 3.5f), Range(6f, 9f));

            float floorY = h;
            for (int cx = -1; cx <= 1; cx += 2)
            {
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 c = Quaternion.Euler(0f, yaw, 0f) * new Vector3(cx * size.x * 0.5f, 0f, cz * size.z * 0.5f);
                    floorY = Mathf.Max(floorY, SampleHeight(x + c.x, z + c.z));
                }
            }
            floorY += 0.2f;

            CreateBuilding(new Vector3(x, floorY, z), yaw, size, placed);
            occupied.Add(new Vector3(x, z, Mathf.Max(size.x, size.z) * 0.75f + 1.5f));
            placed++;
        }
    }

    void CreateBuilding(Vector3 pos, float yaw, Vector3 size, int index)
    {
        GameObject root = new GameObject("Building_" + index);
        root.transform.SetParent(propsRoot, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Transform rt = root.transform;

        float w = size.x, h = size.y, d = size.z, t = 0.25f;
        Material wallMat = (index % 3 == 0) ? matWood : matConcrete;
        Material roofMat = (index % 2 == 0) ? matRoofRed : matRoofGray;

        // Foundation buried in the terrain so slopes never open gaps.
        CreateBoxLocal("Foundation", rt, new Vector3(0f, -1.6f, 0f), new Vector3(w + 0.6f, 3.2f, d + 0.6f), matFoundation);

        // Floor
        CreateBoxLocal("Floor", rt, new Vector3(0f, 0.08f, 0f), new Vector3(w - 0.2f, 0.16f, d - 0.2f), matConcrete);

        // Side + back walls
        CreateBoxLocal("WallL", rt, new Vector3(-(w * 0.5f - t * 0.5f), h * 0.5f, 0f), new Vector3(t, h, d), wallMat);
        CreateBoxLocal("WallR", rt, new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), wallMat);
        CreateBoxLocal("WallBack", rt, new Vector3(0f, h * 0.5f, -(d * 0.5f - t * 0.5f)), new Vector3(w - t * 2f, h, t), wallMat);

        // Front wall (+Z) with a door opening
        float doorW = 1.5f, doorH = 2.1f;
        float sideW = (w - doorW) * 0.5f;
        float zFront = d * 0.5f - t * 0.5f;
        CreateBoxLocal("WallFrontL", rt, new Vector3(-(doorW * 0.5f + sideW * 0.5f), h * 0.5f, zFront), new Vector3(sideW, h, t), wallMat);
        CreateBoxLocal("WallFrontR", rt, new Vector3(doorW * 0.5f + sideW * 0.5f, h * 0.5f, zFront), new Vector3(sideW, h, t), wallMat);
        if (h > doorH + 0.1f)
            CreateBoxLocal("WallFrontTop", rt, new Vector3(0f, doorH + (h - doorH) * 0.5f, zFront), new Vector3(doorW, h - doorH, t), wallMat);

        // Roof slab with a gentle slope
        GameObject roof = CreateBoxLocal("Roof", rt, new Vector3(0f, h + 0.12f, 0f), new Vector3(w + 0.8f, 0.2f, d + 0.8f), roofMat);
        roof.transform.localRotation = Quaternion.Euler(-3f, 0f, 0f);

        // Dark window panels (no colliders, very cheap)
        float wy = Mathf.Min(1.65f, h * 0.55f);
        CreateBoxLocal("WinBack1", rt, new Vector3(-w * 0.22f, wy, -(d * 0.5f + 0.02f)), new Vector3(1.1f, 0.9f, 0.06f), matGlass, false);
        CreateBoxLocal("WinBack2", rt, new Vector3(w * 0.22f, wy, -(d * 0.5f + 0.02f)), new Vector3(1.1f, 0.9f, 0.06f), matGlass, false);
        CreateBoxLocal("WinL", rt, new Vector3(-(w * 0.5f + 0.02f), wy, 0f), new Vector3(0.06f, 0.9f, 1.3f), matGlass, false);
        CreateBoxLocal("WinR", rt, new Vector3(w * 0.5f + 0.02f, wy, 0f), new Vector3(0.06f, 0.9f, 1.3f), matGlass, false);
    }

    void ScatterContainers()
    {
        Material[] palette = { matRed, matBlue, matYellow, matGreen, matTeal };
        int placed = 0, attempts = 0;
        const float wide = 2.5f, tall = 2.6f, len = 6f;

        while (placed < containerCount && attempts < containerCount * 40)
        {
            attempts++;
            float ang = Range(0f, Mathf.PI * 2f);
            float rad = Range(14f, mapSize * 0.33f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            float h = SampleHeight(x, z);
            if (h < 1.3f || SlopeAt(x, z) > 1.1f || !IsFree(x, z, 4.5f)) continue;

            float yaw = Range(0f, 360f);
            CreateBoxLocal("Container_" + placed, propsRoot,
                new Vector3(x, h + tall * 0.5f - 0.25f, z),
                new Vector3(wide, tall, len), palette[Next(0, palette.Length)],
                true, Quaternion.Euler(0f, yaw, 0f));

            if (Next(0, 100) < 28)
            {
                CreateBoxLocal("Container_" + placed + "_top", propsRoot,
                    new Vector3(x, h + tall * 1.5f - 0.25f, z),
                    new Vector3(wide * 0.98f, tall, len * 0.92f), palette[Next(0, palette.Length)],
                    true, Quaternion.Euler(0f, yaw + Next(-12, 13), 0f));
            }

            occupied.Add(new Vector3(x, z, 5f));
            placed++;
        }
    }

    void ScatterTrees()
    {
        Mesh trunkMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
        Mesh leafMesh = GetPrimitiveMesh(PrimitiveType.Sphere);

        List<CombineInstance> trunks = new List<CombineInstance>();
        List<Vector3> trunkCenters = new List<Vector3>();
        List<CombineInstance> leavesA = new List<CombineInstance>();
        List<CombineInstance> leavesB = new List<CombineInstance>();

        int placed = 0, attempts = 0;
        while (placed < treeCount && attempts < treeCount * 25)
        {
            attempts++;
            float ang = Range(0f, Mathf.PI * 2f);
            float rad = Range(11f, mapSize * 0.37f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            float h = SampleHeight(x, z);
            if (h < 1.0f || h > 15f || SlopeAt(x, z) > 1.5f || !IsFree(x, z, 2.4f)) continue;

            float s = Range(0.85f, 1.35f);
            float yawT = Range(0f, 360f);
            Vector3 basePos = new Vector3(x, h, z);

            trunks.Add(new CombineInstance
            {
                mesh = trunkMesh,
                transform = Matrix4x4.TRS(basePos + Vector3.up * (1.45f * s), Quaternion.Euler(0f, yawT, 0f), new Vector3(0.34f, 1.55f, 0.34f) * s)
            });
            trunkCenters.Add(basePos + Vector3.up * (1.55f * s));

            List<CombineInstance> target = (placed % 2 == 0) ? leavesA : leavesB;
            target.Add(new CombineInstance
            {
                mesh = leafMesh,
                transform = Matrix4x4.TRS(basePos + new Vector3(0f, 3.6f * s, 0f), Quaternion.Euler(0f, yawT, 0f), new Vector3(2.5f, 2.0f, 2.5f) * s)
            });
            target.Add(new CombineInstance
            {
                mesh = leafMesh,
                transform = Matrix4x4.TRS(basePos + new Vector3(0.65f * s, 3.05f * s, 0.25f * s), Quaternion.Euler(0f, yawT + 40f, 0f), new Vector3(1.7f, 1.5f, 1.7f) * s)
            });
            target.Add(new CombineInstance
            {
                mesh = leafMesh,
                transform = Matrix4x4.TRS(basePos + new Vector3(-0.55f * s, 4.15f * s, -0.3f * s), Quaternion.Euler(0f, yawT + 90f, 0f), new Vector3(1.5f, 1.35f, 1.5f) * s)
            });

            occupied.Add(new Vector3(x, z, 2.4f));
            placed++;
        }

        GameObject trunksGo = CreateCombinedMesh("TreeTrunks", trunks, matTrunk);
        if (trunksGo != null)
        {
            foreach (Vector3 c in trunkCenters)
            {
                CapsuleCollider cc = trunksGo.AddComponent<CapsuleCollider>();
                cc.center = c;
                cc.radius = 0.28f;
                cc.height = 3.2f;
                cc.direction = 1;
            }
        }
        CreateCombinedMesh("LeavesA", leavesA, matLeafA);
        CreateCombinedMesh("LeavesB", leavesB, matLeafB);
    }

    void ScatterRocks()
    {
        Mesh sphere = GetPrimitiveMesh(PrimitiveType.Sphere);
        List<CombineInstance> rocks = new List<CombineInstance>();
        int placed = 0, attempts = 0;
        while (placed < rockCount && attempts < rockCount * 20)
        {
            attempts++;
            float ang = Range(0f, Mathf.PI * 2f);
            float rad = Range(9f, mapSize * 0.36f);
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            float h = SampleHeight(x, z);
            if (h < 0.7f || !IsFree(x, z, 1.5f)) continue;

            Vector3 scale = new Vector3(Range(1.2f, 2.8f), Range(0.5f, 1.1f), Range(1.2f, 2.8f));
            Quaternion rot = Quaternion.Euler(Range(-10f, 10f), Range(0f, 360f), Range(-10f, 10f));
            rocks.Add(new CombineInstance
            {
                mesh = sphere,
                transform = Matrix4x4.TRS(new Vector3(x, h + scale.y * 0.15f, z), rot, scale)
            });
            occupied.Add(new Vector3(x, z, 1.6f));
            placed++;
        }
        CreateCombinedMesh("Rocks", rocks, matRock);
    }

    // ------------------------------------------------------------------ helpers

    GameObject CreateBoxLocal(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        if (!keepCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        return go;
    }

    Mesh GetPrimitiveMesh(PrimitiveType type)
    {
        GameObject temp = GameObject.CreatePrimitive(type);
        Mesh m = temp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(temp);
        return m;
    }

    GameObject CreateCombinedMesh(string name, List<CombineInstance> parts, Material mat)
    {
        if (parts == null || parts.Count == 0) return null;
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.CombineMeshes(parts.ToArray(), true, true);
        mesh.RecalculateBounds();

        GameObject go = new GameObject(name);
        go.transform.SetParent(propsRoot, false);
        go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    void EnsurePlayer()
    {
        if (FindObjectOfType<PlayerController>() != null) return;

        float sx = 0f, sz = -4f;
        float ground = SampleHeight(sx, sz);
        if (ground < 1.5f)
        {
            sx = 0f; sz = 0f;
            ground = SampleHeight(sx, sz);
        }
        Vector3 spawn = new Vector3(sx, ground + 0.15f, sz);

        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = spawn;
        player.transform.rotation = Quaternion.identity;

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        PlayerController pc = player.AddComponent<PlayerController>();
        pc.SpawnPoint = spawn;
    }

    void EnsureHUD()
    {
        if (FindObjectOfType<GameHUD>() == null)
            new GameObject("GameHUD").AddComponent<GameHUD>();
    }

    void ApplyPerformanceSettings()
    {
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 55f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = 2;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.pixelLightCount = 2;
        QualitySettings.lodBias = 0.8f;
    }

    float Range(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    int Next(int minInclusive, int maxExclusive)
    {
        return rng.Next(minInclusive, maxExclusive);
    }
}
