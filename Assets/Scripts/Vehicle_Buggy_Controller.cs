using UnityEngine;

/// <summary>
/// Controls the Desert Buggy 4x4: enter/exit with [F], WASD driving,
/// wheel spin, and terrain height clamping.
/// </summary>
public class Vehicle_Buggy_Controller : MonoBehaviour
{
    public float maxSpeed = 22f;
    public float acceleration = 14f;
    public float turnSpeed = 85f;
    public float enterDistance = 3.8f;

    bool isOccupied;
    float currentSpeed;
    Transform[] wheels;
    PlayerController driver;
    MapGenerator map;

    void Start()
    {
        Desert_Buggy_Mesh_Builder.Build(transform, out wheels);
        map = FindObjectOfType<MapGenerator>();
    }

    void Update()
    {
        if (driver == null) driver = FindObjectOfType<PlayerController>();
        if (driver == null) return;

        if (Input.GetKeyDown(KeyCode.F))
        {
            if (!isOccupied && Vector3.Distance(driver.transform.position, transform.position) <= enterDistance)
                EnterVehicle();
            else if (isOccupied)
                ExitVehicle();
        }

        if (!isOccupied) return;

        float throttle = Input.GetAxis("Vertical");
        float steer = Input.GetAxis("Horizontal");

        currentSpeed = Mathf.MoveTowards(currentSpeed, throttle * maxSpeed, acceleration * Time.deltaTime);
        transform.position += transform.forward * (currentSpeed * Time.deltaTime);
        transform.Rotate(0f, steer * turnSpeed * Mathf.Sign(currentSpeed + 0.01f) * Time.deltaTime, 0f);

        if (map != null)
        {
            Vector3 p = transform.position;
            p.y = map.SampleHeight(p.x, p.z);
            transform.position = p;
        }

        if (wheels != null)
        {
            foreach (Transform w in wheels)
                if (w != null) w.Rotate(currentSpeed * 90f * Time.deltaTime, 0f, 0f, Space.Self);
        }

        driver.Teleport(transform.position + Vector3.up * 0.6f);
    }

    void EnterVehicle()
    {
        isOccupied = true;
        driver.enabled = false;
    }

    void ExitVehicle()
    {
        isOccupied = false;
        driver.enabled = true;
        driver.Teleport(transform.position + transform.right * 2.1f + Vector3.up * 0.3f);
    }
}
