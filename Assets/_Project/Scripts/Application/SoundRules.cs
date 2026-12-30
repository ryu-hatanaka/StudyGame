using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>どの画面と出来事で、どの曲と効果音を、どの順番と大きさで鳴らすかを決めます。</summary>
    public static class SoundRules
    {
        // 初期の音量で、BGMも効果音も元の音源の約-8dBになる倍率。
        private const float MUSIC_DEFAULT_GAIN = 0.4f;
        private const float EFFECT_DEFAULT_GAIN = 0.4f;

        // 自分で処理に合わせて鳴らすため、押しただけでは鳴らさないボタン。
        private static readonly string[] SilentButtonPrefixes =
        {
            "BattleChoice",
            "AnswerConfirmButton",
            "SettingsHoldButton",
            "SettingsEffect"
        };

        private static readonly string[] BackButtonSuffixes =
        {
            "BackButton",
            "CloseButton",
            "CancelButton",
            "AbortNoButton"
        };

        /// <summary>ボタンを押したときの音を返します。鳴らさないボタンではnullです。</summary>
        public static SoundId? GetButtonSound(string buttonName)
        {
            if (Array.Exists(
                SilentButtonPrefixes,
                prefix => buttonName.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return null;
            }

            return Array.Exists(
                BackButtonSuffixes,
                suffix => buttonName.EndsWith(suffix, StringComparison.Ordinal))
                    ? SoundId.Back
                    : SoundId.Button;
        }

        /// <summary>答え合わせの音を返します。2つ目があれば、1つ目から少しずらして鳴らします。</summary>
        public static IReadOnlyList<SoundId> GetAnswerSounds(BattleAnswerResult answer)
        {
            List<SoundId> sounds = new List<SoundId>
            {
                answer.IsCorrect ? SoundId.Correct : SoundId.Wrong
            };
            if (answer.DamageToRival > 0 && answer.Tactic == BattleTactic.Special)
            {
                sounds.Add(SoundId.Special);
            }
            else if (answer.DamageToRival > 0 && answer.ComboBonus > 0)
            {
                sounds.Add(SoundId.Combo);
            }
            else if (answer.DamageToPlayer > 0 && answer.IsRivalCorrect && answer.IsRivalSpecialUsed)
            {
                sounds.Add(SoundId.RivalSpecial);
            }

            return sounds;
        }

        /// <summary>対戦の結果画面で続けて鳴らす音を、勝敗、レベルアップ、バッジの順に、起きた分だけ返します。バッジは何個でも1回です。</summary>
        public static IReadOnlyList<SoundId> GetBattleResultSounds(
            BattleResult result,
            bool hasLevelUp,
            bool hasNewBadge)
        {
            List<SoundId> sounds = new List<SoundId>
            {
                result.isVictory ? SoundId.Victory : result.isDraw ? SoundId.Draw : SoundId.Defeat
            };
            if (hasLevelUp)
            {
                sounds.Add(SoundId.LevelUp);
            }

            if (hasNewBadge)
            {
                sounds.Add(SoundId.Badge);
            }

            return sounds;
        }

        /// <summary>設定に応じたBGMの倍率を返します。オフなら0です。</summary>
        public static float GetMusicGain(SoundSettings settings)
        {
            return settings.isMusicOn ? GetGain(settings.musicVolume, MUSIC_DEFAULT_GAIN) : 0f;
        }

        /// <summary>設定に応じた効果音の倍率を返します。オフなら0です。</summary>
        public static float GetEffectGain(SoundSettings settings)
        {
            return settings.isEffectOn ? GetGain(settings.effectVolume, EFFECT_DEFAULT_GAIN) : 0f;
        }

        /// <summary>音ごとの大きさの違いをそろえる倍率を返します。元の音源で特に大きく聞こえる音だけを下げます。</summary>
        public static float GetTrim(SoundId soundId)
        {
            switch (soundId)
            {
                case SoundId.Correct:
                    return 0.9f;
                case SoundId.Wrong:
                    return 0.75f;
                case SoundId.Tactic:
                    return 0.7f;
                default:
                    return 1f;
            }
        }

        /// <summary>初期の音量で指定の倍率になり、上げ下げが耳で均等に感じやすいよう、音量の2乗で変えます。</summary>
        private static float GetGain(int volume, float defaultGain)
        {
            float ratio = SoundSettings.ClampVolume(volume) / (float)SoundSettings.DEFAULT_VOLUME;
            return Math.Min(1f, defaultGain * ratio * ratio);
        }
    }
}
