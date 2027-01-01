using UnityEngine;

/// <summary>
/// Procedural builders for all tactical environment assets:
/// Military_Shack_Weathered, Warehouse_Corrugated_Roof,
/// Shipping_Container_Blue_Rust, Shipping_Container_Red_Rust,
/// Sandbags_Barricade_Group, Wood_Loot_Crate_Set,
/// Palm_Tree_Cluster_LOD, and Watchtower_Military.
/// </summary>
public static class Tactical_Environment_Assets
{
    public static GameObject BuildShippingContainer(Transform parent, Vector3 pos, float yaw, bool isRed)
    {
        string name = isRed ? "Shipping_Container_Red_Rust" : "Shipping_Container_Blue_Rust";
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Color baseCol = isRed ? new Color(0.54f, 0.20f, 0.16f) : new Color(0.18f, 0.31f, 0.44f);
        Material mat = MakeMat(baseCol, 0.25f);
        Material rust = MakeMat(new Color(0.36f, 0.20f, 0.12f), 0.15f);

        Box("Hull", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(2.45f, 2.6f, 6.05f), mat, true);
        for (int i = -5; i <= 5; i++)
            Box("Rib_" + i, root.transform, new Vector3(0f, 1.3f, i * 0.52f), new Vector3(2.52f, 2.52f, 0.08f), rust, false);
        return root;
    }

    public static GameObject BuildMilitaryShack(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Military_Shack_Weathered");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material wall = MakeMat(new Color(0.45f, 0.42f, 0.36f), 0.15f);
        Material roof = MakeMat(new Color(0.36f, 0.32f, 0.28f), 0.22f);
        Box("Walls", root.transform, new Vector3(0f, 1.5f, 0f), new Vector3(5.2f, 3.0f, 4.4f), wall, true);
        GameObject r = Box("CorrugatedRoof", root.transform, new Vector3(0f, 3.15f, 0f), new Vector3(5.7f, 0.18f, 4.9f), roof, true);
        r.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
        return root;
    }

    public static GameObject BuildWarehouse(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Warehouse_Corrugated_Roof");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material metal = MakeMat(new Color(0.48f, 0.50f, 0.50f), 0.28f);
        Material dark = MakeMat(new Color(0.14f, 0.15f, 0.16f), 0.15f);
        Box("Body", root.transform, new Vector3(0f, 2.4f, 0f), new Vector3(10.5f, 4.8f, 8.2f), metal, true);
        Box("DoorOpening", root.transform, new Vector3(0f, 1.6f, 4.12f), new Vector3(3.2f, 3.2f, 0.12f), dark, false);
        GameObject roofL = Box("RoofL", root.transform, new Vector3(-2.65f, 5.1f, 0f), new Vector3(5.8f, 0.2f, 8.8f), metal, true);
        roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
        GameObject roofR = Box("RoofR", root.transform, new Vector3(2.65f, 5.1f, 0f), new Vector3(5.8f, 0.2f, 8.8f), metal, true);
        roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        return root;
    }

    public static GameObject BuildSandbags(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Sandbags_Barricade_Group");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material bag = MakeMat(new Color(0.58f, 0.52f, 0.38f), 0.06f);
        for (int row = 0; row < 3; row++)
        {
            for (int col = -2; col <= 2; col++)
            {
                Box("Bag_" + row + "_" + col, root.transform,
                    new Vector3(col * 0.65f + (row % 2) * 0.2f, 0.18f + row * 0.28f, 0f),
                    new Vector3(0.62f, 0.26f, 0.42f), bag, row == 0 && col == 0);
            }
        }
        return root;
    }

    public static GameObject BuildWoodLootCrate(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Wood_Loot_Crate_Set");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material wood = MakeMat(new Color(0.49f, 0.37f, 0.22f), 0.08f);
        Material trim = MakeMat(new Color(0.32f, 0.24f, 0.14f), 0.08f);
        Box("CrateBody", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.90f, 0.95f), wood, true);
        Box("CrateTrimTop", root.transform, new Vector3(0f, 0.88f, 0f), new Vector3(1.02f, 0.08f, 1.02f), trim, false);
        return root;
    }

    public static GameObject BuildPalmTree(Transform parent, Vector3 pos, float scale = 1f)
    {
        GameObject root = new GameObject("Palm_Tree_Cluster_LOD");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        Material trunk = MakeMat(new Color(0.38f, 0.28f, 0.18f), 0.05f);
        Material frond = MakeMat(new Color(0.24f, 0.44f, 0.16f), 0.08f);

        GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cyl.name = "Trunk";
        cyl.transform.SetParent(root.transform, false);
        cyl.transform.localPosition = new Vector3(0f, 3.2f * scale, 0f);
        cyl.transform.localScale = new Vector3(0.32f * scale, 3.2f * scale, 0.32f * scale);
        cyl.GetComponent<Renderer>().sharedMaterial = trunk;

        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            GameObject leaf = Box("Frond_" + i, root.transform,
                new Vector3(0f, 6.2f * scale, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 1.3f * scale),
                new Vector3(0.55f * scale, 0.08f * scale, 2.6f * scale), frond, false);
            leaf.transform.localRotation = Quaternion.Euler(18f, a, 0f);
        }
        return root;
    }

    public static GameObject BuildWatchtower(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Watchtower_Military");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material wood = MakeMat(new Color(0.34f, 0.28f, 0.20f), 0.1f);
        Material roof = MakeMat(new Color(0.28f, 0.26f, 0.22f), 0.2f);
        float[] sx = { -1.2f, 1.2f };
        foreach (float x in sx)
            foreach (float z in sx)
                Box("Leg", root.transform, new Vector3(x, 3.5f, z), new Vector3(0.24f, 7.0f, 0.24f), wood, true);

        Box("Platform", root.transform, new Vector3(0f, 6.8f, 0f), new Vector3(3.2f, 0.22f, 3.2f), wood, true);
        Box("Roof", root.transform, new Vector3(0f, 9.2f, 0f), new Vector3(3.6f, 0.25f, 3.6f), roof, true);
        return root;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    static Material MakeMat(Color color, float smoothness)
    {
        Shader sh = Shader.Find("Custom/URP_Lit_Detail_Normal")
                 ?? Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard");
        Material m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
}
