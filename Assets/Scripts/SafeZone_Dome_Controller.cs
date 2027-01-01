using UnityEngine;

/// <summary>
/// Controls the shrinking Battle Royale SafeZone Fresnel dome and applies
/// periodic damage to players outside the safe radius.
/// </summary>
public class SafeZone_Dome_Controller : MonoBehaviour
{
    [Header("Zone Settings")]
    public float initialRadius = 110f;
    public float minimumRadius = 12f;
    public float shrinkSpeed = 1.6f;
    public float damagePerSecond = 6f;
    public float domeHeight = 90f;

    public float CurrentRadius { get; private set; }
    Transform domeVisual;
    PlayerController player;

    void Start()
    {
        CurrentRadius = initialRadius;
        BuildDomeVisual();
    }

    void Update()
    {
        CurrentRadius = Mathf.Max(minimumRadius, CurrentRadius - shrinkSpeed * Time.deltaTime);

        if (domeVisual != null)
            domeVisual.localScale = new Vector3(CurrentRadius * 2f, domeHeight * 2f, CurrentRadius * 2f);

        if (player == null)
            player = FindObjectOfType<PlayerController>();

        if (player != null)
        {
            Vector2 p = new Vector2(player.transform.position.x, player.transform.position.z);
            Vector2 c = new Vector2(transform.position.x, transform.position.z);
            if (Vector2.Distance(p, c) > CurrentRadius)
                player.TakeDamage(damagePerSecond * Time.deltaTime);
        }
    }

    void BuildDomeVisual()
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "SafeZone_Dome_Visual";
        sphere.transform.SetParent(transform, false);
        Destroy(sphere.GetComponent<Collider>());

        Shader sh = Shader.Find("Custom/SafeZone_Fresnel_Dome") ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.35f, 0.55f, 0.95f, 0.14f));
        if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.58f, 0.46f, 1.0f, 0.85f));
        sphere.GetComponent<Renderer>().sharedMaterial = mat;

        domeVisual = sphere.transform;
        domeVisual.localScale = new Vector3(CurrentRadius * 2f, domeHeight * 2f, CurrentRadius * 2f);
    }
}
