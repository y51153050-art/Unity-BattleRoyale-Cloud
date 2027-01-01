using UnityEngine;

/// <summary>
/// Procedural tactical soldier builder (Player_Soldier_LOD0 / Soldier_Rigged_FBX fallback).
/// Generates helmet, goggles, tactical plate carrier, ammo pouches, backpack, and articulated limbs.
/// </summary>
public static class Soldier_Rigged_LOD0
{
    public static Transform Build(Transform parent)
    {
        Transform root = new GameObject("Player_Soldier_LOD0").transform;
        root.SetParent(parent, false);

        Material camo = MakeMat(new Color(0.27f, 0.31f, 0.21f), 0.12f);
        Material vest = MakeMat(new Color(0.20f, 0.22f, 0.16f), 0.15f);
        Material pouch = MakeMat(new Color(0.32f, 0.30f, 0.20f), 0.10f);
        Material helmetMat = MakeMat(new Color(0.23f, 0.26f, 0.19f), 0.22f);
        Material visorMat = MakeMat(new Color(0.08f, 0.10f, 0.12f), 0.75f);
        Material skin = MakeMat(new Color(0.76f, 0.58f, 0.44f), 0.08f);
        Material boots = MakeMat(new Color(0.22f, 0.17f, 0.12f), 0.14f);

        // Pelvis & Legs
        Part(PrimitiveType.Cube, "Pelvis", root, new Vector3(0f, 0.90f, 0f), new Vector3(0.38f, 0.18f, 0.26f), camo);
        Part(PrimitiveType.Capsule, "Thigh_L", root, new Vector3(-0.14f, 0.64f, 0f), new Vector3(0.19f, 0.24f, 0.19f), camo);
        Part(PrimitiveType.Capsule, "Thigh_R", root, new Vector3(0.14f, 0.64f, 0f), new Vector3(0.19f, 0.24f, 0.19f), camo);
        Part(PrimitiveType.Capsule, "Shin_L", root, new Vector3(-0.14f, 0.30f, 0f), new Vector3(0.15f, 0.22f, 0.15f), camo);
        Part(PrimitiveType.Capsule, "Shin_R", root, new Vector3(0.14f, 0.30f, 0f), new Vector3(0.15f, 0.22f, 0.15f), camo);
        Part(PrimitiveType.Cube, "Boot_L", root, new Vector3(-0.14f, 0.08f, 0.05f), new Vector3(0.17f, 0.16f, 0.32f), boots);
        Part(PrimitiveType.Cube, "Boot_R", root, new Vector3(0.14f, 0.08f, 0.05f), new Vector3(0.17f, 0.16f, 0.32f), boots);

        // Torso & Plate Carrier
        Part(PrimitiveType.Capsule, "Torso", root, new Vector3(0f, 1.24f, 0f), new Vector3(0.42f, 0.30f, 0.28f), camo);
        Part(PrimitiveType.Cube, "PlateCarrier", root, new Vector3(0f, 1.26f, 0.02f), new Vector3(0.40f, 0.42f, 0.30f), vest);
        Part(PrimitiveType.Cube, "MagPouch_L", root, new Vector3(-0.10f, 1.15f, 0.18f), new Vector3(0.11f, 0.15f, 0.08f), pouch);
        Part(PrimitiveType.Cube, "MagPouch_R", root, new Vector3(0.10f, 1.15f, 0.18f), new Vector3(0.11f, 0.15f, 0.08f), pouch);
        Part(PrimitiveType.Cube, "TacticalPack", root, new Vector3(0f, 1.26f, -0.22f), new Vector3(0.34f, 0.42f, 0.18f), pouch);

        // Arms
        Part(PrimitiveType.Capsule, "Arm_L", root, new Vector3(-0.30f, 1.24f, 0.08f), new Vector3(0.15f, 0.30f, 0.15f), camo, Quaternion.Euler(34f, 0f, 10f));
        Part(PrimitiveType.Capsule, "Arm_R", root, new Vector3(0.30f, 1.24f, 0.08f), new Vector3(0.15f, 0.30f, 0.15f), camo, Quaternion.Euler(34f, 0f, -10f));

        // Head + Tactical Helmet + Goggles
        Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.66f, 0.01f), new Vector3(0.24f, 0.27f, 0.25f), skin);
        Part(PrimitiveType.Sphere, "Helmet", root, new Vector3(0f, 1.73f, 0f), new Vector3(0.30f, 0.24f, 0.31f), helmetMat);
        Part(PrimitiveType.Cube, "Goggles", root, new Vector3(0f, 1.72f, 0.13f), new Vector3(0.22f, 0.07f, 0.08f), visorMat);

        return root;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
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
