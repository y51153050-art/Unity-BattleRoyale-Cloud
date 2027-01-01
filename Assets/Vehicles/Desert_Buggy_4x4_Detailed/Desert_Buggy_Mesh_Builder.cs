using UnityEngine;

/// <summary>
/// Procedural Desert Buggy 4x4 builder (chassis, rollcage, 4 off-road tires,
/// rear spare tire, and roof light bar).
/// </summary>
public static class Desert_Buggy_Mesh_Builder
{
    public static Transform Build(Transform parent, out Transform[] wheels)
    {
        Transform root = new GameObject("Desert_Buggy_4x4_Detailed").transform;
        root.SetParent(parent, false);

        Material frame = MakeMat(new Color(0.28f, 0.26f, 0.20f), 0.35f);
        Material tire = MakeMat(new Color(0.10f, 0.10f, 0.10f), 0.15f);
        Material seat = MakeMat(new Color(0.18f, 0.16f, 0.14f), 0.10f);
        Material lightBar = MakeMat(new Color(0.95f, 0.92f, 0.78f), 0.85f);

        Part(PrimitiveType.Cube, "Chassis", root, new Vector3(0f, 0.55f, 0f), new Vector3(1.55f, 0.35f, 3.3f), frame);
        Part(PrimitiveType.Cube, "RollcageTop", root, new Vector3(0f, 1.55f, -0.15f), new Vector3(1.3f, 0.08f, 1.8f), frame);
        Part(PrimitiveType.Cube, "Seat_Driver", root, new Vector3(-0.36f, 0.88f, -0.15f), new Vector3(0.45f, 0.55f, 0.5f), seat);
        Part(PrimitiveType.Cube, "Seat_Pass", root, new Vector3(0.36f, 0.88f, -0.15f), new Vector3(0.45f, 0.55f, 0.5f), seat);
        Part(PrimitiveType.Cube, "RoofLights", root, new Vector3(0f, 1.66f, 0.65f), new Vector3(1.05f, 0.14f, 0.14f), lightBar);

        Vector3[] wheelPos = {
            new Vector3(-0.95f, 0.42f, 1.25f),
            new Vector3(0.95f, 0.42f, 1.25f),
            new Vector3(-0.95f, 0.42f, -1.25f),
            new Vector3(0.95f, 0.42f, -1.25f)
        };
        wheels = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject w = Part(PrimitiveType.Cylinder, "Wheel_" + i, root, wheelPos[i], new Vector3(0.84f, 0.28f, 0.84f), tire, Quaternion.Euler(0f, 0f, 90f));
            wheels[i] = w.transform;
        }

        // Rear spare tire
        Part(PrimitiveType.Cylinder, "SpareTire", root, new Vector3(0f, 1.05f, -1.65f), new Vector3(0.76f, 0.24f, 0.76f), tire, Quaternion.Euler(65f, 0f, 90f));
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
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.Destroy(go.GetComponent<Collider>());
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
