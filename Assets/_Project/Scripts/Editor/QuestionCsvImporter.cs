using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace StudyRPG.Editor
{
    /// <summary>問題CSVと単元マスタCSVを検証し、統合済みCatalogへ書き出します。</summary>
    public static class QuestionCsvImporter
    {
        private const string CATALOG_PATH = "Assets/_Project/Data/Questions/QuestionCatalog.asset";
        private const string UNIT_CSV_FILE_NAME = "units.csv";

        /// <summary>問題CSVを選択し、同じフォルダーの単元マスタと一緒にインポートします。</summary>
        [MenuItem("Tools/Study RPG/Import Questions CSV...")]
        private static void ImportFromDialog()
        {
            string initialDirectory = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "..", "..", "docs", "data"));
            string csvPath = EditorUtility.OpenFilePanel("問題CSVを選択", initialDirectory, "csv");
            if (string.IsNullOrEmpty(csvPath))
            {
                return;
            }

            string unitCsvPath = Path.Combine(Path.GetDirectoryName(csvPath), UNIT_CSV_FILE_NAME);
            QuestionCatalogImportResult result = Import(csvPath, unitCsvPath);
            if (!result.IsValid)
            {
                Debug.LogError("問題CSVをインポートできませんでした:\n" + FormatErrors(result));
                return;
            }

            Debug.Log(
                "問題CSVと単元マスタCSVを検証し、Catalogへ問題 "
                + result.Questions.Count + " 件、単元 " + result.Units.Count
                + " 件をインポートしました: " + CATALOG_PATH);
        }

        /// <summary>選択した問題CSVと同じフォルダーのunits.csvを検証してCatalogへ反映します。</summary>
        public static QuestionCatalogImportResult Import(string questionCsvPath)
        {
            if (string.IsNullOrWhiteSpace(questionCsvPath))
            {
                return CreateFileError("問題CSVファイルのパスが指定されていません。");
            }

            string unitCsvPath = Path.Combine(Path.GetDirectoryName(questionCsvPath), UNIT_CSV_FILE_NAME);
            return Import(questionCsvPath, unitCsvPath);
        }

        /// <summary>問題CSVと単元マスタCSVの両方を検証してからCatalogを更新します。</summary>
        public static QuestionCatalogImportResult Import(string questionCsvPath, string unitCsvPath)
        {
            string questionCsvContent;
            string unitCsvContent;
            string fileError;
            if (!TryReadCsv(questionCsvPath, "問題", out questionCsvContent, out fileError))
            {
                return CreateFileError(fileError);
            }

            if (!TryReadCsv(unitCsvPath, "単元マスタ", out unitCsvContent, out fileError))
            {
                return CreateFileError(fileError);
            }

            QuestionCatalogImportResult result = Validate(questionCsvContent, unitCsvContent);
            if (!result.IsValid)
            {
                return result;
            }

            // 両方のデータと相互参照を検証し終えるまで既存Catalogには触れない。
            EnsureCatalogFolder();
            QuestionCatalogAsset catalog = AssetDatabase.LoadAssetAtPath<QuestionCatalogAsset>(CATALOG_PATH);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<QuestionCatalogAsset>();
                catalog.SetDataForImport(result.Questions, result.Units);
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }
            else
            {
                Undo.RecordObject(catalog, "Import Question and Unit Catalog");
                catalog.SetDataForImport(result.Questions, result.Units);
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>CSV本文を検証し、問題と単元の参照整合性を確認します。</summary>
        public static QuestionCatalogImportResult Validate(string questionCsvContent, string unitCsvContent)
        {
            QuestionCsvValidationResult questionResult = QuestionCsvParser.Validate(questionCsvContent);
            UnitCsvValidationResult unitResult = UnitCsvParser.Validate(unitCsvContent);
            List<string> referenceErrors = new List<string>();
            if (questionResult.IsValid && unitResult.IsValid)
            {
                Dictionary<string, UnitDefinition> unitsById =
                    new Dictionary<string, UnitDefinition>(StringComparer.Ordinal);
                for (int i = 0; i < unitResult.Units.Count; i++)
                {
                    UnitDefinition unit = unitResult.Units[i];
                    unitsById.Add(unit.id, unit);
                }

                for (int i = 0; i < questionResult.Questions.Count; i++)
                {
                    QuestionData question = questionResult.Questions[i];
                    UnitDefinition unit;
                    if (!unitsById.TryGetValue(question.unitId, out unit))
                    {
                        referenceErrors.Add(
                            "問題ID '" + question.id + "' が参照する単元ID '"
                            + question.unitId + "' は単元マスタにありません。");
                    }
                    else if (!string.Equals(unit.subjectId, question.subjectId, StringComparison.Ordinal))
                    {
                        referenceErrors.Add(
                            "問題ID '" + question.id + "' と単元ID '" + question.unitId
                            + "' の科目割当が一致しません。");
                    }
                }
            }

            return new QuestionCatalogImportResult(questionResult, unitResult, referenceErrors, null);
        }

        /// <summary>UTF-8 CSVファイルを厳密に読み込み、利用者向けエラーを返します。</summary>
        private static bool TryReadCsv(
            string csvPath,
            string dataName,
            out string csvContent,
            out string error)
        {
            csvContent = null;
            error = null;
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                error = dataName + "CSVファイルのパスが指定されていません。";
                return false;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(csvPath);
                csvContent = new UTF8Encoding(false, true).GetString(bytes);
                return true;
            }
            catch (FileNotFoundException)
            {
                error = dataName + "CSVファイルが見つかりません: " + csvPath;
            }
            catch (DirectoryNotFoundException)
            {
                error = dataName + "CSVファイルのフォルダーが見つかりません: " + csvPath;
            }
            catch (UnauthorizedAccessException)
            {
                error = dataName + "CSVファイルを読み取る権限がありません: " + csvPath;
            }
            catch (DecoderFallbackException)
            {
                error = dataName + "CSVは正しいUTF-8で保存してください。";
            }
            catch (ArgumentException exception)
            {
                error = dataName + "CSVファイルのパスが不正です: " + exception.Message;
            }
            catch (NotSupportedException exception)
            {
                error = dataName + "CSVファイルのパスを扱えません: " + exception.Message;
            }
            catch (IOException exception)
            {
                error = dataName + "CSVファイルを読み取れません: " + exception.Message;
            }

            return false;
        }

        /// <summary>ファイル読み込み失敗を含むCatalog検証結果を作成します。</summary>
        private static QuestionCatalogImportResult CreateFileError(string message)
        {
            return new QuestionCatalogImportResult(
                new QuestionCsvValidationResult(
                    new QuestionData[0],
                    new QuestionCsvValidationError[0]),
                new UnitCsvValidationResult(
                    new UnitDefinition[0],
                    new UnitCsvValidationError[0]),
                new string[0],
                new[] { message });
        }

        /// <summary>検証エラーを画面ログ用の複数行文字列に整形します。</summary>
        private static string FormatErrors(QuestionCatalogImportResult result)
        {
            StringBuilder formatted = new StringBuilder();
            for (int i = 0; i < result.FileErrors.Count; i++)
            {
                AppendError(formatted, result.FileErrors[i]);
            }

            for (int i = 0; i < result.QuestionErrors.Count; i++)
            {
                AppendError(formatted, result.QuestionErrors[i].ToString());
            }

            for (int i = 0; i < result.UnitErrors.Count; i++)
            {
                AppendError(formatted, result.UnitErrors[i].ToString());
            }

            for (int i = 0; i < result.ReferenceErrors.Count; i++)
            {
                AppendError(formatted, result.ReferenceErrors[i]);
            }

            return formatted.ToString();
        }

        /// <summary>エラー間に改行を加えてメッセージへ追加します。</summary>
        private static void AppendError(StringBuilder formatted, string error)
        {
            if (formatted.Length > 0)
            {
                formatted.AppendLine();
            }

            formatted.Append(error);
        }

        /// <summary>Catalogアセットの保存先フォルダーを作成します。</summary>
        private static void EnsureCatalogFolder()
        {
            string[] folders = { "Assets/_Project/Data", "Assets/_Project/Data/Questions" };
            for (int i = 0; i < folders.Length; i++)
            {
                if (AssetDatabase.IsValidFolder(folders[i]))
                {
                    continue;
                }

                int separatorIndex = folders[i].LastIndexOf('/');
                string parent = folders[i].Substring(0, separatorIndex);
                string folderName = folders[i].Substring(separatorIndex + 1);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }

    /// <summary>問題CSV・単元マスタCSVの検証と参照整合性の結果を保持します。</summary>
    public sealed class QuestionCatalogImportResult
    {
        /// <summary>検証済み問題データを返します。</summary>
        public IReadOnlyList<QuestionData> Questions { get; private set; }
        /// <summary>検証済み単元マスタを返します。</summary>
        public IReadOnlyList<UnitDefinition> Units { get; private set; }
        /// <summary>問題CSVの検証エラーを返します。</summary>
        public IReadOnlyList<QuestionCsvValidationError> QuestionErrors { get; private set; }
        /// <summary>単元CSVの検証エラーを返します。</summary>
        public IReadOnlyList<UnitCsvValidationError> UnitErrors { get; private set; }
        /// <summary>両CSV間の参照整合性エラーを返します。</summary>
        public IReadOnlyList<string> ReferenceErrors { get; private set; }
        /// <summary>ファイル読込エラーを返します。</summary>
        public IReadOnlyList<string> FileErrors { get; private set; }
        /// <summary>すべてのCSVと参照の検証に成功した場合に真を返します。</summary>
        public bool IsValid
        {
            get
            {
                return QuestionErrors.Count == 0
                    && UnitErrors.Count == 0
                    && ReferenceErrors.Count == 0
                    && FileErrors.Count == 0;
            }
        }

        /// <summary>各検証結果を読み取り専用で保持します。</summary>
        internal QuestionCatalogImportResult(
            QuestionCsvValidationResult questionResult,
            UnitCsvValidationResult unitResult,
            IList<string> referenceErrors,
            IList<string> fileErrors)
        {
            Questions = questionResult.Questions;
            Units = unitResult.Units;
            QuestionErrors = questionResult.Errors;
            UnitErrors = unitResult.Errors;
            ReferenceErrors = new List<string>(referenceErrors).AsReadOnly();
            FileErrors = fileErrors == null
                ? new List<string>().AsReadOnly()
                : new List<string>(fileErrors).AsReadOnly();
        }
    }
}
