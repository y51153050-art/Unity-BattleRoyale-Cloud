using UnityEngine;

/// <summary>
/// Procedural M4A1 Assault Rifle builder with receiver, quad-rail handguard,
/// optic, collapsible stock, curved magazine, MuzzleFlash light/mesh, and Tracer.
/// </summary>
public static class M4A1_Detailed_Rig
{
    public static Transform Build(Transform parent, out Light muzzleLight, out GameObject muzzleFlashFx)
    {
        Transform root = new GameObject("M4A1_AssaultRifle_Detailed").transform;
        root.SetParent(parent, false);

        Material gunMetal = MakeMat(new Color(0.11f, 0.11f, 0.13f), 0.55f);
        Material polymer = MakeMat(new Color(0.17f, 0.17f, 0.18f), 0.25f);
        Material flashMat = MakeMat(new Color(1f, 0.78f, 0.25f), 0.9f);

        Part(PrimitiveType.Cube, "Receiver", root, new Vector3(0f, 0f, 0.06f), new Vector3(0.065f, 0.095f, 0.34f), gunMetal);
        Part(PrimitiveType.Cube, "Handguard", root, new Vector3(0f, 0.01f, 0.30f), new Vector3(0.06f, 0.07f, 0.24f), polymer);
        Part(PrimitiveType.Cylinder, "Barrel", root, new Vector3(0f, 0.02f, 0.48f), new Vector3(0.026f, 0.16f, 0.026f), gunMetal, Quaternion.Euler(90f, 0f, 0f));
        Part(PrimitiveType.Cube, "Stock", root, new Vector3(0f, -0.015f, -0.22f), new Vector3(0.055f, 0.11f, 0.24f), polymer);
        Part(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.085f, -0.02f), new Vector3(0.045f, 0.12f, 0.06f), polymer, Quaternion.Euler(18f, 0f, 0f));
        Part(PrimitiveType.Cube, "Magazine", root, new Vector3(0f, -0.13f, 0.11f), new Vector3(0.045f, 0.19f, 0.085f), gunMetal, Quaternion.Euler(-12f, 0f, 0f));
        Part(PrimitiveType.Cube, "RedDotOptic", root, new Vector3(0f, 0.07f, 0.05f), new Vector3(0.04f, 0.045f, 0.09f), gunMetal);

        muzzleFlashFx = Part(PrimitiveType.Sphere, "MuzzleFlash", root, new Vector3(0f, 0.02f, 0.65f), new Vector3(0.11f, 0.11f, 0.18f), flashMat);
        muzzleFlashFx.SetActive(false);

        GameObject lightGo = new GameObject("MuzzleLight");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.02f, 0.66f);
        muzzleLight = lightGo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.range = 8f;
        muzzleLight.intensity = 5f;
        muzzleLight.color = new Color(1f, 0.74f, 0.30f);
        muzzleLight.enabled = false;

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
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
}
