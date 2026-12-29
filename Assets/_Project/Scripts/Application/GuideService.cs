using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>「はじめての案内」を見終えたかを、進捗データへ記録します。</summary>
    public sealed class GuideService
    {
        public const string HOME_ID = "home";
        public const string BATTLE_ID = "battle";
        public const string PRACTICE_ID = "practice";
        public const string RANDOM_ID = "random";
        public const string BADGES_ID = "badges";
        public const string PICK_TWO_ID = "pick_two";
        public const string TRUE_FALSE_ID = "true_false";

        /// <summary>指定した案内をまだ見終えていなければtrueを返します。</summary>
        public bool ShouldShow(SaveData saveData, string guideId)
        {
            ValidateArguments(saveData, guideId);
            return Array.IndexOf(saveData.seenGuides, guideId) < 0;
        }

        /// <summary>指定した案内を見終えたと記録します。すでに記録済みならfalseを返します。</summary>
        public bool MarkSeen(SaveData saveData, string guideId)
        {
            if (!ShouldShow(saveData, guideId))
            {
                return false;
            }

            List<string> seenGuides = new List<string>(saveData.seenGuides) { guideId };
            saveData.seenGuides = seenGuides.ToArray();
            return true;
        }

        /// <summary>すべての案内を、まだ見ていない状態に戻します。</summary>
        public void ClearSeen(SaveData saveData)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            saveData.seenGuides = Array.Empty<string>();
        }

        /// <summary>進捗データと案内のIDが指定されていることを確認します。</summary>
        private static void ValidateArguments(SaveData saveData, string guideId)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            if (string.IsNullOrWhiteSpace(guideId))
            {
                throw new ArgumentException("案内のIDが指定されていません。", nameof(guideId));
            }
        }
    }
}
