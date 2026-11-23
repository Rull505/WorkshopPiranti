using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;                 // objek yang digerakkan sensor

    [Header("Pengaturan Kamera")]
    public bool useStartOffset = true;       // pakai jarak kamera dari target saat Play dimulai
    public Vector3 offset = new Vector3(0f, 10f, -6f);   // dipakai kalau useStartOffset dimatikan
    public float smoothTime = 0.15f;         // makin kecil, makin cepat mengikuti
    public bool lookAtTarget = false;        // centang untuk kamera 3D yang selalu menghadap target

    Vector3 velocity;

    void Start()
    {
        if (target != null && useStartOffset)
            offset = transform.position - target.position;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        if (lookAtTarget)
            transform.LookAt(target.position);
    }
}