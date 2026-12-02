using UnityEngine;

namespace Cloudora.Services
{
    public sealed class GameFeedbackService : MonoBehaviour
    {
        [SerializeField] private AudioClip selectClip;
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip invalidClip;
        [SerializeField] private AudioClip solvedClip;
        [SerializeField] private AudioClip completeClip;

        // Matches the music gain measured in the effects/music preview mix.
        private const float MusicVolume = 0.49f;
        private AudioSource _source;
        private AudioSource _music;

        public bool SoundEnabled
        {
            get => PlayerPrefs.GetInt("cloudora.sound", 1) == 1;
            set => PlayerPrefs.SetInt("cloudora.sound", value ? 1 : 0);
        }

        public bool MusicEnabled
        {
            get => PlayerPrefs.GetInt("cloudora.music", 1) == 1;
            set
            {
                PlayerPrefs.SetInt("cloudora.music", value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) _music.Play(); else _music.Stop();
            }
        }

        public bool HapticsEnabled
        {
            get => PlayerPrefs.GetInt("cloudora.haptics", 1) == 1;
            set => PlayerPrefs.SetInt("cloudora.haptics", value ? 1 : 0);
        }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            selectClip = Resources.Load<AudioClip>("Audio/sfx_select");
            moveClip = Resources.Load<AudioClip>("Audio/sfx_move");
            invalidClip = Resources.Load<AudioClip>("Audio/sfx_invalid");
            solvedClip = Resources.Load<AudioClip>("Audio/sfx_solved");
            completeClip = Resources.Load<AudioClip>("Audio/sfx_complete");
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = MusicVolume;
            _music.clip = Resources.Load<AudioClip>("Audio/music_main");
            if (MusicEnabled) _music.Play();
        }

        public void Select() => Play(selectClip);
        public void Move() => Play(moveClip);
        public void Solved() => Play(solvedClip);
        public void Complete() => Play(completeClip);

        public void Invalid()
        {
            Play(invalidClip);
            if (HapticsEnabled && Application.isMobilePlatform)
            {
                Handheld.Vibrate();
            }
        }

        private void Play(AudioClip clip)
        {
            if (SoundEnabled && clip != null)
            {
                _source.PlayOneShot(clip);
            }
        }
    }
}
