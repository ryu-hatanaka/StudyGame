using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Infrastructure;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>まだ見ていない案内だけを表示し、見終えたことを保存します。</summary>
    internal static class GuideLauncher
    {
        /// <summary>まだ見ていなければ案内を表示します。最後まで見ても、飛ばしても、次からは出しません。</summary>
        public static void ShowOnce(
            UiGuideOverlay overlay,
            string guideId,
            IReadOnlyList<GuidePage> pages,
            Func<GuideTarget, RectTransform[]> findTargets = null)
        {
            GuideService service = new GuideService();
            if (!service.ShouldShow(GameFlowRuntime.SaveData, guideId))
            {
                return;
            }

            overlay.Show(
                new GuideRun(pages),
                findTargets,
                delegate
                {
                    if (service.MarkSeen(GameFlowRuntime.SaveData, guideId))
                    {
                        Save();
                    }
                });
        }

        /// <summary>すべての案内を、もう一度出る状態に戻します。</summary>
        public static void ClearSeen()
        {
            new GuideService().ClearSeen(GameFlowRuntime.SaveData);
            Save();
        }

        /// <summary>案内の記録を保存します。失敗しても遊べるため、記録だけ残して続けます。</summary>
        private static void Save()
        {
            try
            {
                new SaveRepository().Save(GameFlowRuntime.SaveData);
            }
            catch (SaveException exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
