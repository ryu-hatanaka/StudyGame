using System;
using UnityEngine.SceneManagement;

namespace StudyRPG.Presentation
{
    /// <summary>アプリ内のシーン遷移を一元化します。</summary>
    public static class SceneNavigator
    {
        /// <summary>指定されたシーンへ遷移します。</summary>
        public static void Load(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("シーン名が指定されていません。", nameof(sceneName));
            }

            SceneManager.LoadScene(sceneName);
        }
    }
}
