using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonSounds : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private AudioClip[] hoverClips;
    [SerializeField] private AudioClip[] clickClips;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;

    // Shared and persistent, so a click isn't cut off when its menu closes
    private static AudioSource source;

    private Selectable selectable;
    // Saved each frame, because a click handler can disable the button before we play
    private bool wasInteractable = true;

    // Buttons with no clips assigned (such as ones built in code) load them from Resources
    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (hoverClips == null || hoverClips.Length == 0) hoverClips = LoadClips("Hover");
        if (clickClips == null || clickClips.Length == 0) clickClips = LoadClips("Click");
    }

    private void OnEnable() => RememberState();
    private void LateUpdate() => RememberState();
    private void RememberState() => wasInteractable = selectable == null || selectable.IsInteractable();

    // A folder named after the button wins over the Default folder
    private AudioClip[] LoadClips(string type)
    {
        AudioClip[] own = Resources.LoadAll<AudioClip>($"UISounds/{name}/{type}");
        return own.Length > 0 ? own : Resources.LoadAll<AudioClip>($"UISounds/Default/{type}");
    }

    public void OnPointerEnter(PointerEventData eventData) => Play(hoverClips);
    public void OnPointerClick(PointerEventData eventData) => Play(clickClips);
    public void OnSubmit(BaseEventData eventData) => Play(clickClips); // keyboard/gamepad

    private void Play(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clip == null || !wasInteractable) return;

        if (source == null)
        {
            GameObject host = new GameObject("UI Audio");
            DontDestroyOnLoad(host);
            source = host.AddComponent<AudioSource>();
            source.ignoreListenerPause = true;
        }
        source.PlayOneShot(clip, volume);
    }
}