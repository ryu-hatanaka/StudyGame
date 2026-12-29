using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>まだ見ていない案内だけを表示し、見終えたことを保存します。</summary>
    internal static class GuideLauncher
    {
        /// <summary>まだ見ていなければ案内を表示します。最後まで見ても、飛ばしても、次からは出しません。</summary>
        /// <param name="onFinished">案内を閉じたとき、または見終えていて出さなかったときに呼びます。</param>
        public static void ShowOnce(
            UiGuideOverlay overlay,
            string guideId,
            IReadOnlyList<GuidePage> pages,
            Func<GuideTarget, RectTransform[]> findTargets = null,
            Action onFinished = null)
        {
            GuideService service = new GuideService();
            if (!service.ShouldShow(GameFlowRuntime.SaveData, guideId))
            {
                onFinished?.Invoke();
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

                    onFinished?.Invoke();
                });
        }

        /// <summary>初めて出た問題の形式なら、答え方の案内を表示します。</summary>
        public static void ShowFormatOnce(UiGuideOverlay overlay, QuestionFormat format)
        {
            if (format == QuestionFormat.PickTwo)
            {
                ShowOnce(overlay, GuideService.PICK_TWO_ID, GuideContent.CreatePickTwoPages());
            }
            else if (format == QuestionFormat.TrueFalse)
            {
                ShowOnce(overlay, GuideService.TRUE_FALSE_ID, GuideContent.CreateTrueFalsePages());
            }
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
