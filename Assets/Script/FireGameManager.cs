using System;
using System.Collections.Generic;
using UnityEngine;

public enum FirefighterGameState
{
    Playing,
    WaveCleared,
    Won
}

public class FireGameManager : MonoBehaviour
{
    [Header("Pohon-Pohon yang Bisa Terbakar")]
    [Tooltip("Daftar seluruh pohon dengan komponen FireTarget di area hutan depan.")]
    public List<FireTarget> fireTargets = new List<FireTarget>();

    [Header("Pengaturan Ronde & Selesai")]
    [Tooltip("Jumlah total ronde sebelum game selesai (menang).")]
    public int totalWaves = 3;
    [Tooltip("Jumlah pohon yang menyala sekaligus dalam 1 ronde.")]
    public int firesPerWave = 3;
    public float nextWaveDelay = 1.6f;

    [Header("Referensi Player")]
    public FirstPersonSensorController playerController;
    public WaterSprayer waterSprayer;
    public KeyCode restartKey = KeyCode.R;

    [Header("Audio (Opsional)")]
    public AudioSource sfxSource;
    public AudioClip extinguishFireClip;
    public AudioClip victoryClip;

    public event Action<float, int, int> OnProgressChanged;
    public event Action<int, int> OnWaveCleared;
    public event Action<int, int> OnWaveStarted;
    public event Action<float, int> OnGameWon;
    public event Action OnGameRestarted;

    public FirefighterGameState CurrentState { get; private set; } = FirefighterGameState.Playing;
    public int CurrentWave { get; private set; } = 1;
    public int TotalWaves => Mathf.Max(1, totalWaves);
    public int TotalExtinguishedFires { get; private set; }
    public float ElapsedTime { get; private set; }
    public float ExtinguishProgress { get; private set; }
    public int RemainingFires { get; private set; }
    public int TotalFires => _activeWaveTargets.Count;
    public IReadOnlyList<FireTarget> ActiveWaveTargets => _activeWaveTargets;

    private readonly List<FireTarget> _activeWaveTargets = new List<FireTarget>();
    private readonly HashSet<FireTarget> _previousWaveTargets = new HashSet<FireTarget>();
    private readonly List<FireTarget> _candidatePool = new List<FireTarget>();
    private float _nextWaveTimer;

    private void Awake()
    {
        if (fireTargets.Count == 0)
        {
            FireTarget[] found = FindObjectsByType<FireTarget>(FindObjectsSortMode.None);
            fireTargets.AddRange(found);
        }

        if (waterSprayer == null)
        {
            waterSprayer = FindFirstObjectByType<WaterSprayer>();
        }
    }

    private void OnEnable()
    {
        for (int i = 0; i < fireTargets.Count; i++)
        {
            if (fireTargets[i] != null)
            {
                fireTargets[i].OnHealthNormalizedChanged += HandleFireHealthChanged;
                fireTargets[i].OnExtinguished += HandleFireExtinguished;
            }
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < fireTargets.Count; i++)
        {
            if (fireTargets[i] != null)
            {
                fireTargets[i].OnHealthNormalizedChanged -= HandleFireHealthChanged;
                fireTargets[i].OnExtinguished -= HandleFireExtinguished;
            }
        }
    }

    private void Start()
    {
        CurrentWave = 1;
        CurrentState = FirefighterGameState.Playing;
        IgniteRandomTreesForWave();
        RecalculateProgress();
        OnWaveStarted?.Invoke(CurrentWave, TotalWaves);
    }

    private void Update()
    {
        if (CurrentState == FirefighterGameState.Playing)
        {
            ElapsedTime += Time.deltaTime;
        }
        else if (CurrentState == FirefighterGameState.WaveCleared)
        {
            _nextWaveTimer -= Time.deltaTime;
            if (_nextWaveTimer <= 0f)
            {
                StartNextWave();
            }
        }

        if (restartKey != KeyCode.None && Input.GetKeyDown(restartKey))
        {
            RestartGame();
        }
    }

