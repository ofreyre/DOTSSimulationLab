using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioPlayer : MonoBehaviour
{
    [HideInInspector]
    public AudioSource m_player;
    [HideInInspector]
    public AudioManager m_audioManager;

    public static AudioPlayer Create(GameObject container, AudioManager audioManager, float volume = 1)
    {
        AudioPlayer player = container.AddComponent<AudioPlayer>();
        player.m_player = container.AddComponent<AudioSource>();
        player.m_player.volume = volume;
        player.m_audioManager = audioManager;
        return player;
    }
    
    public void Play(AudioClip clip)
    {
        m_player.clip = clip;
        m_player.Play();
        Invoke("Stop", clip.length * 1.1f);
    }

    public void Stop()
    {
        m_player.Stop();
        m_audioManager.Return(this);
    }
}
