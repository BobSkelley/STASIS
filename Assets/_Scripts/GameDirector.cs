using UnityEngine;
using UnityEngine.Rendering; // For Volume Control
using UnityEngine.Rendering.Universal; // For Depth of Field
using System.Collections;

public class GameDirector : MonoBehaviour
{
    [Header("Scene Objects")]
    public GameObject scannerProp;      // Table Scanner
    public GameObject scannerHandModel; // Hand Scanner (Visual)
    public Light playerFlashlight;      // The actual spotlight on the camera
    public Light tableSpotlight;        // The overhead light

    [Header("Environment Switch")]
    public GameObject voidFloor;        // The black floor we start on
    public GameObject realRoomGroup;    // The parent object of the actual level

    [Header("UI & FX")]
    public RectTransform topEyelid;
    public RectTransform bottomEyelid;
    public Volume globalVolume;         // Drag your Global Volume here

    [Header("Audio")]
    public AudioSource narratorSource;
    public AudioSource sfxSource;
    public AudioClip subBassSwell;
    public AudioClip voiceWakeUp;
    public AudioClip sfxLightZap;
    public AudioClip voicePickItUp;
    public AudioClip voiceWelcome;

    [Header("Timing")]
    public float initialSilence = 2.0f;
    public float eyeOpenDuration = 3.0f;

    // Internal
    private bool waitingForPickup = false;
    private DepthOfField dof; // To control blur

    void Start()
    {
        // 1. INITIAL BLACKOUT STATE
        RenderSettings.ambientLight = Color.black;

        // Hide Real Room, Show Void
        if (realRoomGroup) realRoomGroup.SetActive(false);
        if (voidFloor) voidFloor.SetActive(true);

        // Hide Hand, Show Table Prop
        scannerProp.SetActive(true);
        scannerHandModel.SetActive(false);

        // Lights OFF
        playerFlashlight.enabled = false;
        tableSpotlight.enabled = false;

        // UI: Eyes Closed (Cover screen)
        topEyelid.sizeDelta = new Vector2(topEyelid.sizeDelta.x, Screen.height / 1.5f);
        bottomEyelid.sizeDelta = new Vector2(bottomEyelid.sizeDelta.x, Screen.height / 1.5f);

        // Blur ON
        if (globalVolume.profile.TryGet(out dof))
        {
            dof.active = true;
            dof.focusDistance.value = 0.1f; // Very blurry
        }

        StartCoroutine(IntroSequence());
    }

    IEnumerator IntroSequence()
    {
        // WAIT IN DARKNESS
        yield return new WaitForSeconds(initialSilence);

        // PLAY BASS
        sfxSource.PlayOneShot(subBassSwell);

        // ANIMATE EYES OPENING (Over 3 seconds)
        float elapsedTime = 0f;
        float startHeight = Screen.height / 1.5f;

        while (elapsedTime < eyeOpenDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / eyeOpenDuration;

            // Open Eyelids (Shrink height to 0)
            float currentHeight = Mathf.Lerp(startHeight, 0f, progress);
            topEyelid.sizeDelta = new Vector2(topEyelid.sizeDelta.x, currentHeight);
            bottomEyelid.sizeDelta = new Vector2(bottomEyelid.sizeDelta.x, currentHeight);

            // Fade Blur (Focus Distance goes from 0.1 to 10)
            if (dof != null) dof.focusDistance.value = Mathf.Lerp(0.1f, 5f, progress);

            yield return null;
        }

        // EYES FULLY OPEN
        if (dof != null) dof.active = false; // Turn off blur completely

        // NARRATOR: "Wake up..."
        yield return new WaitForSeconds(1f);
        narratorSource.clip = voiceWakeUp;
        narratorSource.Play();
        yield return new WaitForSeconds(voiceWakeUp.length + 0.5f);

        // LIGHT ZAP
        sfxSource.PlayOneShot(sfxLightZap);
        tableSpotlight.enabled = true; // Only the table is visible
        yield return new WaitForSeconds(1f);

        // "Pick it up..."
        narratorSource.clip = voicePickItUp;
        narratorSource.Play();

        waitingForPickup = true;
    }

    void Update()
    {
        if (waitingForPickup && Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 4f))
            {
                if (hit.collider.gameObject == scannerProp)
                {
                    PickupScanner();
                }
            }
        }
    }

    void PickupScanner()
    {
        waitingForPickup = false;

        // 1. VISUAL SWAP
        scannerProp.SetActive(false);
        scannerHandModel.SetActive(true);

        // 2. LIGHTING SWAP (The Reveal)
        tableSpotlight.enabled = false; // Kill overhead light
        playerFlashlight.enabled = true; // Turn on Player Flashlight

        // 3. REALITY SHIFT (Void -> Room)
        voidFloor.SetActive(false);
        realRoomGroup.SetActive(true); // The room appears around you

        // 4. AUDIO
        narratorSource.clip = voiceWelcome;
        narratorSource.Play();
    }
}