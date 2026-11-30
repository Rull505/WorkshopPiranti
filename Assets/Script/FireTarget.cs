using System;
using UnityEngine;

public class FireTarget : MonoBehaviour
{
    [Header("Pengaturan Api")]
    public float maxHealth = 85f;
    [Tooltip("Kecepatan api membesar lagi saat tidak disemprot (0 = tidak membesar lagi).")]
    public float regrowRate = 0f;
    public float regrowDelay = 1.5f;

    [Header("Efek Visual & Cahaya")]
    public ParticleSystem flameParticles;
    public ParticleSystem emberParticles;
    public ParticleSystem steamParticles;
    public Light fireLight;
    public float baseLightIntensity = 5.5f;
    public float flickerAmount = 1.1f;
    public float flickerSpeed = 12f;

    [Header("Visual Pohon Terbakar (Opsional)")]
    public Renderer[] foliageRenderers;
    public Material healthyLeafMaterial;
    public Material burningLeafMaterial;
    public Material extinguishedLeafMaterial;

    [Header("Audio (Opsional)")]
    public AudioSource fireAudioSource;
    [Range(0f, 1f)]
    public float maxFireVolume = 0.55f;

    public event Action<FireTarget, float> OnHealthNormalizedChanged;
    public event Action<FireTarget> OnExtinguished;

    private float _currentHealth;
    private bool _isIgnited;
    private bool _isExtinguished;
    private float _lastWaterHitTime;
    private float _flickerSeed;

    private float _baseFlameRate = 50f;
    private float _baseEmberRate = 18f;
    private Vector3 _baseFlameScale = Vector3.one;
    private Collider _cachedCollider;

    public float HealthNormalized => (_isIgnited && maxHealth > 0f) ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;
    public bool IsIgnited => _isIgnited;
    public bool IsExtinguished => !_isIgnited || _isExtinguished;

    private void Awake()
    {
        _cachedCollider = GetComponent<Collider>();
        _flickerSeed = UnityEngine.Random.Range(0f, 100f);

        if (flameParticles != null)
        {
            _baseFlameRate = flameParticles.emission.rateOverTime.constant;
            _baseFlameScale = flameParticles.transform.localScale;
        }

        if (emberParticles != null)
        {
            _baseEmberRate = emberParticles.emission.rateOverTime.constant;
        }

        // Default menyala jika tidak diatur oleh FireGameManager
        SetIgnited(true, false);
    }

    private void Update()
    {
        if (!_isIgnited || _isExtinguished)
        {
            return;
        }

        if (regrowRate > 0f && _currentHealth < maxHealth && Time.time - _lastWaterHitTime > regrowDelay)
        {
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + regrowRate * Time.deltaTime);
            UpdateVisuals();
            OnHealthNormalizedChanged?.Invoke(this, HealthNormalized);
        }

        if (fireLight != null)
        {
            float normalized = HealthNormalized;
            float flicker = (Mathf.PerlinNoise(_flickerSeed, Time.time * flickerSpeed) - 0.5f) * 2f * flickerAmount;
            fireLight.intensity = Mathf.Max(0f, (baseLightIntensity + flicker) * normalized);
        }
    }

    public void ApplyWater(float extinguishAmount, Vector3 hitPoint)
    {
        if (!_isIgnited || _isExtinguished || extinguishAmount <= 0f)
        {
            return;
        }

        _lastWaterHitTime = Time.time;
        _currentHealth = Mathf.Max(0f, _currentHealth - extinguishAmount);

        EmitSteamAt(hitPoint);
        UpdateVisuals();
        OnHealthNormalizedChanged?.Invoke(this, HealthNormalized);

        if (_currentHealth <= 0.001f)
        {
            Extinguish();
        }
    }

    public void ResetFire()
    {
        SetIgnited(true, true);
    }

    public void SetIgnited(bool ignited, bool notifyListeners = true)
    {
        _isIgnited = ignited;
        _isExtinguished = !ignited;
        _currentHealth = ignited ? maxHealth : 0f;
        _lastWaterHitTime = -10f;

        if (_cachedCollider != null)
        {
            _cachedCollider.enabled = ignited;
        }

        if (ignited)
        {
            ApplyFoliageMaterial(burningLeafMaterial);

            if (flameParticles != null)
            {
                flameParticles.Clear();
                flameParticles.Play();
            }

            if (emberParticles != null)
            {
                emberParticles.Clear();
                emberParticles.Play();
            }

            if (fireLight != null)
            {
                fireLight.enabled = true;
            }

            if (fireAudioSource != null && fireAudioSource.clip != null)
            {
                fireAudioSource.loop = true;
                fireAudioSource.time = UnityEngine.Random.Range(0f, fireAudioSource.clip.length);
                if (!fireAudioSource.isPlaying)
                {
                    fireAudioSource.Play();
                }
            }
        }
        else
        {
            ApplyFoliageMaterial(healthyLeafMaterial);

            if (flameParticles != null)
            {
                flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (emberParticles != null)
            {
                emberParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (fireLight != null)
            {
                fireLight.intensity = 0f;
                fireLight.enabled = false;
            }

            if (fireAudioSource != null)
            {
                fireAudioSource.Stop();
            }
        }

        UpdateVisuals();

        if (notifyListeners)
        {
            OnHealthNormalizedChanged?.Invoke(this, HealthNormalized);
        }
    }

    private void Extinguish()
    {
        _isExtinguished = true;
        _currentHealth = 0f;

        ApplyFoliageMaterial(extinguishedLeafMaterial != null ? extinguishedLeafMaterial : healthyLeafMaterial);

        if (flameParticles != null)
        {
            flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (emberParticles != null)
        {
            emberParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (steamParticles != null)
        {
            steamParticles.Emit(28);
        }

        if (fireLight != null)
        {
            fireLight.intensity = 0f;
            fireLight.enabled = false;
        }

        if (fireAudioSource != null)
        {
            fireAudioSource.Stop();
        }

        if (_cachedCollider != null)
        {
            _cachedCollider.enabled = false;
        }

        OnExtinguished?.Invoke(this);
    }

    private void EmitSteamAt(Vector3 hitPoint)
    {
        if (steamParticles == null)
        {
            return;
        }

        steamParticles.transform.position = hitPoint;
        if (!steamParticles.isPlaying)
        {
            steamParticles.Play();
        }
        else
        {
            steamParticles.Emit(1);
        }
    }

    private void ApplyFoliageMaterial(Material mat)
    {
        if (mat == null || foliageRenderers == null)
        {
            return;
        }

        for (int i = 0; i < foliageRenderers.Length; i++)
        {
            if (foliageRenderers[i] != null)
            {
                foliageRenderers[i].sharedMaterial = mat;
            }
        }
    }

    private void UpdateVisuals()
    {
        float ratio = HealthNormalized;

        if (flameParticles != null)
        {
            var emission = flameParticles.emission;
            emission.rateOverTime = _isIgnited ? _baseFlameRate * Mathf.Lerp(0.18f, 1f, ratio) : 0f;

            float scaleFactor = Mathf.Lerp(0.28f, 1f, ratio);
            flameParticles.transform.localScale = _baseFlameScale * scaleFactor;
        }

        if (emberParticles != null)
        {
            var emission = emberParticles.emission;
            emission.rateOverTime = _isIgnited ? _baseEmberRate * ratio : 0f;
        }

        if (fireLight != null)
        {
            fireLight.intensity = _isIgnited ? baseLightIntensity * ratio : 0f;
        }

        if (fireAudioSource != null)
        {
            fireAudioSource.volume = _isIgnited ? ratio * maxFireVolume : 0f;
        }
    }
}
