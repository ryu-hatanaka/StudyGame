using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>戦闘結果をEXP、問題履歴、科目履歴、クリア情報へ一度だけ反映します。</summary>
    public sealed class ProgressService
    {
        /// <summary>未適用の戦闘結果だけを保存データへ反映します。</summary>
        public ProgressApplyResult Apply(
            SaveData saveData,
            BattleResult battleResult,
            DateTime utcNow)
        {
            // 二重適用を防ぐため、結果IDを検証して適用済み一覧に存在しないことを確認します。
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            if (battleResult == null)
            {
                throw new ArgumentNullException(nameof(battleResult));
            }

            if (saveData.appliedResultIds == null)
            {
                saveData.appliedResultIds = Array.Empty<string>();
            }

            if (string.IsNullOrWhiteSpace(battleResult.resultId))
            {
                throw new ArgumentException("戦闘結果IDが指定されていません。", nameof(battleResult));
            }

            for (int index = 0; index < saveData.appliedResultIds.Length; index++)
            {
                if (string.Equals(
                    saveData.appliedResultIds[index],
                    battleResult.resultId,
                    StringComparison.Ordinal))
                {
                    return ProgressApplyResult.AlreadyApplied(
                        saveData.player.level,
                        saveData.player.exp,
                        0);
                }
            }

            int gainedExp = 20 + battleResult.correctCount * 10;
            if (battleResult.isVictory)
            {
                gainedExp += 20;
            }

            LevelProgressionResult levelResult =
                LevelProgression.Apply(saveData.player, gainedExp);

            UpdateQuestionHistories(saveData, battleResult, utcNow);
            UpdateSubjectProgress(saveData, battleResult);
            UpdateClearedUnit(saveData, battleResult, utcNow);

            List<string> appliedIds =
                new List<string>(saveData.appliedResultIds.Length + 1);
            appliedIds.AddRange(saveData.appliedResultIds);
            appliedIds.Add(battleResult.resultId);
            saveData.appliedResultIds = appliedIds.ToArray();

            return ProgressApplyResult.Applied(
                levelResult,
                gainedExp);
        }

        /// <summary>回答済み問題ごとの正解・不正解回数と最終挑戦時刻を更新します。</summary>
        private static void UpdateQuestionHistories(
            SaveData saveData,
            BattleResult battleResult,
            DateTime utcNow)
        {
            string attemptUtc = utcNow.ToUniversalTime().ToString("O");
            Dictionary<string, QuestionHistory> histories =
                CreateQuestionHistoryDictionary(saveData.questionHistories);
            HashSet<string> answeredIds = CreateAnswerIdSet(battleResult.answeredQuestionIds);
            HashSet<string> correctIds = CreateAnswerIdSet(battleResult.correctQuestionIds);

            foreach (string questionId in answeredIds)
            {
                QuestionHistory history;
                if (!histories.TryGetValue(questionId, out history))
                {
                    history = new QuestionHistory
                    {
                        questionId = questionId,
                        correctCount = 0,
                        incorrectCount = 0,
                        lastAttemptUtc = attemptUtc
                    };
                    histories.Add(questionId, history);
                }

                if (correctIds.Contains(questionId))
                {
                    history.correctCount++;
                }
                else
                {
                    history.incorrectCount++;
                }

                history.lastAttemptUtc = attemptUtc;
            }

            saveData.questionHistories =
                new List<QuestionHistory>(histories.Values).ToArray();
        }

        /// <summary>戦闘で回答した科目の回答数と正解数を集計します。</summary>
        private static void UpdateSubjectProgress(
            SaveData saveData,
            BattleResult battleResult)
        {
            if (string.IsNullOrWhiteSpace(battleResult.subjectId))
            {
                return;
            }

            SubjectProgress progress = null;
            for (int index = 0; index < saveData.subjectProgress.Length; index++)
            {
                SubjectProgress item = saveData.subjectProgress[index];
                if (item != null &&
                    string.Equals(item.subjectId, battleResult.subjectId, StringComparison.Ordinal))
                {
                    progress = item;
                    break;
                }
            }

            if (progress == null)
            {
                progress = new SubjectProgress
                {
                    subjectId = battleResult.subjectId,
                    answeredCount = 0,
                    correctCount = 0
                };
                List<SubjectProgress> items =
                    new List<SubjectProgress>(saveData.subjectProgress);
                items.Add(progress);
                saveData.subjectProgress = items.ToArray();
            }

            progress.answeredCount += battleResult.answeredQuestionIds == null
                ? 0
                : battleResult.answeredQuestionIds.Length;
            progress.correctCount += battleResult.correctCount;
        }

        /// <summary>通常戦で勝利した場合に限り、単元の初回クリア時刻を記録します。</summary>
        private static void UpdateClearedUnit(
            SaveData saveData,
            BattleResult battleResult,
            DateTime utcNow)
        {
            if (!battleResult.isVictory ||
                battleResult.battleMode != BattleMode.Normal ||
                string.IsNullOrWhiteSpace(battleResult.unitId))
            {
                return;
            }

            for (int index = 0; index < saveData.clearedUnits.Length; index++)
            {
                ClearedUnitProgress cleared =
                    saveData.clearedUnits[index];
                if (cleared != null &&
                    string.Equals(cleared.unitId, battleResult.unitId, StringComparison.Ordinal))
                {
                    return;
                }
            }

            List<ClearedUnitProgress> clearedUnits =
                new List<ClearedUnitProgress>(saveData.clearedUnits);
            clearedUnits.Add(new ClearedUnitProgress
            {
                unitId = battleResult.unitId,
                clearedAtUtc = utcNow.ToUniversalTime().ToString("O")
            });
            saveData.clearedUnits = clearedUnits.ToArray();
        }

        /// <summary>保存済み問題履歴を問題IDで引ける辞書へ変換します。</summary>
        private static Dictionary<string, QuestionHistory> CreateQuestionHistoryDictionary(
            QuestionHistory[] histories)
        {
            Dictionary<string, QuestionHistory> result =
                new Dictionary<string, QuestionHistory>(StringComparer.Ordinal);
            for (int index = 0; histories != null && index < histories.Length; index++)
            {
                QuestionHistory history = histories[index];
                if (history != null &&
                    !string.IsNullOrWhiteSpace(history.questionId) &&
                    !result.ContainsKey(history.questionId))
                {
                    result.Add(history.questionId, history);
                }
            }

            return result;
        }

        /// <summary>重複回答を除外し、集計対象の問題ID集合を作成します。</summary>
        private static HashSet<string> CreateAnswerIdSet(string[] questionIds)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; questionIds != null && index < questionIds.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(questionIds[index]))
                {
                    result.Add(questionIds[index]);
                }
            }

            return result;
        }
    }

    /// <summary>戦闘結果の適用結果とEXP増加量を保持します。</summary>
    public sealed class ProgressApplyResult
    {
        /// <summary>初回適用か二重適用かとレベル進行結果を保持する結果を作成します。</summary>
        private ProgressApplyResult(
            bool wasApplied,
            LevelProgressionResult levelResult,
            int gainedExp)
        {
            WasApplied = wasApplied;
            LevelResult = levelResult;
            GainedExp = gainedExp;
        }

        public bool WasApplied { get; private set; }
        public LevelProgressionResult LevelResult { get; private set; }
        public int GainedExp { get; private set; }

        /// <summary>戦闘結果を初めて適用した場合の結果を作成します。</summary>
        public static ProgressApplyResult Applied(
            LevelProgressionResult levelResult,
            int gainedExp)
        {
            return new ProgressApplyResult(true, levelResult, gainedExp);
        }

        /// <summary>同一結果の二重適用時に保存済みレベルを変更せず返します。</summary>
        public static ProgressApplyResult AlreadyApplied(
            int level,
            long exp,
            int gainedExp)
        {
            LevelProgressionResult levelResult =
                new LevelProgressionResult(level, exp, level, exp, gainedExp);
            return new ProgressApplyResult(false, levelResult, 0);
        }
    }
}
