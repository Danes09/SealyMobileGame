using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The list of sounds and music the game can play, looked up by name.
/// The asset lives at Assets/Resources/SealyAudioLibrary. Swap a clip here to change a sound; no code changes needed.
/// </summary>
[CreateAssetMenu(menuName = "Sealy Bounce/Audio Library")]
public class AudioLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string name;
        [Tooltip("One is picked at random each time.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
    }

    public List<Entry> sounds = new List<Entry>();
    public List<Entry> music = new List<Entry>();

    public Entry FindSound(string name)
    {
        return sounds.Find(e => e.name == name);
    }

    public Entry FindMusic(string name)
    {
        return music.Find(e => e.name == name);
    }
}
