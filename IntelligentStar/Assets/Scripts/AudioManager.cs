using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip gunShoot;
    public AudioClip zombieDamage;
    public AudioClip playerDamage;
    public AudioClip reload;
    public AudioClip zombieSwipe;

    public void PlaySFX(AudioClip clip)
    {
        sfxSource.PlayOneShot(clip);
    }
}

