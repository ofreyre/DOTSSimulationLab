using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour, IInstantiable, IInitiable
{
    public static AudioManager instance;
    public int m_maxAudioSources = 10;
    public List<AudioClip> m_clips = new List<AudioClip>();
    public Queue<AudioPlayer> m_audioPlayers;
    public float m_volume = 1;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        float volume = PersistenceManager.instance.Settings.volume;
        m_audioPlayers = new Queue<AudioPlayer>(m_maxAudioSources);
        for (int i = 0; i < m_maxAudioSources; i++)
        {
            AudioPlayer player = AudioPlayer.Create(gameObject, this, volume);
            m_audioPlayers.Enqueue(player);
        }
    }

    public int AddSound(AudioClip clip)
    {
        int index = m_clips.IndexOf(clip);
        if (index == -1)
        {
            m_clips.Add(clip);
            return m_clips.Count - 1;
        }
        else
        {
            return index;
        }
    }

    public void Return(AudioPlayer audioPlayer)
    {
        m_audioPlayers.Enqueue(audioPlayer);
    }

    public void Play(int i)
    {

        if (m_audioPlayers.Count > 0)
        {
            AudioPlayer player = m_audioPlayers.Dequeue();
            player.Play(m_clips[i]);
        }
    }

    public float Volume {
        get { return m_volume; }
        set
        {
            m_volume = value;
            AudioSource[] audioSources = GetComponents<AudioSource>();
            for (int i = 0; i < audioSources.Length; i++)
            {
                audioSources[i].volume = value;
            }
        }
    }
}
