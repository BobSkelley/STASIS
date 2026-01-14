using UnityEngine;

public class ScannerMechanic : MonoBehaviour
{
    [Header("Settings")]
    public float scanRange = 5f;
    public LayerMask clueLayer;
    public Transform cameraTransform;

    [Header("Audio Settings")]
    public AudioSource scannerAudio;
    public float maxVolume = 0.5f;
    [Tooltip("How fast the sound fades. Higher = More Exponential (Steeper fade)")]
    public float volumeCurve = 3.0f;

    [Header("Looping (Seconds)")]
    public float loopStart = 2.0f; // Start of the "good" part of the hum
    public float loopEnd = 8.0f;   // End of the "good" part (before it fades out)

    // Internal
    private bool isHoveringClue = false;

    void Update()
    {
        HandleScanning();
        HandleLooping();
    }

    void HandleLooping()
    {
        // Custom Loop Logic: If we pass the loop end, jump back to loop start
        // This avoids the "fade out" at the end of your audio file
        if (scannerAudio.isPlaying && scannerAudio.time >= loopEnd)
        {
            scannerAudio.time = loopStart;
        }
    }

    void HandleScanning()
    {
        RaycastHit hit;
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, scanRange, clueLayer))
        {
            isHoveringClue = true;

            // 1. EXPONENTIAL FADE CALCULATION
            // Normalized distance (0 = far away, 1 = very close)
            float normalizedDist = 1f - (hit.distance / scanRange);
            normalizedDist = Mathf.Clamp01(normalizedDist);

            // Apply Power Curve (Exponential Rise)
            // If curve is 3: 0.5 input becomes 0.125 volume (Quiet at distance, loud only when close)
            float finalVolume = Mathf.Pow(normalizedDist, volumeCurve) * maxVolume;

            if (!scannerAudio.isPlaying)
            {
                scannerAudio.time = loopStart; // Start in the loop instantly
                scannerAudio.Play();
            }

            scannerAudio.volume = finalVolume;
            // Pitch rises slightly as you get closer (0.8 to 1.2)
            scannerAudio.pitch = 0.8f + (normalizedDist * 0.4f);

            // 2. INTERACTION
            if (Input.GetMouseButtonDown(1))
            {
                ClueObject clue = hit.collider.GetComponent<ClueObject>();
                if (clue != null && clue.voiceLog != null && !clue.hasBeenPlayed)
                {
                    scannerAudio.PlayOneShot(clue.voiceLog);
                    clue.hasBeenPlayed = true;
                }
            }
        }
        else
        {
            isHoveringClue = false;
            // Smooth fade out when looking away
            scannerAudio.volume = Mathf.Lerp(scannerAudio.volume, 0f, Time.deltaTime * 5f);
            if (scannerAudio.volume < 0.001f) scannerAudio.Stop();
        }
    }
}