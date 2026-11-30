using System;
using System.Globalization;
using System.IO;
using System.Text;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Infrastructure
{
    /// <summary>端末のpersistentDataPathにセーブを保存し、バックアップと移行を扱います。</summary>
    public sealed class SaveRepository
    {
        private const string SAVE_FILE_NAME = "save.json";
        private const string TEMP_FILE_NAME = "save.json.tmp";
        private const string BACKUP_FILE_NAME = "save.json.bak";

        private readonly string _savePath;
        private readonly string _tempPath;
        private readonly string _backupPath;
        private readonly SaveMigration _migration;

        /// <summary>UnityのpersistentDataPathを保存先としてリポジトリを作成します。</summary>
        public SaveRepository()
            : this(Application.persistentDataPath)
        {
        }

        /// <summary>指定ディレクトリを保存先とするリポジトリを作成します。</summary>
        public SaveRepository(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
            {
                throw new ArgumentException("セーブディレクトリが指定されていません。", nameof(saveDirectory));
            }

            _savePath = Path.Combine(saveDirectory, SAVE_FILE_NAME);
            string saveParentDirectory = Path.GetDirectoryName(_savePath) ?? ".";
            _tempPath = Path.Combine(saveParentDirectory, TEMP_FILE_NAME);
            _backupPath = Path.Combine(saveParentDirectory, BACKUP_FILE_NAME);
            _migration = new SaveMigration();
        }

        public string SavePath => _savePath;
        public string BackupPath => _backupPath;

        /// <summary>既存セーブを読み込み、存在しない場合は初期セーブを作成します。</summary>
        public SaveData Load()
        {
            if (!File.Exists(_savePath))
            {
                SaveData initialData = SaveData.CreateForNewUser();
                Save(initialData);
                return initialData;
            }

            try
            {
                string json = File.ReadAllText(_savePath);
                return ParseSaveData(json, "セーブJSON");
            }
            catch (SaveException)
            {
                Debug.LogError("セーブデータの読み込みに失敗しました。");
                throw;
            }
            catch (Exception exception)
            {
                InvalidSaveDataException saveException =
                    new InvalidSaveDataException("セーブJSONが破損しています。", exception);
                Debug.LogException(saveException);
                throw saveException;
            }
        }

        /// <summary>検証済みデータを一時ファイル経由で保存し、直前のデータをバックアップします。</summary>
        public void Save(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.schemaVersion != SaveData.CURRENT_SCHEMA_VERSION)
            {
                throw new UnsupportedSaveSchemaException(data.schemaVersion);
            }

            SaveMigration.ValidateCurrentSchema(data);

            try
            {
                string directory = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(_tempPath, json);

                // 新しいデータの確定前に現在の保存内容を退避し、失敗時の復旧元を残す。
                if (File.Exists(_savePath))
                {
                    File.Copy(_savePath, _backupPath, true);
                }

                // 書き込み済みの一時ファイルだけを最後に切り替え、途中状態を公開しない。
                ReplaceFileAtomically(_tempPath, _savePath);
            }
            catch (SaveException)
            {
                throw;
            }
            catch (Exception exception)
            {
                if (File.Exists(_tempPath))
                {
                    try
                    {
                        File.Delete(_tempPath);
                    }
                    catch
                    {
                        // 元データとバックアップを優先し、削除失敗は保存失敗ログへ残す。
                    }
                }

                SaveIoException saveException =
                    new SaveIoException("セーブの保存に失敗しました。", exception);
                Debug.LogException(saveException);
                throw saveException;
            }
        }

        /// <summary>バックアップを検証して現在のセーブとして復元します。</summary>
        public SaveData RestoreBackup()
        {
            if (!File.Exists(_backupPath))
            {
                throw new InvalidSaveDataException("復元可能なバックアップがありません。");
            }

            try
            {
                string json = File.ReadAllText(_backupPath);
                SaveData restored = ParseSaveData(json, "バックアップJSON");

                string restoreTempPath = _tempPath + ".restore";
                File.WriteAllText(restoreTempPath, JsonUtility.ToJson(restored, true));
                ReplaceFileAtomically(restoreTempPath, _savePath);
                return restored;
            }
            catch (SaveException)
            {
                throw;
            }
            catch (Exception exception)
            {
                SaveIoException saveException =
                    new SaveIoException("バックアップからの復元に失敗しました。", exception);
                Debug.LogException(saveException);
                throw saveException;
            }
        }

        /// <summary>JSONのルート版番号を確認してから解析・移行・検証します。</summary>
        private SaveData ParseSaveData(string json, string sourceName)
        {
            // JsonUtilityは欠落したintを0にするため、移行処理より先にJSON上のキーを確認する。
            if (!TryReadRootSchemaVersion(json, out int schemaVersion))
            {
                throw new InvalidSaveDataException(
                    sourceName + "にルートschemaVersionがありません、または整数値ではありません。");
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception exception)
            {
                throw new InvalidSaveDataException(sourceName + "の解析に失敗しました。", exception);
            }

            if (data == null)
            {
                throw new InvalidSaveDataException(sourceName + "の解析に失敗しました。");
            }

            if (data.schemaVersion != schemaVersion)
            {
                throw new InvalidSaveDataException(sourceName + "のschemaVersionが不正です。");
            }

            return _migration.Migrate(data, schemaVersion);
        }

        /// <summary>ルートJSONオブジェクトに明示された整数schemaVersionを読み取ります。</summary>
        private static bool TryReadRootSchemaVersion(string json, out int schemaVersion)
        {
            schemaVersion = 0;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            int rootIndex = 0;
            SkipWhitespace(json, ref rootIndex);
            if (rootIndex >= json.Length || json[rootIndex++] != '{')
            {
                return false;
            }

            for (int index = rootIndex; index < json.Length; index++)
            {
                if (!TryReadPropertyHeader(json, ref index, out string propertyName))
                {
                    return false;
                }

                if (propertyName == "schemaVersion")
                {
                    int valueStart = index;
                    int valueEnd = valueStart;
                    for (int cursor = valueStart;
                         cursor < json.Length &&
                         !char.IsWhiteSpace(json[cursor]) &&
                         json[cursor] != ',' &&
                         json[cursor] != '}';
                         cursor++)
                    {
                        valueEnd = cursor + 1;
                    }

                    string value = json.Substring(valueStart, valueEnd - valueStart);
                    return int.TryParse(
                        value,
                        NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture,
                        out schemaVersion);
                }

                // 他の値を丸ごと読み飛ばし、入れ子の同名キーをルート版番号と誤認しない。
                if (!SkipJsonValue(json, ref index))
                {
                    return false;
                }

                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] != ',')
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>JSONプロパティ名と区切り記号を読み、値の開始位置へ進めます。</summary>
        private static bool TryReadPropertyHeader(
            string json,
            ref int index,
            out string propertyName)
        {
            propertyName = null;
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] == '}')
            {
                return false;
            }

            if (!TryReadPropertyName(json, ref index, out propertyName))
            {
                return false;
            }

            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index++] != ':')
            {
                return false;
            }

            SkipWhitespace(json, ref index);
            return true;
        }

        /// <summary>JSON文字列からプロパティ名を取り出してエスケープを復元します。</summary>
        private static bool TryReadPropertyName(string json, ref int index, out string propertyName)
        {
            propertyName = null;
            if (index >= json.Length || json[index++] != '"')
            {
                return false;
            }

            StringBuilder builder = new StringBuilder();
            for (int cursor = index; cursor < json.Length; cursor++)
            {
                char character = json[cursor];
                if (character == '"')
                {
                    index = cursor + 1;
                    propertyName = builder.ToString();
                    return true;
                }

                if (character == '\\')
                {
                    if (!TryReadEscapedCharacter(json, ref cursor, builder))
                    {
                        return false;
                    }
                }
                else
                {
                    if (character < 0x20)
                    {
                        return false;
                    }

                    builder.Append(character);
                }
            }

            index = json.Length;
            return false;
        }

        /// <summary>JSON文字列内のエスケープ表記を1文字へ変換します。</summary>
        private static bool TryReadEscapedCharacter(string json, ref int cursor, StringBuilder builder)
        {
            int escapeIndex = cursor + 1;
            if (escapeIndex >= json.Length)
            {
                return false;
            }

            char escape = json[escapeIndex++];
            switch (escape)
            {
                case '"':
                case '\\':
                case '/':
                    builder.Append(escape);
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'u':
                    if (escapeIndex + 4 > json.Length ||
                        !int.TryParse(
                            json.Substring(escapeIndex, 4),
                            NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture,
                            out int codePoint))
                    {
                        return false;
                    }

                    builder.Append((char)codePoint);
                    cursor = escapeIndex + 3;
                    return true;
                default:
                    return false;
            }

            cursor = escapeIndex - 1;
            return true;
        }

        /// <summary>文字列や入れ子構造を考慮してJSON値1つを読み飛ばします。</summary>
        private static bool SkipJsonValue(string json, ref int index)
        {
            if (index >= json.Length)
            {
                return false;
            }

            if (json[index] == '"')
            {
                return SkipJsonString(json, ref index);
            }

            int objectDepth = 0;
            int arrayDepth = 0;
            bool insideString = false;
            bool escaped = false;

            for (int cursor = index; cursor < json.Length; cursor++)
            {
                char character = json[cursor];
                if (insideString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (character == '\\')
                    {
                        escaped = true;
                    }
                    else if (character == '"')
                    {
                        insideString = false;
                    }
                }
                else if (character == '"')
                {
                    insideString = true;
                }
                else if (character == '{')
                {
                    objectDepth++;
                }
                else if (character == '[')
                {
                    arrayDepth++;
                }
                else if (character == '}')
                {
                    if (objectDepth == 0 && arrayDepth == 0)
                    {
                        index = cursor;
                        return true;
                    }

                    objectDepth--;
                }
                else if (character == ']')
                {
                    if (arrayDepth == 0)
                    {
                        index = cursor;
                        return false;
                    }

                    arrayDepth--;
                }
                else if (character == ',' && objectDepth == 0 && arrayDepth == 0)
                {
                    index = cursor;
                    return true;
                }
                else if (char.IsWhiteSpace(character) && objectDepth == 0 && arrayDepth == 0)
                {
                    index = cursor;
                    return true;
                }

                if (!insideString && objectDepth == 0 && arrayDepth == 0 &&
                    (character == '}' || character == ']'))
                {
                    index = cursor + 1;
                    return true;
                }
            }

            index = json.Length;
            return objectDepth == 0 && arrayDepth == 0 && !insideString;
        }

        /// <summary>終端引用符とエスケープを考慮してJSON文字列を読み飛ばします。</summary>
        private static bool SkipJsonString(string json, ref int index)
        {
            if (index >= json.Length || json[index++] != '"')
            {
                return false;
            }

            for (int cursor = index; cursor < json.Length; cursor++)
            {
                char character = json[cursor];
                if (character == '"')
                {
                    index = cursor + 1;
                    return true;
                }

                if (character == '\\')
                {
                    int escapeIndex = cursor + 1;
                    if (escapeIndex >= json.Length)
                    {
                        index = escapeIndex;
                        return false;
                    }

                    char escape = json[escapeIndex];
                    if (escape == 'u')
                    {
                        int firstHexIndex = escapeIndex + 1;
                        if (firstHexIndex + 4 > json.Length)
                        {
                            index = firstHexIndex;
                            return false;
                        }

                        cursor = firstHexIndex + 3;
                    }
                    else
                    {
                        cursor = escapeIndex;
                    }
                }
                else if (character < 0x20)
                {
                    index = cursor + 1;
                    return false;
                }
            }

            index = json.Length;
            return false;
        }

        /// <summary>JSON内の空白文字を読み飛ばします。</summary>
        private static void SkipWhitespace(string json, ref int index)
        {
            for (int cursor = index;
                 cursor < json.Length && char.IsWhiteSpace(json[cursor]);
                 cursor++)
            {
                index = cursor + 1;
            }
        }

        /// <summary>一時ファイルを同一ディレクトリ内で置換または移動して確定します。</summary>
        private static void ReplaceFileAtomically(string temporaryPath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                File.Replace(temporaryPath, destinationPath, null);
            }
            else
            {
                File.Move(temporaryPath, destinationPath);
            }
        }
    }
}
