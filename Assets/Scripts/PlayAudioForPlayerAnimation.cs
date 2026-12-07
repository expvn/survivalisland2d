using UnityEngine;

public class PlayAudioForPlayerAnimation : MonoBehaviour
{
    public AudioClip atkClip;
    public AudioClip deadClip;
    AudioSource audioSource;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void PlayAtkSound()
    {
        audioSource.PlayOneShot(atkClip);
    }

    public void PlayDeadSound()
    {
        audioSource.PlayOneShot(deadClip);
    }
}
