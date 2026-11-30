using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FireGameHUD : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public FireGameManager gameManager;
    public SensorInputReader sensorInput;
    public WaterSprayer waterSprayer;

    [Header("Top-Left Sektor & Progress Containment")]
    public RectTransform progressFillRect;
    public Image progressFillImage;
    public Text sectorLabel;
    public Text percentLabel;
    public Text timerLabel;
    public Text extinguishedCountLabel;
    public Image[] fireSlotPips;

    [Header("Reticle & Target Micro-Bar")]
    public RectTransform reticleRect;
    public Image reticleImage;
    public GameObject targetBarRoot;
    public RectTransform targetBarFillRect;

    [Header("Bottom-Left Telemetry")]
    public Image sensorDotImage;
    public Text sensorStatusLabel;

    [Header("Wave Dispatch Banner / Victory")]
    public GameObject dispatchBannerRoot;
    public Text dispatchTitleLabel;
    public Text dispatchSubtitleLabel;
    public Button restartButton;

    [Header("Palet Warna Forestry Instrument")]
    public Color emberAccent = new Color(0.91f, 0.42f, 0.14f, 1f);
    public Color waterAccent = new Color(0.23f, 0.65f, 0.79f, 1f);
    public Color clearSage = new Color(0.36f, 0.72f, 0.45f, 1f);
    public Color reticleIdleColor = new Color(0.96f, 0.93f, 0.88f, 0.68f);
    public Color pipExtinguishedColor = new Color(0.26f, 0.30f, 0.27f, 0.65f);

    private float _targetProgress;
    private float _displayedProgress;
    private float _displayedReticleSize = 36f;
    private int _lastDisplayedSeconds = -1;
    private int _lastDisplayedPercent = -1;
    private string _lastSensorStatus = string.Empty;

    private void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.OnProgressChanged += HandleProgressChanged;
            gameManager.OnWaveCleared += HandleWaveCleared;
            gameManager.OnWaveStarted += HandleWaveStarted;
            gameManager.OnGameWon += HandleGameWon;
            gameManager.OnGameRestarted += HandleGameRestarted;
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(HandleRestartClicked);
        }
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnProgressChanged -= HandleProgressChanged;
            gameManager.OnWaveCleared -= HandleWaveCleared;
            gameManager.OnWaveStarted -= HandleWaveStarted;
            gameManager.OnGameWon -= HandleGameWon;
            gameManager.OnGameRestarted -= HandleGameRestarted;
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestartClicked);
        }
    }

    private void Start()
    {
        if (dispatchBannerRoot != null)
        {
            dispatchBannerRoot.SetActive(false);
        }

        if (targetBarRoot != null)
        {
            targetBarRoot.SetActive(false);
        }

        if (gameManager != null)
        {
            HandleWaveStarted(gameManager.CurrentWave);
            HandleProgressChanged(gameManager.ExtinguishProgress, gameManager.RemainingFires, gameManager.TotalFires);
            _displayedProgress = _targetProgress;
            ApplyProgressVisual(_displayedProgress);
        }

        UpdateSensorTelemetry();
    }

    private void Update()
    {
        // Interpolasi halus untuk progress bar agar responsif terhadap penyemprotan real-time
        if (Mathf.Abs(_displayedProgress - _targetProgress) > 0.0005f)
        {
            _displayedProgress = Mathf.Lerp(_displayedProgress, _targetProgress, Time.deltaTime * 10f);
            ApplyProgressVisual(_displayedProgress);
        }

        UpdateTimer();
        UpdateReticleAndTargetBar();
        UpdateFireSlotPips();
        UpdateSensorTelemetry();
    }

    private void HandleProgressChanged(float progress, int remaining, int total)
    {
        _targetProgress = Mathf.Clamp01(progress);

        int percent = Mathf.RoundToInt(_targetProgress * 100f);
        if (percent != _lastDisplayedPercent)
        {
            _lastDisplayedPercent = percent;
            if (percentLabel != null)
            {
                percentLabel.text = percent + "%";
            }
        }

        if (extinguishedCountLabel != null && gameManager != null)
        {
            extinguishedCountLabel.text = "PADAM  " + gameManager.TotalExtinguishedFires;
        }
    }

    private void HandleWaveStarted(int wave)
    {
        if (dispatchBannerRoot != null)
        {
            dispatchBannerRoot.SetActive(false);
        }

        if (sectorLabel != null)
        {
            sectorLabel.text = "SEKTOR " + wave.ToString("00");
        }

        if (extinguishedCountLabel != null && gameManager != null)
        {
            extinguishedCountLabel.text = "PADAM  " + gameManager.TotalExtinguishedFires;
        }

        _targetProgress = 0f;
        _displayedProgress = 0f;
        _lastDisplayedPercent = -1;
        ApplyProgressVisual(0f);
        HandleProgressChanged(0f, gameManager != null ? gameManager.RemainingFires : 0, gameManager != null ? gameManager.TotalFires : 0);
    }

    private void HandleWaveCleared(int clearedWave, float elapsedTime)
    {
        if (dispatchBannerRoot != null)
        {
            dispatchBannerRoot.SetActive(true);
        }

        if (dispatchTitleLabel != null)
        {
            dispatchTitleLabel.text = "SEKTOR " + clearedWave.ToString("00") + " AMAN";
        }

        if (dispatchSubtitleLabel != null)
        {
            dispatchSubtitleLabel.text = "Titik api baru terdeteksi pada barisan pohon berikutnya...";
        }

        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(false);
        }
    }

    private void HandleGameWon(float completionTime)
    {
        if (dispatchBannerRoot != null)
        {
            dispatchBannerRoot.SetActive(true);
        }

        if (dispatchTitleLabel != null)
        {
            dispatchTitleLabel.text = "KEBAKARAN BERHASIL DIKENDALIKAN";
        }

        if (dispatchSubtitleLabel != null)
        {
            dispatchSubtitleLabel.text = "Durasi operasi: " + FormatTime(completionTime);
        }

        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(true);
        }
    }

    private void HandleGameRestarted()
    {
        if (dispatchBannerRoot != null)
        {
            dispatchBannerRoot.SetActive(false);
        }

        _lastDisplayedSeconds = -1;
        _lastDisplayedPercent = -1;
        _targetProgress = 0f;
        _displayedProgress = 0f;
        ApplyProgressVisual(0f);
        UpdateTimer();
    }

    private void HandleRestartClicked()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }

    private void ApplyProgressVisual(float value)
    {
        float clamped = Mathf.Clamp01(value);

        // Gunakan anchorMax.x agar progress bar 100% akurat dan tidak pernah macet full
        if (progressFillRect != null)
        {
            progressFillRect.anchorMax = new Vector2(clamped, 1f);
            progressFillRect.offsetMin = Vector2.zero;
            progressFillRect.offsetMax = Vector2.zero;
        }

        if (progressFillImage != null)
        {
            progressFillImage.color = clamped >= 0.99f
                ? clearSage
                : Color.Lerp(emberAccent, waterAccent, clamped);
        }
    }

    private void UpdateFireSlotPips()
    {
        if (fireSlotPips == null || fireSlotPips.Length == 0 || gameManager == null)
        {
            return;
        }

        IReadOnlyList<FireTarget> activeTargets = gameManager.ActiveWaveTargets;
        for (int i = 0; i < fireSlotPips.Length; i++)
        {
            Image pip = fireSlotPips[i];
            if (pip == null)
            {
                continue;
            }

            if (i >= activeTargets.Count)
            {
                pip.gameObject.SetActive(false);
                continue;
            }

            pip.gameObject.SetActive(true);
            FireTarget target = activeTargets[i];
            if (target == null || target.IsExtinguished)
            {
                pip.color = clearSage;
            }
            else
            {
                // Warna pip bergeser dari jingga menyala menuju biru air seiring api hampir padam
                pip.color = Color.Lerp(waterAccent, emberAccent, target.HealthNormalized);
            }
        }
    }

    private void UpdateTimer()
    {
        if (gameManager == null || timerLabel == null)
        {
            return;
        }

        int currentSeconds = Mathf.FloorToInt(gameManager.ElapsedTime);
        if (currentSeconds == _lastDisplayedSeconds)
        {
            return;
        }

        _lastDisplayedSeconds = currentSeconds;
        timerLabel.text = FormatTime(currentSeconds);
    }

    private void UpdateReticleAndTargetBar()
    {
        if (waterSprayer == null)
        {
            return;
        }

        bool hittingFire = waterSprayer.IsHittingFire && waterSprayer.CurrentHitFire != null;
        float desiredSize = hittingFire ? 28f : 38f;
        _displayedReticleSize = Mathf.Lerp(_displayedReticleSize, desiredSize, Time.deltaTime * 14f);

        if (reticleRect != null)
        {
            reticleRect.sizeDelta = new Vector2(_displayedReticleSize, _displayedReticleSize);
        }

        if (reticleImage != null)
        {
            reticleImage.color = hittingFire ? waterAccent : reticleIdleColor;
        }

        if (targetBarRoot != null)
        {
            if (targetBarRoot.activeSelf != hittingFire)
            {
                targetBarRoot.SetActive(hittingFire);
            }

            if (hittingFire && targetBarFillRect != null)
            {
                float fireRemaining = waterSprayer.CurrentHitFire.HealthNormalized;
                targetBarFillRect.anchorMax = new Vector2(Mathf.Clamp01(fireRemaining), 1f);
                targetBarFillRect.offsetMin = Vector2.zero;
                targetBarFillRect.offsetMax = Vector2.zero;
            }
        }
    }

    private void UpdateSensorTelemetry()
    {
        if (sensorInput == null)
        {
            return;
        }

        bool serialConnected = sensorInput.IsSerialConnected && !sensorInput.IsUsingKeyboardFallback;
        if (sensorDotImage != null)
        {
            sensorDotImage.color = serialConnected ? clearSage : emberAccent;
        }

        if (sensorStatusLabel == null)
        {
            return;
        }

        string status = serialConnected
            ? "SENSOR AKTIF (" + sensorInput.portName + ")"
            : "MODE TES KEYBOARD (A / D)";

        if (status == _lastSensorStatus)
        {
            return;
        }

        _lastSensorStatus = status;
        sensorStatusLabel.text = status + "    |    SPACE Kalibrasi    R Ulang    F Air";
    }

    private static string FormatTime(float seconds)
    {
        int totalSec = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int mins = totalSec / 60;
        int secs = totalSec % 60;
        return mins.ToString("00") + ":" + secs.ToString("00");
    }
}
