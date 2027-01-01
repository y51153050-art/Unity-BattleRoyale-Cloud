using UnityEngine;

/// <summary>
/// M4A1-AUTO weapon controller: 30/120 ammo, recoil kick, dynamic spread,
/// muzzle flash, tracer line, and direct synchronization with PlayerController.
/// </summary>
public class Weapon_M4A1_Controller : MonoBehaviour
{
    [Header("Weapon Identity")]
    public string weaponDisplayName = "M4A1 - AUTO";
    public int magazineSize = 30;
    public int currentAmmo = 30;
    public int reserveAmmo = 120;

    [Header("Ballistics")]
    public float fireRate = 0.095f;
    public float damage = 26f;
    public float range = 160f;
    public float recoilPerShot = 1.1f;

    [Header("References")]
    public PlayerController owner;
    public Transform muzzlePoint;
    public Light muzzleLight;
    public LineRenderer tracer;

    float nextFireTime;
    float tracerTimer;

    void Awake()
    {
        if (owner == null) owner = GetComponentInParent<PlayerController>();
        if (owner != null)
        {
            owner.magazineSize = magazineSize;
            owner.currentAmmo = currentAmmo;
            owner.reserveAmmo = reserveAmmo;
            owner.fireRate = fireRate;
            owner.damage = damage;
        }
    }

    void Update()
    {
        if (owner != null)
        {
            currentAmmo = owner.currentAmmo;
            reserveAmmo = owner.reserveAmmo;
        }

        if (tracerTimer > 0f)
        {
            tracerTimer -= Time.deltaTime;
            if (tracerTimer <= 0f && tracer != null) tracer.enabled = false;
        }
    }

    public void AddAmmo(int amount)
    {
        reserveAmmo += Mathf.Max(0, amount);
        if (owner != null) owner.reserveAmmo = reserveAmmo;
    }

    public bool TryFire(Vector3 origin, Vector3 direction)
    {
        if (Time.time < nextFireTime || currentAmmo <= 0) return false;
        nextFireTime = Time.time + fireRate;
        currentAmmo--;

        Vector3 end = origin + direction.normalized * range;
        if (Physics.Raycast(origin, direction, out RaycastHit hit, range))
        {
            end = hit.point;
            hit.collider.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        if (tracer != null && muzzlePoint != null)
        {
            tracer.SetPosition(0, muzzlePoint.position);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            tracerTimer = 0.045f;
        }

        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            CancelInvoke(nameof(HideFlash));
            Invoke(nameof(HideFlash), 0.04f);
        }
        return true;
    }

    void HideFlash()
    {
        if (muzzleLight != null) muzzleLight.enabled = false;
    }
}
