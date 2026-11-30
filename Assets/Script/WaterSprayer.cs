using UnityEngine;

[DefaultExecutionOrder(50)]
public class WaterSprayer : MonoBehaviour
{
    [Header("Pengaturan Semprotan Air")]
    [Tooltip("Air langsung menyemprot otomatis sejak game mulai.")]
    public bool autoSpray = true;
    public KeyCode toggleSprayKey = KeyCode.F;
    public float sprayRange = 14f;
    [Tooltip("Radius deteksi semprotan air (makin besar makin mudah mengenai api).")]
    public float sprayRadius = 0.65f;
    [Tooltip("Kekuatan pemadaman per detik.")]
    public float extinguishPower = 34f;
    public LayerMask hitMask = ~0;

    [Header("Referensi Nozzle & Efek")]
    [Tooltip("Titik pusat bidikan (biasanya Main Camera). Jika kosong pakai nozzleOrigin.")]
    public Transform aimOrigin;
    [Tooltip("Pivot selang/nozzle yang ikut diarahkan ke target agar selang & air selalu sejajar.")]
    public Transform nozzleAimTransform;
    [Tooltip("Titik tepat di mulut ujung selang tempat air keluar.")]
    public Transform nozzleOrigin;
    public ParticleSystem waterStreamParticles;
    public ParticleSystem waterSplashParticles;
    public LineRenderer waterStreamLine;
    public AudioSource sprayAudioSource;
    [Tooltip("Suara desis uap saat semprotan air mengenai api.")]
    public AudioSource sizzleAudioSource;
    [Range(0f, 1f)]
    public float sprayVolume = 0.38f;
    [Range(0f, 1f)]
    public float sizzleVolume = 0.52f;

    [Header("Fisika & Bentuk Aliran Air")]
    public int streamSegments = 18;
    public float waterSpeed = 14.5f;
    public float streamGravity = 1.6f;
    public float streamWobbleAmount = 0.018f;

    private readonly RaycastHit[] _hitBuffer = new RaycastHit[12];
    private Vector3[] _linePoints;
    private bool _isSpraying;
    private bool _isHittingFire;
    private FireTarget _currentHitFire;

    public bool IsSpraying => _isSpraying;
    public bool IsHittingFire => _isHittingFire;
    public FireTarget CurrentHitFire => _currentHitFire;

    private void Awake()
    {
        if (nozzleOrigin == null)
        {
            nozzleOrigin = transform;
        }

        if (aimOrigin == null)
        {
            aimOrigin = nozzleOrigin;
        }

        if (streamSegments < 4)
        {
            streamSegments = 4;
        }

        _linePoints = new Vector3[streamSegments];
        if (waterStreamLine != null)
        {
            waterStreamLine.useWorldSpace = true;
            waterStreamLine.positionCount = streamSegments;
        }

        // Kunci partikel air tepat di (0,0,0) lokal milik NozzleTip agar tidak pernah bergeser dari ujung selang
        if (waterStreamParticles != null && nozzleOrigin != null)
        {
            if (waterStreamParticles.transform.parent != nozzleOrigin)
            {
                waterStreamParticles.transform.SetParent(nozzleOrigin, false);
            }

            waterStreamParticles.transform.localPosition = Vector3.zero;
            waterStreamParticles.transform.localRotation = Quaternion.identity;

            var main = waterStreamParticles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = 0f;
            main.startSpeed = waterSpeed;
        }
    }

    private void Start()
    {
        SetSpraying(autoSpray);
    }

    private void Update()
    {
        if (toggleSprayKey != KeyCode.None && Input.GetKeyDown(toggleSprayKey))
        {
            SetSpraying(!_isSpraying);
        }

        if (!_isSpraying)
        {
            _isHittingFire = false;
            _currentHitFire = null;
            StopSplash();
            UpdateSizzleAudio(false);
            return;
        }

        // Dijalankan di Update() dengan DefaultExecutionOrder(50):
        // setelah FirstPersonSensorController memindahkan player, dan SEBELUM Unity mensimulasikan ParticleSystem.
        PerformWaterCast();
        UpdateSizzleAudio(_isHittingFire);
    }

