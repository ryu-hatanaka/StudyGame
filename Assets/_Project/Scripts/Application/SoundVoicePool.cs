using System;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>効果音を鳴らす枠の数を限り、同じ音が重なって大きくならないように割り当てます。</summary>
    public sealed class SoundVoicePool
    {
        public const int VOICE_COUNT = 4;
        public const int NO_VOICE = -1;

        // この間隔より短い連打では、鳴り始めたばかりの音をそのまま続ける。
        private const double MINIMUM_INTERVAL_SECONDS = 0.06d;

        private readonly SoundId?[] _soundIds = new SoundId?[VOICE_COUNT];
        private readonly double[] _startTimes = new double[VOICE_COUNT];
        private readonly double[] _endTimes = new double[VOICE_COUNT];

        /// <summary>鳴らす枠の番号を返します。同じ音が鳴っていれば同じ枠で頭から鳴らし直し、空きがなければ最も古い音を止めて使います。</summary>
        /// <returns>鳴らさないときはNO_VOICEです。</returns>
        public int Take(SoundId soundId, double now, double length)
        {
            int voice = 0;
            for (int index = 0; index < VOICE_COUNT; index++)
            {
                bool isPlaying = _soundIds[index] != null && _endTimes[index] > now;
                if (isPlaying && _soundIds[index] == soundId)
                {
                    if (now - _startTimes[index] < MINIMUM_INTERVAL_SECONDS)
                    {
                        return NO_VOICE;
                    }

                    voice = index;
                    break;
                }

                // 終わった枠は「最も古い」とみなし、空きを先に使う。
                if (GetPriorityTime(index, now) < GetPriorityTime(voice, now))
                {
                    voice = index;
                }
            }

            _soundIds[voice] = soundId;
            _startTimes[voice] = now;
            _endTimes[voice] = now + Math.Max(0d, length);
            return voice;
        }

        /// <summary>鳴っている枠は始まった時刻、空いている枠はそれより必ず小さい値を返します。</summary>
        private double GetPriorityTime(int index, double now)
        {
            return _soundIds[index] != null && _endTimes[index] > now
                ? _startTimes[index]
                : double.MinValue;
        }
    }
}
