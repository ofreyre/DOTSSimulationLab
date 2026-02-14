using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BtnPlayAudio : MonoBehaviour
{
    public AudioClip m_clip;
    AudioSource m_audioPlayer;

    void Start()
    {
        m_audioPlayer = gameObject.AddComponent<AudioSource>();
        m_audioPlayer.clip = m_clip;
    }

    public void OnClick()
    {
        m_audioPlayer.Play();
    }
}
