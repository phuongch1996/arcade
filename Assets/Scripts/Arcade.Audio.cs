using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private readonly Dictionary<string, AudioClip> audioAssets = new();
        private AudioSource menuAudio, metronome;
        private AudioClip fastPop;
        private const float MenuVolume = .18f;
        private float musicDb, targetMusicDb, musicFadeSpeed;
        // Separate voices keep the pitch of a ringing note independent of the next hit.
        private readonly AudioSource[] effectVoices = new AudioSource[12];
        private int nextVoice;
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
            if (clip == null) Debug.LogWarning("Missing arcade audio clip " + key);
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
            if (menuAudio == null) menuAudio = AddAudioSource(true, MenuVolume);
            SetMusicLevel(0);
            menuAudio.mute = !MusicOn;
            if (menuAudio.clip == null) menuAudio.clip = LoadGameAudio("Shared/bgm");
            if (!menuAudio.isPlaying && menuAudio.clip != null) menuAudio.Play();
        }

        private void SetGameMusicLevel(Game game) => SetMusicLevel(game switch
        {
            Game.Rhythm => -80f,
            Game.MemoryKey => -50f,
            Game.Bounce or Game.StepUp or Game.TowerStack => -20f,
            _ => -10f
        });

        private void SetMusicLevel(float db)
        {
            if (targetMusicDb == db) return;
            targetMusicDb = db;
            musicFadeSpeed = Mathf.Abs(targetMusicDb - musicDb); // One second in dB.
        }

        private void UpdateMusicMix()
        {
            if (menuAudio == null || musicDb == targetMusicDb) return;
            musicDb = Mathf.MoveTowards(musicDb, targetMusicDb, musicFadeSpeed * Time.unscaledDeltaTime);
            menuAudio.volume = musicDb <= -80f ? 0f : MenuVolume * Mathf.Pow(10f, musicDb / 20f);
        }

        private void SetSound(bool enabled)
        {
            SaveSetting(SoundKey, enabled);
            if (metronome != null) metronome.mute = !enabled;
            if (!enabled)
                foreach (var voice in effectVoices)
                    if (voice != null) voice.Stop();
        }

        private void SetMusic(bool enabled)
        {
            SaveSetting(MusicKey, enabled);
            if (menuAudio != null) menuAudio.mute = !enabled;
            if (beatAudio != null) beatAudio.mute = !enabled;
        }

        private void PlayGameSound(string name, float volume = .7f, float pitch = 1f) =>
            PlaySoundAsset("Shared/" + name, volume, pitch);

        private void PlaySoundAsset(string key, float volume = .7f, float pitch = 1f)
        {
            if (!SoundOn) return;
            var clip = LoadGameAudio(key);
            if (clip == null) return;
            // Unity limits AudioSource.pitch to 3. Above that, use the same PCM at twice
            // the sample rate so late Element Clash combos can reach the original 5x.
            if (pitch > 3f && key == "Shared/pop")
            {
                if (fastPop == null)
                {
                    var samples = new float[clip.samples * clip.channels];
                    if (clip.GetData(samples, 0))
                    {
                        fastPop = AudioClip.Create("Fast pop", clip.samples, clip.channels, clip.frequency * 2, false);
                        fastPop.SetData(samples, 0);
                    }
                }
                if (fastPop != null)
                {
                    clip = fastPop;
                    pitch = Mathf.Min(pitch, 5f) * .5f;
                }
            }
            int index = nextVoice;
            for (int n = 0; n < effectVoices.Length; n++)
            {
                if (effectVoices[index] == null || !effectVoices[index].isPlaying) break;
                index = (index + 1) % effectVoices.Length;
            }
            nextVoice = (index + 1) % effectVoices.Length;
            var voice = effectVoices[index];
            if (voice == null) voice = effectVoices[index] = AddAudioSource(false, 1f);
            voice.clip = clip;
            voice.pitch = Mathf.Clamp(pitch, .1f, 3f);
            voice.volume = .75f * volume;
            voice.Play();
        }

        private void PlayRoundResult(bool won)
        {
            // Keep sound decisions separate from rewards and score persistence.
            string sound = current switch
            {
                Game.TicTacToe when !winStroke => "tied",
                Game.Coreball => score >= level.goal ? "won" : "lost",
                _ => won ? "won" : "lost"
            };
            PlayGameSound(sound);
        }
    }
}
