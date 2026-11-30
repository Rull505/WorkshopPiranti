using System;
using System.Globalization;
using System.IO.Ports;
using UnityEngine;

public class SensorInputReader : MonoBehaviour
{
    [Header("Serial Settings (Arduino Accelerometer)")]
    [Tooltip("Windows: COM4, Linux: /dev/ttyUSB0 atau /dev/ttyACM0")]
    public string portName = "COM4";
    public int baudRate = 9600;
    public int readTimeoutMs = 10;

    [Header("Sensor Calibration & Filtering")]
    [Range(0f, 0.5f)]
    public float deadZone = 0.1f;
    public float smoothing = 10f;
    public bool invertX = false;
    public bool invertY = false;
    public bool swapAxes = false;

    [Header("Testing Tanpa Arduino")]
    [Tooltip("Aktifkan untuk tes gerak dengan WASD / Arrow Keys saat Arduino tidak terhubung.")]
    public bool enableKeyboardFallback = true;
    public KeyCode calibrateKey = KeyCode.Space;

    [Header("Debug")]
    public bool showLog = false;

    private SerialPort _port;
    private Vector2 _rawSensor;
    private Vector2 _calibrationOffset;
    private Vector2 _smoothedTilt;
    private bool _usingKeyboard;

    public Vector2 SmoothedTilt => _smoothedTilt;
    public Vector2 RawSensor => _rawSensor;
    public bool IsSerialConnected => _port != null && _port.IsOpen;
    public bool IsUsingKeyboardFallback => _usingKeyboard;

    private void OnEnable()
    {
        TryOpenSerialPort();
    }

    private void Update()
    {
        ReadSensor();

        if (Input.GetKeyDown(calibrateKey))
        {
            Calibrate();
        }

        Vector2 targetTilt = ComputeTargetTilt();
        _smoothedTilt = Vector2.Lerp(_smoothedTilt, targetTilt, Time.deltaTime * smoothing);
    }

    public void Calibrate()
    {
        _calibrationOffset = _rawSensor;
        if (showLog || IsSerialConnected)
        {
            Debug.Log("[SensorInputReader] Kalibrasi titik nol: " + _calibrationOffset);
        }
    }

    public string GetStatusLabel()
    {
        if (IsSerialConnected && !_usingKeyboard)
        {
            return "Sensor: Terhubung (" + portName + ")";
        }

        if (enableKeyboardFallback)
        {
            return "Sensor: Mode Tes Keyboard (A/D atau Panah Kiri-Kanan)";
        }

        return "Sensor: Terputus (" + portName + ")";
    }

    private Vector2 ComputeTargetTilt()
    {
        Vector2 keyboardInput = Vector2.zero;
        if (enableKeyboardFallback)
        {
            keyboardInput.x = Input.GetAxisRaw("Horizontal");
            keyboardInput.y = Input.GetAxisRaw("Vertical");
        }

        if (enableKeyboardFallback && (!IsSerialConnected || keyboardInput.sqrMagnitude > 0.001f))
        {
            _usingKeyboard = true;
            return Vector2.ClampMagnitude(keyboardInput, 1f);
        }

        _usingKeyboard = false;

        Vector2 tilt = _rawSensor - _calibrationOffset;
        if (swapAxes)
        {
            tilt = new Vector2(tilt.y, tilt.x);
        }

        if (invertX) tilt.x = -tilt.x;
        if (invertY) tilt.y = -tilt.y;

        if (tilt.magnitude < deadZone)
        {
            tilt = Vector2.zero;
        }

        return Vector2.ClampMagnitude(tilt, 1f);
    }

    private void TryOpenSerialPort()
    {
        CloseSerialPort();

        if (string.IsNullOrWhiteSpace(portName))
        {
            return;
        }

        try
        {
            _port = new SerialPort(portName, baudRate)
            {
                ReadTimeout = readTimeoutMs
            };
            _port.Open();
            Debug.Log("[SensorInputReader] Port " + portName + " berhasil dibuka.");
        }
        catch (Exception e)
        {
            _port = null;
            if (enableKeyboardFallback)
            {
                Debug.LogWarning("[SensorInputReader] Port " + portName + " tidak tersedia (" + e.Message + "). Menggunakan Mode Tes Keyboard (WASD / Arrow).");
            }
            else
            {
                Debug.LogError("[SensorInputReader] Gagal membuka port " + portName + ": " + e.Message);
            }
        }
    }

    private void ReadSensor()
    {
        if (_port == null || !_port.IsOpen)
        {
            return;
        }

        try
        {
            while (_port.BytesToRead > 0)
            {
                string line = _port.ReadLine().Trim();
                string[] values = line.Split(',');
                if (values.Length != 3)
                {
                    continue;
                }

                if (float.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                {
                    // Konversi m/s^2 ke satuan g (~ -1 sampai 1) sesuai format AccelMove.cs
                    _rawSensor = new Vector2(x / 9.81f, y / 9.81f);

                    if (showLog)
                    {
                        Debug.Log("[SensorInputReader] Tilt: " + _rawSensor);
                    }
                }
            }
        }
        catch (TimeoutException) { }
        catch (FormatException) { }
        catch (Exception e)
        {
            Debug.LogWarning("[SensorInputReader] Koneksi serial terputus: " + e.Message);
            CloseSerialPort();
        }
    }

    private void CloseSerialPort()
    {
        if (_port == null)
        {
            return;
        }

        try
        {
            if (_port.IsOpen)
            {
                _port.Close();
            }

            _port.Dispose();
        }
        catch (Exception) { }
        finally
        {
            _port = null;
        }
    }

    private void OnDisable()
    {
        CloseSerialPort();
    }

    private void OnApplicationQuit()
    {
        CloseSerialPort();
    }
}
