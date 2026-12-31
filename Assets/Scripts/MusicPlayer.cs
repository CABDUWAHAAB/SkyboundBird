using UnityEngine;

// Survives the scene reset after a crash, so the music keeps looping without a restart.
[RequireComponent(typeof(AudioSource))]
public sealed class MusicPlayer : MonoBehaviour
{
    static MusicPlayer current;

    void Awake()
    {
        if (current != null)
        {
            Destroy(gameObject);
            return;
        }

        current = this;
        DontDestroyOnLoad(gameObject);
        GetComponent<AudioSource>().Play();
    }
}
