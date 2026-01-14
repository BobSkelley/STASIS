using UnityEngine;

public class ClueObject : MonoBehaviour
{
    [Header("Clue Data")]
    public AudioClip voiceLog; // The specific Vecna line for this object
    [TextArea] public string subtitleText; // What appears on screen (optional for later)
    public bool hasBeenPlayed = false;
}