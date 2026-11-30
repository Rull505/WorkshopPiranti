using UnityEngine;

public enum SensorControlMode
{
    [Tooltip("Sensor menggerakkan posisi player kiri/kanan & maju/mundur di arena.")]
    MovePlayer,
    [Tooltip("Player diam di tempat, sensor mengarahkan kamera & selang air kiri/kanan & atas/bawah.")]
    AimHose
}

[RequireComponent(typeof(SensorInputReader))]
public class FirstPersonSensorController : MonoBehaviour
{
    [Header("Mode Kontrol Sensor")]
    public SensorControlMode controlMode = SensorControlMode.MovePlayer;

    [Header("Pengaturan Gerak Player (Mode MovePlayer)")]
    public float moveSpeed = 5.5f;
    [Tooltip("Matikan agar player hanya bergerak kiri-kanan (sumbu X), tidak maju-mundur.")]
    public bool allowForwardBackward = false;
    public float minX = -5.5f;
    public float maxX = 5.5f;
    public float minZ = -2.5f;
    public float maxZ = 2.5f;

    [Header("Pengaturan Arah Selang (Mode AimHose)")]
    public float maxYawAngle = 45f;
    public float maxPitchAngle = 25f;
    public float aimSmoothSpeed = 8f;

    [Header("Visual First-Person")]
    [Tooltip("Pivot selang/nozzle agar ikut sedikit miring saat bergerak.")]
    public Transform nozzlePivot;
    public float nozzleSwayAngle = 8f;
    public float nozzleSwaySpeed = 10f;

    [Tooltip("Opsional: Transform kamera untuk mode AimHose (default ke transform ini).")]
    public Transform aimPivot;

    private SensorInputReader _sensorInput;
    private Vector3 _initialPosition;
    private Quaternion _initialAimRotation;
    private Quaternion _initialNozzleLocalRotation;

    private void Awake()
    {
        _sensorInput = GetComponent<SensorInputReader>();
        _initialPosition = transform.position;

        if (aimPivot == null)
        {
            aimPivot = transform;
        }

        _initialAimRotation = aimPivot.localRotation;

        if (nozzlePivot != null)
        {
            _initialNozzleLocalRotation = nozzlePivot.localRotation;
        }
    }

    private void Update()
    {
        Vector2 tilt = _sensorInput.SmoothedTilt;

        if (controlMode == SensorControlMode.MovePlayer)
        {
            UpdatePlayerMovement(tilt);
        }
        else
        {
            UpdateHoseAiming(tilt);
        }

        UpdateNozzleSway(tilt);
    }

    public void ResetTransform()
    {
        transform.position = _initialPosition;
        if (aimPivot != null)
        {
            aimPivot.localRotation = _initialAimRotation;
        }

        if (nozzlePivot != null)
        {
            nozzlePivot.localRotation = _initialNozzleLocalRotation;
        }
    }

    private void UpdatePlayerMovement(Vector2 tilt)
    {
        float moveZ = allowForwardBackward ? tilt.y : 0f;
        Vector3 move = new Vector3(tilt.x, 0f, moveZ) * (moveSpeed * Time.deltaTime);
        Vector3 pos = transform.position + move;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.z = allowForwardBackward ? Mathf.Clamp(pos.z, minZ, maxZ) : _initialPosition.z;
        transform.position = pos;
    }

    private void UpdateHoseAiming(Vector2 tilt)
    {
        float yaw = tilt.x * maxYawAngle;
        float pitch = -tilt.y * maxPitchAngle;
        Quaternion targetRot = _initialAimRotation * Quaternion.Euler(pitch, yaw, 0f);
        aimPivot.localRotation = Quaternion.Slerp(aimPivot.localRotation, targetRot, Time.deltaTime * aimSmoothSpeed);
    }

    private void UpdateNozzleSway(Vector2 tilt)
    {
        if (nozzlePivot == null)
        {
            return;
        }

        float pitchSway = allowForwardBackward ? -tilt.y * nozzleSwayAngle * 0.5f : 0f;
        Quaternion sway = Quaternion.Euler(pitchSway, tilt.x * nozzleSwayAngle, -tilt.x * nozzleSwayAngle * 0.6f);
        nozzlePivot.localRotation = Quaternion.Slerp(
            nozzlePivot.localRotation,
            _initialNozzleLocalRotation * sway,
            Time.deltaTime * nozzleSwaySpeed
        );
    }
}
