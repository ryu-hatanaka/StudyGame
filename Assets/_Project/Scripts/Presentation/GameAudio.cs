using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudyRPG.Presentation
{
    /// <summary>画面を移っても残り、BGMと効果音を鳴らします。準備前や音源がないときは、何も鳴らさずに続けます。</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const float FADE_SECONDS = 0.5f;
        private const float SOFT_FADE_SECONDS = 1.5f;
        private const float JINGLE_FADE_SECONDS = 0.15f;
        private const float SECOND_SOUND_DELAY_SECONDS = 0.35f;
        private const float JINGLE_GAP_SECONDS = 0.1f;

        // アプリが戻った直後の長い1フレームで、フェードや待ち時間が飛ばないようにする上限。
        private const float MAX_FRAME_SECONDS = 0.1f;

        private static GameAudio _instance;

        private readonly SoundVoicePool _voicePool = new SoundVoicePool();
        private readonly List<SoundId> _jingles = new List<SoundId>();
        private AudioSource[] _voices;
        private AudioSource _musicSource;
        private AudioSource _jingleSource;
        private AudioListener _listener;
        private SoundCatalogAsset _catalog;
        private SoundSettings _settings;
        private MusicId _playingMusic;
        private MusicId _wantedMusic;
        private MusicId _musicAfterJingles;
        private SoundId? _secondSound;
        private float _secondSoundWait;
        private float _jingleWait;
        private float _jingleGain;
        private float _musicFade;
        private float _musicGain;
        private float _fadeInSeconds = FADE_SECONDS;
        private bool _isMusicStarted;
        private bool _isJingleCancelled;
        private bool _isSilent;

        /// <summary>今の音の設定です。変えた後はApplySettingsを呼びます。準備前はnullです。</summary>
        public static SoundSettings Settings
        {
            get { return _instance == null ? null : _instance._settings; }
        }

        /// <summary>音を鳴らす部品を1つだけ作り、保存済みの設定を読み込みます。</summary>
        public static void Initialize(SoundCatalogAsset catalog)
        {
            if (_instance != null)
            {
                return;
            }

            GameObject audioObject = new GameObject("GameAudio");
            DontDestroyOnLoad(audioObject);
            _instance = audioObject.AddComponent<GameAudio>();
            _instance._catalog = catalog;
            _instance._settings = new SoundSettingsRepository().Load();
        }

        /// <summary>練習の間のために、設定に関係なくすべての音を止めます。次の画面の曲が決まるまで、何も鳴らしません。</summary>
        public static void EnterSilence()
        {
            if (_instance != null)
            {
                EnterScreen(MusicId.None);
                _instance._isSilent = true;
            }
        }

        /// <summary>画面の曲へ切り替えます。同じ曲なら途切れさせず、無音からはゆっくり大きくします。前の画面の残りの音は鳴らしません。</summary>
        public static void EnterScreen(MusicId musicId)
        {
            if (_instance != null)
            {
                _instance._isSilent = false;
                _instance.CancelWaitingSounds();
                _instance.ChangeMusic(
                    musicId,
                    _instance._playingMusic == MusicId.None ? SOFT_FADE_SECONDS : FADE_SECONDS);
            }
        }

        /// <summary>前の曲が止まってから、結果画面の音を順番に鳴らします。終わったら指定の曲を小さく始めます。</summary>
        public static void EnterResult(
            IReadOnlyList<SoundId> jingles,
            MusicId musicAfterJingles)
        {
            if (_instance != null)
            {
                EnterScreen(MusicId.None);
                _instance._jingles.AddRange(jingles);
                _instance._musicAfterJingles = musicAfterJingles;
            }
        }

        /// <summary>効果音を1回鳴らします。</summary>
        public static void Play(SoundId soundId)
        {
            if (_instance != null)
            {
                _instance.PlayEffect(soundId);
            }
        }

        /// <summary>答え合わせの音を鳴らします。2つ目は少しずらします。</summary>
        public static void PlayAnswer(IReadOnlyList<SoundId> sounds)
        {
            if (_instance != null)
            {
                _instance.PlayEffect(sounds[0]);
                _instance._secondSound = sounds.Count > 1 ? sounds[1] : (SoundId?)null;
                _instance._secondSoundWait = SECOND_SOUND_DELAY_SECONDS;
            }
        }

        /// <summary>まだ鳴っていない、答え合わせの2つ目の音を取り消します。</summary>
        public static void CancelSecondSound()
        {
            if (_instance != null)
            {
                _instance._secondSound = null;
            }
        }

        /// <summary>変えた設定をすぐに反映して保存します。</summary>
        public static void ApplySettings()
        {
            if (_instance != null)
            {
                _instance.StopEffectsIfOff();
                new SoundSettingsRepository().Save(_instance._settings);
            }
        }

        /// <summary>曲、結果画面の音、効果音を別々に鳴らす部品を用意します。</summary>
        private void Awake()
        {
            AudioListener.pause = false;

            // 画面の切り替え中も曲が途切れないよう、聞き取り役はこの部品が1つだけ持つ。
            _listener = gameObject.AddComponent<AudioListener>();
            DisableOtherListeners();
            _musicSource = CreateSource();
            _musicSource.loop = true;
            _musicSource.priority = 0;
            _jingleSource = CreateSource();
            _voices = new AudioSource[SoundVoicePool.VOICE_COUNT];
            for (int index = 0; index < _voices.Length; index++)
            {
                _voices[index] = CreateSource();
            }
        }

        /// <summary>画面の切り替えの通知を受け取り始めます。</summary>
        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>画面の切り替えの通知を止めます。</summary>
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        /// <summary>アプリが裏に回ったら止め、戻ったら続きから鳴らします。</summary>
        private void OnApplicationPause(bool isPaused)
        {
            AudioListener.pause = isPaused;
        }

        /// <summary>フェードと、順番を待っている音を進めます。</summary>
        private void Update()
        {
            float seconds = Mathf.Min(Time.unscaledDeltaTime, MAX_FRAME_SECONDS);
            UpdateSecondSound(seconds);
            UpdateJingles(seconds);
            UpdateMusic(seconds);
        }

        /// <summary>新しい画面のカメラが持つ聞き取り役を止めます。</summary>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            DisableOtherListeners();
        }

        /// <summary>この部品以外の聞き取り役を止めます。</summary>
        private void DisableOtherListeners()
        {
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                listener.enabled = listener == _listener;
            }
        }

        /// <summary>位置に関係なく同じ大きさで聞こえる音源を作ります。</summary>
        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        /// <summary>次に流す曲と、流し始めの速さを決めます。</summary>
        private void ChangeMusic(MusicId musicId, float fadeInSeconds)
        {
            _wantedMusic = musicId;
            _fadeInSeconds = fadeInSeconds;
        }

        /// <summary>前の画面で待っていた音を捨て、鳴っている途中の結果の音は短く消します。</summary>
        private void CancelWaitingSounds()
        {
            _secondSound = null;
            _jingles.Clear();
            _musicAfterJingles = MusicId.None;
            _jingleWait = 0f;
            _isJingleCancelled = true;
        }

        /// <summary>同時に鳴る数を守って、効果音を鳴らします。</summary>
        private void PlayEffect(SoundId soundId)
        {
            AudioClip clip = GetSound(soundId);
            float gain = SoundRules.GetEffectGain(_settings);
            if (_isSilent || clip == null || gain <= 0f)
            {
                return;
            }

            int voice = _voicePool.Take(soundId, Time.unscaledTimeAsDouble, clip.length);
            if (voice != SoundVoicePool.NO_VOICE)
            {
                _voices[voice].Stop();
                _voices[voice].clip = clip;
                _voices[voice].volume = gain * SoundRules.GetTrim(soundId);
                _voices[voice].Play();
            }
        }

        /// <summary>効果音がオフなら、鳴っている音も止めます。</summary>
        private void StopEffectsIfOff()
        {
            if (SoundRules.GetEffectGain(_settings) > 0f)
            {
                return;
            }

            _jingleSource.Stop();
            foreach (AudioSource voice in _voices)
            {
                voice.Stop();
            }
        }

        /// <summary>少しずらす音を、待ち時間が過ぎたら鳴らします。</summary>
        private void UpdateSecondSound(float seconds)
        {
            if (_secondSound == null)
            {
                return;
            }

            _secondSoundWait -= seconds;
            if (_secondSoundWait <= 0f)
            {
                PlayEffect(_secondSound.Value);
                _secondSound = null;
            }
        }

        /// <summary>結果画面の音を、前の音が終わってから1つずつ鳴らし、最後に曲を小さく始めます。</summary>
        private void UpdateJingles(float seconds)
        {
            if (_isJingleCancelled)
            {
                _jingleGain = Mathf.MoveTowards(_jingleGain, 0f, seconds / JINGLE_FADE_SECONDS);
                if (_jingleGain <= 0f)
                {
                    _jingleSource.Stop();
                    _isJingleCancelled = false;
                }
            }

            _jingleSource.volume = _jingleGain;
            _jingleWait = Mathf.Max(0f, _jingleWait - seconds);
            if (_isJingleCancelled || _jingleWait > 0f || _playingMusic != _wantedMusic)
            {
                return;
            }

            if (_jingles.Count > 0)
            {
                PlayNextJingle();
            }
            else if (_musicAfterJingles != MusicId.None)
            {
                ChangeMusic(_musicAfterJingles, SOFT_FADE_SECONDS);
                _musicAfterJingles = MusicId.None;
            }
        }

        /// <summary>順番の先頭の音を鳴らします。音源がないかオフなら、待たずに次へ進みます。</summary>
        private void PlayNextJingle()
        {
            SoundId soundId = _jingles[0];
            _jingles.RemoveAt(0);
            AudioClip clip = GetSound(soundId);
            float gain = SoundRules.GetEffectGain(_settings);
            if (clip == null || gain <= 0f)
            {
                return;
            }

            _jingleGain = Mathf.Min(1f, gain * SoundRules.GetTrim(soundId));
            _jingleSource.clip = clip;
            _jingleSource.volume = _jingleGain;
            _jingleSource.Play();
            _jingleWait = clip.length + JINGLE_GAP_SECONDS;
        }

        /// <summary>曲を小さくして止めてから、次の曲を流し始めます。</summary>
        private void UpdateMusic(float seconds)
        {
            float gain = SoundRules.GetMusicGain(_settings);
            if (_musicFade <= 0f)
            {
                SwitchMusic(gain > 0f);
            }

            bool isAudible =
                _musicSource.clip != null && _playingMusic == _wantedMusic && gain > 0f;
            _musicFade = Mathf.MoveTowards(
                _musicFade,
                isAudible ? 1f : 0f,
                seconds / (isAudible ? _fadeInSeconds : FADE_SECONDS));

            // オフにしたときも、フェードの間は直前の大きさから下げる。
            if (gain > 0f)
            {
                _musicGain = gain;
            }

            _musicSource.volume = _musicGain * _musicFade;
        }

        /// <summary>聞こえない間に曲を入れ替えます。オフなら止めておき、オンになったら続きから流します。</summary>
        private void SwitchMusic(bool isOn)
        {
            if (_playingMusic != _wantedMusic)
            {
                _playingMusic = _wantedMusic;
                _isMusicStarted = false;
                _musicSource.Stop();
                _musicSource.clip = _catalog == null ? null : _catalog.GetMusic(_playingMusic);
            }

            if (_musicSource.clip == null)
            {
                return;
            }

            if (!isOn)
            {
                _musicSource.Pause();
            }
            else if (_isMusicStarted)
            {
                _musicSource.UnPause();
            }
            else
            {
                _isMusicStarted = true;
                _musicSource.Play();
            }
        }

        /// <summary>効果音の音源を返します。登録がなければnullです。</summary>
        private AudioClip GetSound(SoundId soundId)
        {
            return _catalog == null ? null : _catalog.GetSound(soundId);
        }
    }
}
