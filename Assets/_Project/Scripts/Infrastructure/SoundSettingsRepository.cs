using System;
using System.IO;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Infrastructure
{
    /// <summary>音の設定を、進捗のセーブとは別のファイルへ保存します。進捗のリセットと復元の対象にはなりません。</summary>
    public sealed class SoundSettingsRepository
    {
        private const string FILE_NAME = "sound-settings.json";

        private readonly string _path;

        /// <summary>UnityのpersistentDataPathを保存先として作成します。</summary>
        public SoundSettingsRepository()
            : this(Application.persistentDataPath)
        {
        }

        /// <summary>指定ディレクトリを保存先として作成します。</summary>
        public SoundSettingsRepository(string directory)
        {
            _path = Path.Combine(directory, FILE_NAME);
        }

        /// <summary>設定を読み込みます。ファイルがないか読めない場合は、初期の設定で続けます。</summary>
        public SoundSettings Load()
        {
            try
            {
                if (File.Exists(_path))
                {
                    SoundSettings settings = new SoundSettings();
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(_path), settings);
                    settings.musicVolume = SoundSettings.ClampVolume(settings.musicVolume);
                    settings.effectVolume = SoundSettings.ClampVolume(settings.effectVolume);
                    return settings;
                }
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                Debug.LogWarning("音の設定を読み込めないため、初期の設定を使います: " + exception.Message);
            }

            return new SoundSettings();
        }

        /// <summary>設定を保存します。失敗しても遊べるため、記録だけ残して続けます。</summary>
        public void Save(SoundSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, JsonUtility.ToJson(settings, true));
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                Debug.LogWarning("音の設定を保存できませんでした: " + exception.Message);
            }
        }

        /// <summary>読み書きの失敗か、内容の破損であればtrueを返します。</summary>
        private static bool IsFileProblem(Exception exception)
        {
            return exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException;
        }
    }
}
