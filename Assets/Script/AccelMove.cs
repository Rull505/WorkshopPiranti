using UnityEngine;
using System.IO.Ports;
using System.Globalization;

public class AccelMove : MonoBehaviour
{
    [Header("Serial Settings")]
    public string portName = "COM4";
    public int baudRate = 115200;

    [Header("Gerakan")]
    public float speed = 5f;          // kecepatan maksimal (unit/detik)
    public float deadZone = 0.1f;     // abaikan kemiringan kecil (0-1)
    public float smoothing = 10f;     // makin besar, makin responsif
    public float limit = 8f;          // batas area gerak (kiri/kanan/depan/belakang)

    [Header("Arah (centang kalau terbalik)")]
    public bool invertX = false;
    public bool invertY = false;
    public bool swapAxes = false;

    [Header("Debug")]
    public bool showLog = false;

    SerialPort port;
    Vector2 raw;          // kemiringan terbaru dari sensor (dalam g)
    Vector2 offset;       // hasil kalibrasi
    Vector2 smooth;

    void Start()
    {
        try
        {
            port = new SerialPort(portName, baudRate);
            port.ReadTimeout = 10;
            port.Open();
            Debug.Log("Port " + portName + " berhasil dibuka");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Gagal buka port " + portName + ": " + e.Message);
        }
    }

    void Update()
    {
        ReadSensor();

        // tekan SPACE untuk kalibrasi: posisi sensor saat ini jadi titik nol
        if (Input.GetKeyDown(KeyCode.Space))
        {
            offset = raw;
            Debug.Log("Kalibrasi: titik nol di " + offset);
        }

        Vector2 tilt = raw - offset;
        if (swapAxes) tilt = new Vector2(tilt.y, tilt.x);
        if (invertX) tilt.x = -tilt.x;
        if (invertY) tilt.y = -tilt.y;

        // dead zone
        if (tilt.magnitude < deadZone) tilt = Vector2.zero;
        tilt = Vector2.ClampMagnitude(tilt, 1f);

        // haluskan
        smooth = Vector2.Lerp(smooth, tilt, Time.deltaTime * smoothing);

        // geser: sumbu X sensor -> X Unity, sumbu Y sensor -> Z Unity
        Vector3 move = new Vector3(smooth.x, 0f, smooth.y) * speed * Time.deltaTime;
        Vector3 pos = transform.position + move;
        pos.x = Mathf.Clamp(pos.x, -limit, limit);
        pos.z = Mathf.Clamp(pos.z, -limit, limit);
        transform.position = pos;
    }

    void ReadSensor()
    {
        if (port == null || !port.IsOpen) return;

        try
        {
            // baca semua baris yang menumpuk, simpan yang terbaru
            while (port.BytesToRead > 0)
            {
                string line = port.ReadLine().Trim();
                string[] v = line.Split(',');
                if (v.Length != 3) continue;

                float x = float.Parse(v[0], CultureInfo.InvariantCulture);
                float y = float.Parse(v[1], CultureInfo.InvariantCulture);

                // m/s^2 -> g (hasilnya kira-kira -1 sampai 1)
                raw = new Vector2(x / 9.81f, y / 9.81f);

                if (showLog) Debug.Log("Tilt: " + raw);
            }
        }
        catch (System.TimeoutException) { }
        catch (System.FormatException) { }
    }

    void OnApplicationQuit()
    {
        if (port != null && port.IsOpen) port.Close();
    }
}