    public void RestartGame()
    {
        CurrentState = FirefighterGameState.Playing;
        CurrentWave = 1;
        TotalExtinguishedFires = 0;
        ElapsedTime = 0f;

        IgniteRandomTreesForWave();

        if (playerController != null)
        {
            playerController.ResetTransform();
        }

        if (waterSprayer != null && waterSprayer.autoSpray)
        {
            waterSprayer.SetSpraying(true);
        }

        RecalculateProgress();
        OnGameRestarted?.Invoke();
        OnWaveStarted?.Invoke(CurrentWave, TotalWaves);
    }

    public void StartNextWave()
    {
        CurrentWave++;
        CurrentState = FirefighterGameState.Playing;

        IgniteRandomTreesForWave();
        RecalculateProgress();
        OnWaveStarted?.Invoke(CurrentWave, TotalWaves);
    }

    private void HandleFireHealthChanged(FireTarget target, float normalizedHealth)
    {
        RecalculateProgress();
    }

    private void HandleFireExtinguished(FireTarget target)
    {
        if (!_activeWaveTargets.Contains(target))
        {
            return;
        }

        TotalExtinguishedFires++;
        RecalculateProgress();

        if (RemainingFires > 0)
        {
            PlayClip(extinguishFireClip);
            return;
        }

        // Semua api di ronde ini sudah padam
        if (CurrentWave < TotalWaves)
        {
            PlayClip(extinguishFireClip);
            CurrentState = FirefighterGameState.WaveCleared;
            _nextWaveTimer = nextWaveDelay;
            OnWaveCleared?.Invoke(CurrentWave, TotalWaves);
        }
        else if (CurrentState != FirefighterGameState.Won)
        {
            CurrentState = FirefighterGameState.Won;
            PlayClip(victoryClip);

            if (waterSprayer != null)
            {
                waterSprayer.SetSpraying(false);
            }

            OnGameWon?.Invoke(ElapsedTime, TotalExtinguishedFires);
        }
    }

    private void IgniteRandomTreesForWave()
    {
        _previousWaveTargets.Clear();
        for (int i = 0; i < _activeWaveTargets.Count; i++)
        {
            _previousWaveTargets.Add(_activeWaveTargets[i]);
        }

        _activeWaveTargets.Clear();

        for (int i = 0; i < fireTargets.Count; i++)
        {
            if (fireTargets[i] != null)
            {
                fireTargets[i].SetIgnited(false, false);
            }
        }

        int targetCount = Mathf.Clamp(firesPerWave, 1, fireTargets.Count);

        _candidatePool.Clear();
        for (int i = 0; i < fireTargets.Count; i++)
        {
            FireTarget candidate = fireTargets[i];
            if (candidate != null && !_previousWaveTargets.Contains(candidate))
            {
                _candidatePool.Add(candidate);
            }
        }

        ShuffleList(_candidatePool);
        for (int i = 0; i < _candidatePool.Count && _activeWaveTargets.Count < targetCount; i++)
        {
            _activeWaveTargets.Add(_candidatePool[i]);
        }

        if (_activeWaveTargets.Count < targetCount)
        {
            _candidatePool.Clear();
            for (int i = 0; i < fireTargets.Count; i++)
            {
                FireTarget candidate = fireTargets[i];
                if (candidate != null && !_activeWaveTargets.Contains(candidate))
                {
                    _candidatePool.Add(candidate);
                }
            }

            ShuffleList(_candidatePool);
            for (int i = 0; i < _candidatePool.Count && _activeWaveTargets.Count < targetCount; i++)
            {
                _activeWaveTargets.Add(_candidatePool[i]);
            }
        }

        for (int i = 0; i < _activeWaveTargets.Count; i++)
        {
            _activeWaveTargets[i].SetIgnited(true, false);
        }
    }

    private static void ShuffleList(List<FireTarget> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            FireTarget tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    private void RecalculateProgress()
    {
        int total = _activeWaveTargets.Count;
        int remaining = 0;
        float healthSum = 0f;

        for (int i = 0; i < total; i++)
        {
            FireTarget target = _activeWaveTargets[i];
            if (target == null)
            {
                continue;
            }

            if (!target.IsExtinguished)
            {
                remaining++;
            }

            healthSum += target.HealthNormalized;
        }

        RemainingFires = remaining;
        ExtinguishProgress = total > 0 ? Mathf.Clamp01(1f - (healthSum / total)) : 1f;
        OnProgressChanged?.Invoke(ExtinguishProgress, RemainingFires, total);
    }

    private void PlayClip(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}
