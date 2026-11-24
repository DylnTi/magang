using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class UIButtonSfx : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    [SerializeField] private AudioClip sound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private Button button;
    private AudioSource audioSource;
    private AudioSource configuredSource;

    private void Awake()
    {
        button = GetComponent<Button>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.enabled = true;
            audioSource.playOnAwake = false;
        }

        if (sound == null && audioSource != null)
            sound = audioSource.clip;
    }

    public void Configure(AudioClip clip, float sfxVolume, AudioSource source = null)
    {
        sound = clip;
        volume = Mathf.Clamp01(sfxVolume);
        configuredSource = source;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            PlaySound();
    }

    public void OnSubmit(BaseEventData eventData) => PlaySound();

    private void PlaySound()
    {
        AudioClip clip = sound != null ? sound : audioSource != null ? audioSource.clip : null;
        if (clip != null && button != null && button.interactable)
            BGMController.PlaySfx(clip, volume, configuredSource);
    }
}