using System;
using System.IO;
using System.Text;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace StudyRPG.Editor
{
    public static class QuestionCsvImporter
    {
        private const string CATALOG_PATH = "Assets/_Project/Data/Questions/QuestionCatalog.asset";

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

            QuestionCsvValidationResult result = Import(csvPath);
            if (!result.IsValid)
            {
                Debug.LogError("問題CSVをインポートできませんでした:\n" + FormatErrors(result));
                return;
            }

            Debug.Log("問題CSVを検証し、Catalogへ " + result.Questions.Count + " 件をインポートしました: " + CATALOG_PATH);
        }

        public static QuestionCsvValidationResult Import(string csvPath)
        {
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                return CreateFileError("CSVファイルのパスが指定されていません。");
            }

            string csvContent;
            try
            {
                byte[] bytes = File.ReadAllBytes(csvPath);
                csvContent = new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (FileNotFoundException)
            {
                return CreateFileError("CSVファイルが見つかりません: " + csvPath);
            }
            catch (DirectoryNotFoundException)
            {
                return CreateFileError("CSVファイルのフォルダーが見つかりません: " + csvPath);
            }
            catch (UnauthorizedAccessException)
            {
                return CreateFileError("CSVファイルを読み取る権限がありません: " + csvPath);
            }
            catch (DecoderFallbackException)
            {
                return CreateFileError("CSVは正しいUTF-8で保存してください。");
            }
            catch (ArgumentException exception)
            {
                return CreateFileError("CSVファイルのパスが不正です: " + exception.Message);
            }
            catch (NotSupportedException exception)
            {
                return CreateFileError("CSVファイルのパスを扱えません: " + exception.Message);
            }
            catch (IOException exception)
            {
                return CreateFileError("CSVファイルを読み取れません: " + exception.Message);
            }

            // 全行を検証し終えるまでAssets上のCatalogやフォルダーには触れない。
            QuestionCsvValidationResult result = QuestionCsvParser.Validate(csvContent);
            if (!result.IsValid)
            {
                return result;
            }

            // 検証成功後に限り、既存Catalogの置換または新規作成を行う。
            EnsureCatalogFolder();
            QuestionCatalogAsset catalog = AssetDatabase.LoadAssetAtPath<QuestionCatalogAsset>(CATALOG_PATH);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<QuestionCatalogAsset>();
                catalog.SetQuestionsForImport(result.Questions);
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }
            else
            {
                Undo.RecordObject(catalog, "Import Question Catalog");
                catalog.SetQuestionsForImport(result.Questions);
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        private static QuestionCsvValidationResult CreateFileError(string message)
        {
            return new QuestionCsvValidationResult(
                new QuestionData[0],
                new[] { new QuestionCsvValidationError(0, "file", null, message) });
        }

        private static string FormatErrors(QuestionCsvValidationResult result)
        {
            StringBuilder formatted = new StringBuilder();
            for (int i = 0; i < result.Errors.Count; i++)
            {
                if (i > 0)
                {
                    formatted.AppendLine();
                }

                formatted.Append(result.Errors[i]);
            }

            return formatted.ToString();
        }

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
}
