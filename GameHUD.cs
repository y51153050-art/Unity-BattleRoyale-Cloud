using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime-built Battle Royale HUD: HP bar, ammo counter, dynamic crosshair,
/// compass, kills counter and a circular live minimap. Uses only built-in UI
/// components and procedurally generated sprites (no prefabs / textures needed).
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Minimap")]
    public float minimapWorldRadius = 26f;
    public int minimapResolution = 160;

    PlayerController player;
    Camera minimapCamera;
    RenderTexture minimapRT;

    Image hpFill;
    Text hpText;
    Text ammoText;
    Text reloadText;
    Text killsText;
    Text compassText;
    RectTransform crosshairRoot;
    RectTransform[] crosshair;
    RectTransform mapArrow;

    float hpShown = 1f;

    static Font cachedFont;
    static Sprite circleSprite;
    static Sprite roundedSprite;
    static Sprite arrowSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindObjectOfType<GameHUD>() == null)
            new GameObject("GameHUD").AddComponent<GameHUD>();
    }

    void Start()
    {
        InitResources();
        BuildMinimapCamera();
        BuildCanvas();
    }

    void OnDestroy()
    {
        if (minimapRT != null)
        {
            minimapRT.Release();
            Destroy(minimapRT);
        }
    }

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.GetComponent<PlayerController>();
        }
        if (player == null) return;

        UpdateHealth();
        UpdateCombat();
        UpdateCrosshair();
        UpdateMinimap();
    }

    void UpdateHealth()
    {
        float target = Mathf.Clamp01(player.health / Mathf.Max(1f, player.maxHealth));
        hpShown = Mathf.Lerp(hpShown, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
        if (hpFill != null)
        {
            hpFill.fillAmount = hpShown;
            hpFill.color = Color.Lerp(new Color(0.86f, 0.22f, 0.18f), new Color(0.30f, 0.82f, 0.32f),
                                      Mathf.InverseLerp(0.15f, 0.45f, hpShown));
        }
        if (hpText != null)
            hpText.text = "HP: " + Mathf.CeilToInt(player.health) + "/" + Mathf.RoundToInt(player.maxHealth);
    }

    void UpdateCombat()
    {
        if (ammoText != null)
            ammoText.text = player.currentAmmo + " / " + player.reserveAmmo;

        if (reloadText != null)
        {
            reloadText.enabled = player.IsReloading;
            if (player.IsReloading)
                reloadText.text = "RELOADING " + Mathf.RoundToInt(player.ReloadProgress * 100f) + "%";
        }

        if (killsText != null)
            killsText.text = "ALIVE: 40  |  KILLS: " + player.Kills;

        if (compassText != null)
        {
            float heading = Mathf.Repeat(player.transform.eulerAngles.y, 360f);
            compassText.text = Cardinal(heading) + "  " + Mathf.RoundToInt(heading) + "°";
        }
    }

    void UpdateCrosshair()
    {
        if (crosshairRoot == null || crosshair == null) return;
        float gap = 5f + player.CurrentSpread * 4f;
        crosshair[0].anchoredPosition = new Vector2(0f, gap);
        crosshair[1].anchoredPosition = new Vector2(0f, -gap);
        crosshair[2].anchoredPosition = new Vector2(-gap, 0f);
        crosshair[3].anchoredPosition = new Vector2(gap, 0f);
    }

    void UpdateMinimap()
    {
        if (minimapCamera == null) return;
        Vector3 p = player.transform.position;
        minimapCamera.transform.position = new Vector3(p.x, p.y + 55f, p.z);
        minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        if (mapArrow != null)
            mapArrow.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
    }

    static string Cardinal(float heading)
    {
        string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        int i = Mathf.RoundToInt(heading / 45f) % 8;
        return dirs[(i + 8) % 8];
    }

    void BuildMinimapCamera()
    {
        minimapRT = new RenderTexture(minimapResolution, minimapResolution, 16, RenderTextureFormat.Default);
        minimapRT.name = "MinimapRT";
        minimapRT.filterMode = FilterMode.Bilinear;
        minimapRT.Create();

        GameObject camGo = new GameObject("MinimapCamera");
        camGo.transform.SetParent(transform, false);
        minimapCamera = camGo.AddComponent<Camera>();
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = minimapWorldRadius;
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = new Color(0.10f, 0.22f, 0.15f, 1f);
        minimapCamera.cullingMask = ~((1 << 5) | (1 << 8));
        minimapCamera.nearClipPlane = 0.5f;
        minimapCamera.farClipPlane = 120f;
        minimapCamera.depth = -5;
        minimapCamera.targetTexture = minimapRT;
        minimapCamera.allowMSAA = false;
        minimapCamera.allowHDR = false;
        camGo.transform.position = new Vector3(0f, 55f, 0f);
        camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void BuildCanvas()
    {
        GameObject canvasGo = new GameObject("HUDCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        // ---------------------------------------------------------- HP panel
        RectTransform hpPanel = NewRect("HPPanel", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(340f, 68f));
        AddImage(hpPanel, new Color(0.04f, 0.05f, 0.07f, 0.55f), roundedSprite, true);

        RectTransform avatar = NewRect("Avatar", hpPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -9f), new Vector2(50f, 50f));
        AddImage(avatar, new Color(0.30f, 0.38f, 0.27f, 1f), roundedSprite, true);
        RectTransform avatarTxt = NewRect("AvatarTxt", avatar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));
        AddText(avatarTxt, "P1", 18, TextAnchor.MiddleCenter, new Color(0.92f, 0.95f, 0.88f), FontStyle.Bold);

        RectTransform hpTxt = NewRect("HPText", hpPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -8f), new Vector2(260f, 24f));
        hpText = AddText(hpTxt, "HP: 200/200", 18, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
        AddShadow(hpTxt);

        RectTransform hpBg = NewRect("HPBarBg", hpPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -37f), new Vector2(260f, 19f));
        AddImage(hpBg, new Color(0f, 0f, 0f, 0.65f), roundedSprite, true);

        RectTransform fillRt = NewRect("HPFill", hpBg, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(254f, 13f));
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = new Vector2(3f, 3f);
        fillRt.offsetMax = new Vector2(-3f, -3f);
        hpFill = fillRt.gameObject.AddComponent<Image>();
        hpFill.sprite = roundedSprite;
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        hpFill.fillAmount = 1f;
        hpFill.color = new Color(0.30f, 0.82f, 0.32f, 1f);
        hpFill.raycastTarget = false;

        // ---------------------------------------------------------- compass (top-center)
        RectTransform compassRt = NewRect("Compass", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(360f, 32f));
        AddImage(compassRt, new Color(0.04f, 0.05f, 0.07f, 0.45f), roundedSprite, true);
        RectTransform compassTxt = NewRect("CompassText", compassRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 32f));
        compassText = AddText(compassTxt, "N  0°", 17, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.95f), FontStyle.Bold);
        AddShadow(compassTxt);

        // ---------------------------------------------------------- minimap (top-right)
        float mmSize = 170f;
        RectTransform mmRoot = NewRect("Minimap", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(mmSize, mmSize));
        AddImage(mmRoot, new Color(0.07f, 0.09f, 0.11f, 0.9f), circleSprite);

        RectTransform maskRt = NewRect("MinimapMask", mmRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(mmSize - 12f, mmSize - 12f));
        Image maskImg = AddImage(maskRt, Color.white, circleSprite);
        maskImg.raycastTarget = false;
        Mask mask = maskRt.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        RectTransform rawRt = NewRect("MinimapView", maskRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(mmSize - 12f, mmSize - 12f));
        RawImage raw = rawRt.gameObject.AddComponent<RawImage>();
        raw.texture = minimapRT;
        raw.raycastTarget = false;

        RectTransform arrowRt = NewRect("PlayerArrow", maskRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 26f));
        AddImage(arrowRt, new Color(1f, 1f, 1f, 0.97f), arrowSprite);
        AddShadow(arrowRt);
        mapArrow = arrowRt;

        RectTransform killsRt = NewRect("KillsText", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f - mmSize - 6f), new Vector2(320f, 28f));
        killsText = AddText(killsRt, "ALIVE: 40  |  KILLS: 0", 16, TextAnchor.UpperRight, Color.white, FontStyle.Bold);
        AddShadow(killsRt);

        // ---------------------------------------------------------- ammo (bottom-right)
        RectTransform ammoRt = NewRect("AmmoPanel", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 20f), new Vector2(300f, 86f));
        AddImage(ammoRt, new Color(0.04f, 0.05f, 0.07f, 0.55f), roundedSprite, true);

        RectTransform ammoTxt = NewRect("AmmoText", ammoRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -6f), new Vector2(272f, 40f));
        ammoText = AddText(ammoTxt, "30 / 150", 31, TextAnchor.MiddleRight, Color.white, FontStyle.Bold);
        AddShadow(ammoTxt);

        RectTransform weaponTxt = NewRect("WeaponName", ammoRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 9f), new Vector2(200f, 24f));
        AddText(weaponTxt, "AR-15  •  AUTO", 13, TextAnchor.LowerLeft, new Color(0.82f, 0.86f, 0.9f, 0.9f), FontStyle.Bold);

        RectTransform reloadRt = NewRect("ReloadText", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 112f), new Vector2(320f, 26f));
        reloadText = AddText(reloadRt, "RELOADING 0%", 16, TextAnchor.MiddleRight, new Color(1f, 0.78f, 0.3f, 1f), FontStyle.Bold);
        AddShadow(reloadRt);
        reloadText.enabled = false;

        // ---------------------------------------------------------- crosshair (center)
        crosshairRoot = NewRect("Crosshair", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 1f));
        crosshair = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            Vector2 size = i < 2 ? new Vector2(3f, 12f) : new Vector2(12f, 3f);
            RectTransform line = NewRect("Line" + i, crosshairRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            AddImage(line, new Color(1f, 1f, 1f, 0.92f));
            AddShadow(line);
            crosshair[i] = line;
        }
        RectTransform dot = NewRect("Dot", crosshairRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
        AddImage(dot, new Color(1f, 1f, 1f, 0.95f));
        AddShadow(dot);
    }

    // ------------------------------------------------------------------ UI helpers

    static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image AddImage(RectTransform rt, Color color, Sprite sprite = null, bool sliced = false)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null)
        {
            img.sprite = sprite;
            if (sliced) img.type = Image.Type.Sliced;
        }
        return img;
    }

    static Text AddText(RectTransform rt, string text, int size, TextAnchor align, Color color, FontStyle style = FontStyle.Normal)
    {
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = GetUIFont();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void AddShadow(RectTransform rt)
    {
        Shadow sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
    }

    static Font GetUIFont()
    {
        if (cachedFont != null) return cachedFont;
        try { cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (cachedFont == null)
        {
            try { cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        return cachedFont;
    }

    // ------------------------------------------------------------------ procedural sprites

    static void InitResources()
    {
        if (circleSprite == null) circleSprite = MakeCircleSprite(64);
        if (roundedSprite == null) roundedSprite = MakeRoundedSprite(32, 7);
        if (arrowSprite == null) arrowSprite = MakeArrowSprite(48);
    }

    static Texture2D NewTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }

    static Sprite MakeCircleSprite(int size)
    {
        Texture2D tex = NewTexture(size);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float r = c - 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c;
                float dy = y + 0.5f - c;
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeRoundedSprite(int size, float radius)
    {
        Texture2D tex = NewTexture(size);
        Color[] px = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float ox = Mathf.Max(qx, 0f);
                float oy = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10f, 10f, 10f, 10f));
    }

    static Sprite MakeArrowSprite(int size)
    {
        Texture2D tex = NewTexture(size);
        Color[] px = new Color[size * size];
        Vector2 a = new Vector2(size * 0.5f, size * 0.94f);
        Vector2 b = new Vector2(size * 0.10f, size * 0.08f);
        Vector2 c = new Vector2(size * 0.90f, size * 0.08f);
        Vector2 notch = new Vector2(size * 0.5f, size * 0.32f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool inside = InTriangle(p, a, b, notch) || InTriangle(p, a, notch, c);
                px[y * size + x] = new Color(1f, 1f, 1f, inside ? 1f : 0f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Side(p, a, b);
        float d2 = Side(p, b, c);
        float d3 = Side(p, c, a);
        bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
        return !(hasNeg && hasPos);
    }

    static float Side(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
