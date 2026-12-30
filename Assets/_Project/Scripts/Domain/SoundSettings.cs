using System;

namespace StudyRPG.Domain
{
    /// <summary>BGMと効果音の、オン・オフと音量です。進捗のセーブとは別に保存します。</summary>
    [Serializable]
    public sealed class SoundSettings
    {
        public const int MAX_VOLUME = 100;
        public const int VOLUME_STEP = 10;
        public const int DEFAULT_VOLUME = 70;

        public bool isMusicOn = true;
        public int musicVolume = DEFAULT_VOLUME;
        public bool isEffectOn = true;
        public int effectVolume = DEFAULT_VOLUME;

        /// <summary>音量を1段階変えた値を、0から最大の範囲で返します。</summary>
        public static int StepVolume(int volume, bool isUp)
        {
            return ClampVolume(volume + (isUp ? VOLUME_STEP : -VOLUME_STEP));
        }

        /// <summary>音量を、0から最大の範囲に収めます。</summary>
        public static int ClampVolume(int volume)
        {
            return Math.Max(0, Math.Min(MAX_VOLUME, volume));
        }
    }
}
