using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private readonly Dictionary<string, AudioClip> audioAssets = new();
        private AudioSource menuAudio, effectAudio;
        private const string SoundKey = "arcade.audio";
        private const string MusicKey = "arcade.music";
        private bool SoundOn => PlayerPrefs.GetInt(SoundKey, 1) != 0;
        private bool MusicOn => PlayerPrefs.GetInt(MusicKey, 1) != 0;

        private void InitializeAudioSettings()
        {
            if (!PlayerPrefs.HasKey(MusicKey))
                SaveSetting(MusicKey, SoundOn);
        }

        private AudioClip LoadGameAudio(string key)
        {
            if (audioAssets.TryGetValue(key, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>("ArcadeArt/Audio/" + key);
            audioAssets.Add(key, clip);
            return clip;
        }

        private AudioSource AddAudioSource(bool loop, float volume)
        {
            var audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = loop;
            audioSource.volume = volume;
            return audioSource;
        }

        private void PlayMenuMusic()
        {
            if (menuAudio == null) menuAudio = AddAudioSource(true, .18f);
            menuAudio.mute = !MusicOn;
            if (menuAudio.clip == null) menuAudio.clip = LoadGameAudio("Shared/bgm");
            if (!menuAudio.isPlaying && menuAudio.clip != null) menuAudio.Play();
        }

        private void StopMenuMusic()
        {
            if (menuAudio != null) menuAudio.Stop();
        }

        private void SetSound(bool enabled)
        {
            SaveSetting(SoundKey, enabled);
            if (effectAudio != null) effectAudio.mute = !enabled;
        }

        private void SetMusic(bool enabled)
        {
            SaveSetting(MusicKey, enabled);
            if (menuAudio != null) menuAudio.mute = !enabled;
            if (beatAudio != null) beatAudio.mute = !enabled;
        }

        private void PlayGameSound(string name, float volume = .7f) => PlaySoundAsset("Shared/" + name, volume);

        private void PlaySoundAsset(string key, float volume = .7f)
        {
            if (!SoundOn) return;
            var clip = LoadGameAudio(key);
            if (clip == null) return;
            if (effectAudio == null) effectAudio = AddAudioSource(false, .75f);
            effectAudio.PlayOneShot(clip, volume);
        }
    }
}
