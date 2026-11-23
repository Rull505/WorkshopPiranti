using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Memutar SFX 3D saat pemain berada dekat objek dan menekan tombol E.
/// Mendukung Input System baru maupun Input Manager lama.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class PlaySFXOnInteract : MonoBehaviour
{
    [SerializeField] private AudioClip interactionSFX;
    [SerializeField] private Transform player;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float maxHearingDistance = 15f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.clip = interactionSFX;

        // Konfigurasi 3D spatial audio
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = maxHearingDistance;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }
    }

    private void Update()
    {
        if (player == null || interactionSFX == null) return;
        if (Vector3.Distance(transform.position, player.position) > interactDistance) return;
        if (!WasInteractPressed()) return;

        audioSource.Play();
        Debug.Log($"Memicu SFX: {interactionSFX.name} pada posisi {transform.position}");
    }

    private static bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}