using UnityEngine;
using UnityEngine.UI;

public class FireGameHUD : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public FireGameManager gameManager;
    public SensorInputReader sensorInput;
    public WaterSprayer waterSprayer;

    [Header("HUD Sederhana")]
    public Text roundLabel;
    public Text fireCountLabel;
    public RectTransform progressFillRect;
    public Text timerLabel;
    public Text controlHintLabel;

    [Header("Crosshair & Bar Target")]
    public Image crosshairImage;
    public GameObject targetBarRoot;
    public RectTransform targetBarFillRect;

    [Header("Teks Transisi Ronde")]
    public Text roundBannerLabel;

    [Header("Layar Selesai")]
    public GameObject winOverlayRoot;
    public Text winSummaryLabel;
    public Button playAgainButton;

    [Header("Warna")]
    public Color crosshairNormalColor = new Color(1f, 1f, 1f, 0.75f);
    public Color crosshairHitColor = new Color(0.45f, 0.85f, 1f, 1f);

    private float _targetProgress;
    private float _displayedProgress;
    private int _lastDisplayedSeconds = -1;
    private string _lastHintText = string.Empty;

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

        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(HandlePlayAgainClicked);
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

        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveListener(HandlePlayAgainClicked);
        }
    }

    private void Start()
    {
        if (winOverlayRoot != null)
        {
            winOverlayRoot.SetActive(false);
        }

        if (roundBannerLabel != null)
        {
            roundBannerLabel.gameObject.SetActive(false);
        }

        if (targetBarRoot != null)
        {
            targetBarRoot.SetActive(false);
        }

        if (gameManager != null)
        {
            HandleWaveStarted(gameManager.CurrentWave, gameManager.TotalWaves);
            HandleProgressChanged(gameManager.ExtinguishProgress, gameManager.RemainingFires, gameManager.TotalFires);
            _displayedProgress = _targetProgress;
            ApplyProgressWidth(_displayedProgress);
        }

        UpdateHintText();
    }

    private void Update()
    {
        if (Mathf.Abs(_displayedProgress - _targetProgress) > 0.0005f)
        {
            _displayedProgress = Mathf.Lerp(_displayedProgress, _targetProgress, Time.deltaTime * 10f);
            ApplyProgressWidth(_displayedProgress);
        }

        UpdateTimer();
        UpdateCrosshairAndTargetBar();
        UpdateHintText();
    }

    private void HandleProgressChanged(float progress, int remaining, int total)
    {
        _targetProgress = Mathf.Clamp01(progress);

        if (fireCountLabel != null)
        {
            int extinguished = Mathf.Max(0, total - remaining);
            fireCountLabel.text = "Api padam: " + extinguished + " / " + total;
        }
    }

    private void HandleWaveStarted(int wave, int totalWaves)
    {
        if (winOverlayRoot != null)
        {
            winOverlayRoot.SetActive(false);
        }

        if (roundBannerLabel != null)
        {
            roundBannerLabel.gameObject.SetActive(false);
        }

        if (roundLabel != null)
        {
            roundLabel.text = "Ronde " + wave + " / " + totalWaves;
        }

        _targetProgress = 0f;
        _displayedProgress = 0f;
        ApplyProgressWidth(0f);
    }

    private void HandleWaveCleared(int clearedWave, int totalWaves)
    {
        if (roundBannerLabel != null)
        {
            roundBannerLabel.text = "Ronde " + clearedWave + " selesai! Menuju ronde " + (clearedWave + 1) + "...";
            roundBannerLabel.gameObject.SetActive(true);
        }
    }

    private void HandleGameWon(float completionTime, int totalExtinguished)
    {
        if (roundBannerLabel != null)
        {
            roundBannerLabel.gameObject.SetActive(false);
        }

        if (targetBarRoot != null)
        {
            targetBarRoot.SetActive(false);
        }

        if (winOverlayRoot != null)
        {
            winOverlayRoot.SetActive(true);
        }

        if (winSummaryLabel != null)
        {
            winSummaryLabel.text = totalExtinguished + " pohon api berhasil dipadamkan dalam " + FormatTime(completionTime);
        }
    }

    private void HandleGameRestarted()
    {
        if (winOverlayRoot != null)
        {
            winOverlayRoot.SetActive(false);
        }

        if (roundBannerLabel != null)
        {
            roundBannerLabel.gameObject.SetActive(false);
        }

        _lastDisplayedSeconds = -1;
        _targetProgress = 0f;
        _displayedProgress = 0f;
        ApplyProgressWidth(0f);
        UpdateTimer();
    }

    private void HandlePlayAgainClicked()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }

    private void ApplyProgressWidth(float value)
    {
        if (progressFillRect == null)
        {
            return;
        }

        progressFillRect.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        progressFillRect.offsetMin = Vector2.zero;
        progressFillRect.offsetMax = Vector2.zero;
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

    private void UpdateCrosshairAndTargetBar()
    {
        if (waterSprayer == null)
        {
            return;
        }

        bool isPlaying = gameManager == null || gameManager.CurrentState == FirefighterGameState.Playing;
        bool hittingFire = isPlaying && waterSprayer.IsHittingFire && waterSprayer.CurrentHitFire != null;

        if (crosshairImage != null)
        {
            crosshairImage.enabled = isPlaying;
            crosshairImage.color = hittingFire ? crosshairHitColor : crosshairNormalColor;
        }

        if (targetBarRoot != null)
        {
            if (targetBarRoot.activeSelf != hittingFire)
            {
                targetBarRoot.SetActive(hittingFire);
            }

            if (hittingFire && targetBarFillRect != null)
            {
                float remaining = waterSprayer.CurrentHitFire.HealthNormalized;
                targetBarFillRect.anchorMax = new Vector2(Mathf.Clamp01(remaining), 1f);
                targetBarFillRect.offsetMin = Vector2.zero;
                targetBarFillRect.offsetMax = Vector2.zero;
            }
        }
    }

    private void UpdateHintText()
    {
        if (controlHintLabel == null || sensorInput == null)
        {
            return;
        }

        bool serialConnected = sensorInput.IsSerialConnected && !sensorInput.IsUsingKeyboardFallback;
        string hint = serialConnected
            ? "Sensor " + sensorInput.portName + "   |   Space: Kalibrasi   |   R: Ulang"
            : "A / D: Gerak   |   Space: Kalibrasi   |   R: Ulang";

        if (hint == _lastHintText)
        {
            return;
        }

        _lastHintText = hint;
        controlHintLabel.text = hint;
    }

    private static string FormatTime(float seconds)
    {
        int totalSec = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int mins = totalSec / 60;
        int secs = totalSec % 60;
        return mins.ToString("00") + ":" + secs.ToString("00");
    }
}