    public void SetSpraying(bool active)
    {
        _isSpraying = active;

        if (waterStreamLine != null)
        {
            waterStreamLine.enabled = active;
        }

        if (waterStreamParticles != null)
        {
            if (active && !waterStreamParticles.isPlaying)
            {
                waterStreamParticles.Play();
            }
            else if (!active && waterStreamParticles.isPlaying)
            {
                waterStreamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        if (sprayAudioSource != null)
        {
            sprayAudioSource.loop = true;
            sprayAudioSource.volume = sprayVolume;
            if (active && sprayAudioSource.clip != null && !sprayAudioSource.isPlaying)
            {
                sprayAudioSource.Play();
            }
            else if (!active && sprayAudioSource.isPlaying)
            {
                sprayAudioSource.Stop();
            }
        }

        if (!active)
        {
            _isHittingFire = false;
            _currentHitFire = null;
            StopSplash();
            if (sizzleAudioSource != null && sizzleAudioSource.isPlaying)
            {
                sizzleAudioSource.Stop();
            }
        }
    }

    private void UpdateSizzleAudio(bool hittingFire)
    {
        if (sizzleAudioSource == null || sizzleAudioSource.clip == null)
        {
            return;
        }

        float targetVol = hittingFire ? sizzleVolume : 0f;
        if (hittingFire && !sizzleAudioSource.isPlaying)
        {
            sizzleAudioSource.loop = true;
            sizzleAudioSource.volume = 0f;
            sizzleAudioSource.Play();
        }

        sizzleAudioSource.volume = Mathf.MoveTowards(sizzleAudioSource.volume, targetVol, Time.deltaTime * 4.5f);

        if (!hittingFire && sizzleAudioSource.isPlaying && sizzleAudioSource.volume <= 0.001f)
        {
            sizzleAudioSource.Stop();
        }
    }

    private void PerformWaterCast()
    {
        Vector3 origin = aimOrigin.position;
        Vector3 direction = aimOrigin.forward;

        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            sprayRadius,
            direction,
            _hitBuffer,
            sprayRange,
            hitMask,
            QueryTriggerInteraction.Collide
        );

        FireTarget hitFire = null;
        float closestFireDist = float.MaxValue;
        Vector3 closestFirePoint = origin + direction * 6.5f;

        float closestSurfaceDist = float.MaxValue;
        Vector3 closestSurfacePoint = origin + direction * 7.5f;
        bool hasAnyHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform.root))
            {
                continue;
            }

            if (hit.collider.TryGetComponent(out FireTarget fire) ||
                (fire = hit.collider.GetComponentInParent<FireTarget>()) != null)
            {
                if (!fire.IsExtinguished && hit.distance < closestFireDist)
                {
                    closestFireDist = hit.distance;
                    hitFire = fire;
                    closestFirePoint = hit.point;
                }
                continue;
            }

            if (!hit.collider.isTrigger && hit.distance < closestSurfaceDist)
            {
                hasAnyHit = true;
                closestSurfaceDist = hit.distance;
                closestSurfacePoint = hit.point;
            }
        }

        Vector3 targetPoint = hitFire != null ? closestFirePoint : closestSurfacePoint;

        // Arahkan badan selang/nozzle ke target agar mulut nozzle dan semburan partikel selalu 100% segaris
        if (nozzleAimTransform != null)
        {
            Vector3 aimDir = targetPoint - nozzleAimTransform.position;
            if (aimDir.sqrMagnitude > 0.04f)
            {
                nozzleAimTransform.rotation = Quaternion.LookRotation(aimDir.normalized, Vector3.up);
            }
        }

        Vector3 startPoint = nozzleOrigin.position;
        float distance = Mathf.Max(0.5f, Vector3.Distance(startPoint, targetPoint));

        // Partikel berada dalam Local Space tepat di NozzleTip -> titik spawn terkunci absolut di mulut selang
        if (waterStreamParticles != null)
        {
            waterStreamParticles.transform.localPosition = Vector3.zero;
            waterStreamParticles.transform.localRotation = Quaternion.identity;

            var main = waterStreamParticles.main;
            float exactLifetime = Mathf.Clamp(distance / Mathf.Max(1f, waterSpeed), 0.12f, 0.95f);
            main.startLifetime = exactLifetime;
        }

        UpdateWaterLine(startPoint, targetPoint, distance);

        if (hitFire != null)
        {
            _isHittingFire = true;
            _currentHitFire = hitFire;
            hitFire.ApplyWater(extinguishPower * Time.deltaTime, closestFirePoint);
            ShowSplashAt(closestFirePoint);
        }
        else
        {
            _isHittingFire = false;
            _currentHitFire = null;
            if (hasAnyHit)
            {
                ShowSplashAt(closestSurfacePoint);
            }
            else
            {
                StopSplash();
            }
        }
    }

    private void UpdateWaterLine(Vector3 startPoint, Vector3 endPoint, float distance)
    {
        if (waterStreamLine == null || _linePoints == null)
        {
            return;
        }

        float time = Time.time * 20f;
        Vector3 right = nozzleOrigin.right;
        Vector3 up = Vector3.up;
        float flightTime = distance / Mathf.Max(1f, waterSpeed);
        float maxDrop = 0.5f * streamGravity * flightTime * flightTime;

        for (int i = 0; i < streamSegments; i++)
        {
            float t = i / (float)(streamSegments - 1);
            Vector3 p = Vector3.Lerp(startPoint, endPoint, t);

            // Lengkungan halus ke bawah yang dimulai tepat di 0 pada ujung nozzle dan mendarat tepat di endPoint
            float subtleArc = 4f * t * (1f - t) * (maxDrop * 0.28f);
            p += up * subtleArc;

            // Getaran mikro aliran air (0 di titik mulut nozzle agar terkunci sempurna)
            float wobbleScale = t * t * streamWobbleAmount;
            p += right * (Mathf.Sin(time - t * 11f) * wobbleScale);
            p += up * (Mathf.Cos(time * 1.25f - t * 9f) * wobbleScale * 0.6f);

            _linePoints[i] = p;
        }

        waterStreamLine.SetPositions(_linePoints);
    }

    private void ShowSplashAt(Vector3 point)
    {
        if (waterSplashParticles == null)
        {
            return;
        }

        waterSplashParticles.transform.position = point;
        if (!waterSplashParticles.isPlaying)
        {
            waterSplashParticles.Play();
        }
    }

    private void StopSplash()
    {
        if (waterSplashParticles != null && waterSplashParticles.isPlaying)
        {
            waterSplashParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
