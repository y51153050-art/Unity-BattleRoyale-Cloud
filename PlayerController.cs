using UnityEngine;

/// <summary>
/// Third-person Battle Royale controller (Free Fire inspired, lightweight).
/// Camera-relative movement, sprint, jump, aim (ADS), automatic fire, reload,
/// recoil, dynamic spread + fallback low-poly soldier visuals and camera rig
/// so the script works in an empty scene with no external assets.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4.6f;
    public float sprintSpeed = 7.4f;
    public float aimMoveSpeed = 2.6f;
    public float jumpHeight = 1.35f;
    public float gravity = -20f;
    public float turnSmooth = 14f;

    [Header("Camera")]
    public float cameraDistance = 4.4f;
    public float aimCameraDistance = 2.3f;
    public float cameraHeight = 1.62f;
    public float shoulderOffset = 0.62f;
    public float mouseSensitivity = 2.1f;
    public float aimSensitivity = 1.25f;
    public float minPitch = -35f;
    public float maxPitch = 65f;
    public float baseFov = 62f;
    public float aimFov = 46f;

    [Header("Combat")]
    public int magazineSize = 30;
    public int currentAmmo = 30;
    public int reserveAmmo = 150;
    public float fireRate = 0.105f;
    public float damage = 24f;
    public float range = 140f;
    public float reloadTime = 1.9f;
    public float hipSpread = 1.5f;
    public float aimSpread = 0.25f;
    public float movementSpreadPenalty = 0.9f;

    [Header("Health")]
    public float maxHealth = 200f;
    public float health = 200f;

    // Read by GameHUD
    public bool IsAiming { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsReloading { get; private set; }
    public float ReloadProgress { get; private set; }
    public int Kills { get; private set; }
    public float CurrentSpread { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 SpawnPoint { get; set; }

    const int PlayerLayer = 8;

    CharacterController controller;
    Camera playerCamera;
    Transform visualRoot;
    Transform gunPivot;
    Light muzzleLight;
    LineRenderer tracer;

    Vector3 worldVelocity;
    Vector3 gunHomePos = new Vector3(0.32f, 1.26f, 0.30f);
    Vector3 gunAimPos = new Vector3(0.10f, 1.43f, 0.34f);

    float yaw;
    float pitch = 12f;
    float verticalVelocity;
    float nextFireTime;
    float reloadTimer;
    float reloadDuration;
    float recoilOffset;
    float recoilReturnSpeed = 10f;
    float aimBlend;
    float currentSpeed;
    float gunKick;
    float tracerTimer;
    float lastShotTime = -10f;
    bool grounded;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 48f;

        SpawnPoint = transform.position;
        yaw = transform.eulerAngles.y;
        health = Mathf.Clamp(health, 1f, maxHealth);
        if (currentAmmo <= 0) currentAmmo = magazineSize;

        BuildFallbackVisual();
        BuildCameraRig();
        BuildGunVisual();
        BuildTracer();
        SetLayerRecursively(gameObject, PlayerLayer);
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        float dt = Time.deltaTime;
        HandleLook();
        HandleMovement(dt);
        HandleCombat(dt);
        UpdateTracer(dt);
        UpdateGunPose(dt);
    }

    void LateUpdate()
    {
        if (playerCamera == null) return;
        float dt = Time.deltaTime;

        recoilOffset = Mathf.Lerp(recoilOffset, 0f, 1f - Mathf.Exp(-recoilReturnSpeed * dt));

        float finalPitch = Mathf.Clamp(pitch - recoilOffset, minPitch - 6f, maxPitch + 6f);
        Quaternion rot = Quaternion.Euler(finalPitch, yaw, 0f);

        float dist = Mathf.Lerp(cameraDistance, aimCameraDistance, aimBlend);
        float side = Mathf.Lerp(shoulderOffset, shoulderOffset * 0.7f, aimBlend);
        Vector3 pivot = transform.position + Vector3.up * (cameraHeight + aimBlend * 0.14f);
        Vector3 desired = pivot - rot * Vector3.forward * dist + rot * Vector3.right * side;

        Vector3 dir = desired - pivot;
        float len = dir.magnitude;
        int camMask = ~((1 << 5) | (1 << PlayerLayer));
        if (len > 0.01f)
        {
            RaycastHit hit;
            if (Physics.SphereCast(pivot, 0.18f, dir / len, out hit, len, camMask, QueryTriggerInteraction.Ignore))
                desired = pivot + dir.normalized * Mathf.Max(0.45f, hit.distance - 0.05f);
        }

        Transform camT = playerCamera.transform;
        camT.position = Vector3.Lerp(camT.position, desired, 1f - Mathf.Exp(-24f * dt));
        camT.rotation = rot;
        playerCamera.fieldOfView = Mathf.Lerp(baseFov, aimFov, aimBlend);

        if (visualRoot != null)
        {
            float d = Vector3.Distance(camT.position, pivot);
            visualRoot.localScale = d < 0.85f ? Vector3.zero : Vector3.one;
        }
    }

    void HandleLook()
    {
        float sens = Mathf.Lerp(mouseSensitivity, aimSensitivity, aimBlend);
        yaw += Input.GetAxisRaw("Mouse X") * sens;
        pitch -= Input.GetAxisRaw("Mouse Y") * sens;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void HandleMovement(float dt)
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(h, 0f, v);
        if (input.sqrMagnitude > 1f) input.Normalize();

        bool wantsAim = Input.GetMouseButton(1) && !IsReloading;
        if (wantsAim != IsAiming) IsAiming = wantsAim;
        aimBlend = Mathf.MoveTowards(aimBlend, IsAiming ? 1f : 0f, dt * 6f);

        grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f) verticalVelocity = -2.5f;

        IsSprinting = Input.GetKey(KeyCode.LeftShift) && v > 0.1f && grounded
                      && !IsAiming && !IsReloading && Mathf.Abs(h) < 0.55f;

        float targetSpeed = walkSpeed;
        if (IsSprinting) targetSpeed = sprintSpeed;
        else if (IsAiming) targetSpeed = aimMoveSpeed;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, dt * 24f);

        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 moveDir = yawRot * new Vector3(input.x, 0f, input.z);

        if (Input.GetButtonDown("Jump") && grounded && !IsReloading)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * dt;
        controller.Move((moveDir * currentSpeed + Vector3.up * verticalVelocity) * dt);
        worldVelocity = moveDir * currentSpeed;
        Velocity = worldVelocity;
        grounded = controller.isGrounded;

        float targetYaw = yaw;
        bool shootingRecently = Time.time - lastShotTime < 0.6f;
        if (!IsAiming && !shootingRecently && moveDir.sqrMagnitude > 0.01f)
            targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
        float newYaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, 1f - Mathf.Exp(-turnSmooth * dt));
        transform.rotation = Quaternion.Euler(0f, newYaw, 0f);

        if (transform.position.y < -12f)
            Teleport(SpawnPoint + Vector3.up * 0.5f);
    }

    void HandleCombat(float dt)
    {
        if (IsReloading)
        {
            reloadTimer -= dt;
            ReloadProgress = 1f - Mathf.Clamp01(reloadTimer / Mathf.Max(0.01f, reloadDuration));
            if (reloadTimer <= 0f) FinishReload();
        }
        else if (Input.GetKeyDown(KeyCode.R))
        {
            StartReload();
        }

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime && !IsReloading)
        {
            if (currentAmmo > 0) Fire();
            else StartReload();
        }

        float moveFactor = Mathf.Clamp01(worldVelocity.magnitude / sprintSpeed);
        float targetSpread = Mathf.Lerp(hipSpread, aimSpread, aimBlend)
                             + moveFactor * movementSpreadPenalty
                             + (grounded ? 0f : 1.2f);
        CurrentSpread = Mathf.Lerp(CurrentSpread, targetSpread, 1f - Mathf.Exp(-10f * dt));
    }

    public void StartReload()
    {
        if (IsReloading || currentAmmo >= magazineSize || reserveAmmo <= 0) return;
        IsReloading = true;
        reloadTimer = reloadTime;
        reloadDuration = reloadTime;
        ReloadProgress = 0f;
        IsSprinting = false;
    }

    void FinishReload()
    {
        int need = magazineSize - currentAmmo;
        int take = Mathf.Min(need, reserveAmmo);
        currentAmmo += take;
        reserveAmmo -= take;
        IsReloading = false;
        ReloadProgress = 0f;
    }

    void Fire()
    {
        currentAmmo--;
        nextFireTime = Time.time + fireRate;
        lastShotTime = Time.time;

        Transform camT = playerCamera.transform;
        float spread = CurrentSpread;
        Vector3 dir = (camT.rotation * new Vector3(
            Random.Range(-spread, spread) * 0.01f,
            Random.Range(-spread, spread) * 0.01f,
            1f)).normalized;

        Vector3 origin = camT.position;
        int mask = ~((1 << 5) | (1 << PlayerLayer));
        Vector3 endPoint = origin + dir * range;

        RaycastHit hit;
        if (Physics.Raycast(origin, dir, out hit, range, mask, QueryTriggerInteraction.Ignore))
        {
            endPoint = hit.point;
            if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                hit.collider.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        Vector3 muzzle = camT.position + camT.forward * 0.5f + camT.right * 0.18f;
        if (gunPivot != null) muzzle = gunPivot.position + gunPivot.forward * 0.46f;
        ShowTracer(muzzle, endPoint);

        recoilOffset += Mathf.Lerp(1.15f, 0.65f, aimBlend);
        gunKick = 1f;
        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            CancelInvoke("DisableMuzzleLight");
            Invoke("DisableMuzzleLight", 0.045f);
        }

        if (currentAmmo <= 0 && reserveAmmo > 0) StartReload();
    }

    void DisableMuzzleLight()
    {
        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        verticalVelocity = 0f;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || health <= 0f) return;
        health = Mathf.Max(0f, health - amount);
        if (health <= 0f) Respawn();
    }

    public void Heal(float amount)
    {
        health = Mathf.Min(maxHealth, health + amount);
    }

    public void RegisterKill()
    {
        Kills++;
    }

    void Respawn()
    {
        health = maxHealth;
        currentAmmo = magazineSize;
        reserveAmmo = Mathf.Max(reserveAmmo, 30);
        IsReloading = false;
        IsAiming = false;
        Teleport(SpawnPoint + Vector3.up * 0.3f);
    }

    void UpdateTracer(float dt)
    {
        if (tracerTimer > 0f)
        {
            tracerTimer -= dt;
            if (tracerTimer <= 0f && tracer != null) tracer.enabled = false;
        }
    }

    void ShowTracer(Vector3 from, Vector3 to)
    {
        if (tracer == null) return;
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        tracerTimer = 0.045f;
    }

    void UpdateGunPose(float dt)
    {
        if (gunPivot == null) return;
        gunKick = Mathf.MoveTowards(gunKick, 0f, dt * 11f);
        Vector3 target = Vector3.Lerp(gunHomePos, gunAimPos, aimBlend);
        target.z -= gunKick * 0.075f;
        gunPivot.localPosition = Vector3.Lerp(gunPivot.localPosition, target, 1f - Mathf.Exp(-18f * dt));
        Quaternion targetRot = Quaternion.Euler(-3f - gunKick * 6f, 0f, 0f);
        gunPivot.localRotation = Quaternion.Slerp(gunPivot.localRotation, targetRot, 1f - Mathf.Exp(-18f * dt));
    }

    // ------------------------------------------------------------------ visuals

    void BuildFallbackVisual()
    {
        visualRoot = transform.Find("Visual");
        if (visualRoot != null) return;

        visualRoot = new GameObject("Visual").transform;
        visualRoot.SetParent(transform, false);

        Material shirt = MakeMat(new Color(0.24f, 0.30f, 0.21f));
        Material vest = MakeMat(new Color(0.15f, 0.18f, 0.15f));
        Material pants = MakeMat(new Color(0.36f, 0.35f, 0.26f));
        Material skin = MakeMat(new Color(0.85f, 0.67f, 0.53f));
        Material hair = MakeMat(new Color(0.11f, 0.09f, 0.07f));
        Material boots = MakeMat(new Color(0.14f, 0.12f, 0.10f));

        // Legs + boots
        AddPart(PrimitiveType.Capsule, "LegL", visualRoot, new Vector3(-0.17f, 0.48f, 0f), new Vector3(0.25f, 0.46f, 0.25f), pants);
        AddPart(PrimitiveType.Capsule, "LegR", visualRoot, new Vector3(0.17f, 0.48f, 0f), new Vector3(0.25f, 0.46f, 0.25f), pants);
        AddPart(PrimitiveType.Cube, "BootL", visualRoot, new Vector3(-0.17f, 0.08f, 0.06f), new Vector3(0.26f, 0.16f, 0.4f), boots);
        AddPart(PrimitiveType.Cube, "BootR", visualRoot, new Vector3(0.17f, 0.08f, 0.06f), new Vector3(0.26f, 0.16f, 0.4f), boots);

        // Torso + tactical vest + backpack
        AddPart(PrimitiveType.Capsule, "Torso", visualRoot, new Vector3(0f, 1.2f, 0f), new Vector3(0.6f, 0.42f, 0.38f), shirt);
        AddPart(PrimitiveType.Cube, "Vest", visualRoot, new Vector3(0f, 1.24f, 0.04f), new Vector3(0.52f, 0.48f, 0.36f), vest);
        AddPart(PrimitiveType.Cube, "Backpack", visualRoot, new Vector3(0f, 1.24f, -0.28f), new Vector3(0.44f, 0.52f, 0.26f), vest);

        // Arms
        AddPart(PrimitiveType.Capsule, "ArmL", visualRoot, new Vector3(-0.42f, 1.2f, 0.08f), new Vector3(0.2f, 0.38f, 0.2f), shirt, Quaternion.Euler(28f, 0f, 8f));
        AddPart(PrimitiveType.Capsule, "ArmR", visualRoot, new Vector3(0.42f, 1.2f, 0.08f), new Vector3(0.2f, 0.38f, 0.2f), shirt, Quaternion.Euler(28f, 0f, -8f));

        // Head + hair
        AddPart(PrimitiveType.Sphere, "Head", visualRoot, new Vector3(0f, 1.81f, 0.01f), new Vector3(0.36f, 0.38f, 0.36f), skin);
        AddPart(PrimitiveType.Sphere, "Hair", visualRoot, new Vector3(0f, 1.9f, -0.035f), new Vector3(0.39f, 0.3f, 0.39f), hair);
    }

    void BuildCameraRig()
    {
        GameObject camGo = new GameObject("PlayerCamera");
        camGo.tag = "MainCamera";
        playerCamera = camGo.AddComponent<Camera>();
        playerCamera.nearClipPlane = 0.12f;
        playerCamera.farClipPlane = 450f;
        playerCamera.fieldOfView = baseFov;
        playerCamera.cullingMask = ~(1 << 5);
        camGo.AddComponent<AudioListener>();

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        camGo.transform.position = transform.position + Vector3.up * cameraHeight
                                   - rot * Vector3.forward * cameraDistance
                                   + rot * Vector3.right * shoulderOffset;
        camGo.transform.rotation = rot;

        foreach (Camera c in FindObjectsOfType<Camera>())
            if (c != playerCamera && c.CompareTag("MainCamera")) c.enabled = false;
        foreach (AudioListener l in FindObjectsOfType<AudioListener>())
            if (l.gameObject != camGo) l.enabled = false;
    }

    void BuildGunVisual()
    {
        if (visualRoot == null) return;
        gunPivot = new GameObject("GunPivot").transform;
        gunPivot.SetParent(visualRoot, false);
        gunPivot.localPosition = gunHomePos;
        gunPivot.localRotation = Quaternion.Euler(-3f, 0f, 0f);

        Material metal = MakeMat(new Color(0.12f, 0.12f, 0.14f), 0.45f);
        Material grip = MakeMat(new Color(0.18f, 0.13f, 0.09f));

        AddPart(PrimitiveType.Cube, "Body", gunPivot, new Vector3(0f, 0f, 0.08f), new Vector3(0.075f, 0.11f, 0.52f), metal);
        AddPart(PrimitiveType.Cube, "Stock", gunPivot, new Vector3(0f, -0.02f, -0.3f), new Vector3(0.065f, 0.13f, 0.24f), grip);
        AddPart(PrimitiveType.Cube, "Mag", gunPivot, new Vector3(0f, -0.13f, 0.05f), new Vector3(0.055f, 0.2f, 0.1f), metal, Quaternion.Euler(-14f, 0f, 0f));
        AddPart(PrimitiveType.Cylinder, "Barrel", gunPivot, new Vector3(0f, 0.025f, 0.42f), new Vector3(0.045f, 0.17f, 0.045f), metal, Quaternion.Euler(90f, 0f, 0f));
        AddPart(PrimitiveType.Cube, "Sight", gunPivot, new Vector3(0f, 0.085f, 0.06f), new Vector3(0.035f, 0.05f, 0.08f), metal);

        GameObject lightGo = new GameObject("MuzzleLight");
        lightGo.transform.SetParent(gunPivot, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.025f, 0.52f);
        muzzleLight = lightGo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.range = 7f;
        muzzleLight.intensity = 4.5f;
        muzzleLight.color = new Color(1f, 0.72f, 0.3f);
        muzzleLight.shadows = LightShadows.None;
        muzzleLight.enabled = false;
    }

    void BuildTracer()
    {
        GameObject go = new GameObject("Tracer");
        go.transform.SetParent(transform, false);
        tracer = go.AddComponent<LineRenderer>();
        tracer.positionCount = 2;
        tracer.startWidth = 0.035f;
        tracer.endWidth = 0.015f;
        tracer.useWorldSpace = true;
        tracer.numCapVertices = 2;
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.receiveShadows = false;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(1f, 0.92f, 0.5f, 1f));
        tracer.material = m;
        tracer.enabled = false;
    }

    // ------------------------------------------------------------------ helpers

    GameObject AddPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        return go;
    }

    static Material MakeMat(Color color, float smoothness = 0.08f)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
        Material m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform)
            SetLayerRecursively(t.gameObject, layer);
    }
}
