using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerFootsteps : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;

    private AudioSource source;

    private void Awake() => source = GetComponent<AudioSource>();

    // Called by Animation Events on the run animation
    public void Footstep()
    {
        if (clips.Length == 0) return;
        source.pitch = Random.Range(0.9f, 1.1f);
        source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }
}