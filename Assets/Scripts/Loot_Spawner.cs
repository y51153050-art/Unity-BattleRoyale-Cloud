using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scatters interactive Loot Supply Crates across the map and lets the player
/// press [E] to collect M4A1 ammo, armor, and medkits.
/// </summary>
public class Loot_Spawner : MonoBehaviour
{
    public int crateCount = 18;
    public float spawnRadius = 85f;
    public float interactRange = 3.2f;

    readonly List<Transform> activeCrates = new List<Transform>();
    PlayerController player;
    GameHUD hud;

    void Start()
    {
        MapGenerator map = FindObjectOfType<MapGenerator>();
        for (int i = 0; i < crateCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(8f, spawnRadius);
            float x = Mathf.Cos(angle) * dist;
            float z = Mathf.Sin(angle) * dist;
            float y = map != null ? map.SampleHeight(x, z) : 0f;

            GameObject crate = Tactical_Environment_Assets.BuildWoodLootCrate(transform, new Vector3(x, y, z), Random.Range(0f, 360f));
            crate.name = "Loot_Supply_Crate_" + i;
            activeCrates.Add(crate.transform);
        }
    }

    void Update()
    {
        if (player == null) player = FindObjectOfType<PlayerController>();
        if (hud == null) hud = FindObjectOfType<GameHUD>();
        if (player == null) return;

        Transform nearest = null;
        float bestDist = interactRange;
        for (int i = activeCrates.Count - 1; i >= 0; i--)
        {
            if (activeCrates[i] == null) { activeCrates.RemoveAt(i); continue; }
            float d = Vector3.Distance(player.transform.position, activeCrates[i].position);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = activeCrates[i];
            }
        }

        if (hud != null)
            hud.SetInteractionPrompt("[E] LOOT CRATE", nearest != null);

        if (nearest != null && Input.GetKeyDown(KeyCode.E))
        {
            player.reserveAmmo += 60;
            player.Heal(40f);
            if (hud != null)
            {
                hud.AddArmor(25f);
                hud.SetInteractionPrompt("", false);
            }
            activeCrates.Remove(nearest);
            Destroy(nearest.gameObject);
        }
    }
}
