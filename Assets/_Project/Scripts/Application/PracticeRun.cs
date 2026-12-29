using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>練習の回答を1問ごとに進捗へ反映し、結果画面で使う集計を保持します。</summary>
    public sealed class PracticeRun
    {
        private readonly SaveData _saveData;
        private readonly IReadOnlyList<QuestionData> _catalogQuestions;
        private readonly IReadOnlyList<UnitDefinition> _catalogUnits;
        private readonly ProgressService _progressService = new ProgressService();
        private readonly DailyProgressService _dailyProgressService = new DailyProgressService();
        private readonly BadgeService _badgeService = new BadgeService();
        private readonly List<BadgeStatus> _newBadges = new List<BadgeStatus>();

        /// <summary>練習と、反映先の進捗、バッジの条件に使う問題と単元の一覧を結び付けます。</summary>
        public PracticeRun(
            PracticeSession session,
            SaveData saveData,
            IReadOnlyList<QuestionData> catalogQuestions,
            IReadOnlyList<UnitDefinition> catalogUnits)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            _saveData = saveData ?? throw new ArgumentNullException(nameof(saveData));
            _catalogQuestions =
                catalogQuestions ?? throw new ArgumentNullException(nameof(catalogQuestions));
            _catalogUnits = catalogUnits ?? throw new ArgumentNullException(nameof(catalogUnits));
        }

        public PracticeSession Session { get; private set; }
        public long GainedExp { get; private set; }
        public int LevelUps { get; private set; }

        public IReadOnlyList<BadgeStatus> NewBadges
        {
            get { return _newBadges; }
        }

        /// <summary>選択肢を1つだけ選んで回答します。</summary>
        public bool TryAnswer(
            int choiceIndex,
            DateTime utcNow,
            DateTime localNow,
            out bool isCorrect)
        {
            return TryAnswer(ChoiceSet.Of(choiceIndex), utcNow, localNow, out isCorrect);
        }

        /// <summary>今の問題へ回答し、履歴、習熟度、EXP、連続学習、バッジへ反映します。受け付けなければfalseを返します。</summary>
        public bool TryAnswer(
            ChoiceSet selectedChoices,
            DateTime utcNow,
            DateTime localNow,
            out bool isCorrect)
        {
            QuestionData question = Session.CurrentQuestion;
            if (!Session.TryAnswer(selectedChoices, out isCorrect))
            {
                return false;
            }

            LevelProgressionResult levelResult = _progressService.ApplyPracticeAnswer(
                _saveData,
                question,
                isCorrect,
                utcNow);
            GainedExp += levelResult.GainedExp;
            LevelUps += levelResult.LevelUps;
            _dailyProgressService.RecordStudyDay(_saveData.dailyProgress, localNow);
            _newBadges.AddRange(_badgeService.AwardNewBadges(
                _saveData,
                _catalogQuestions,
                _catalogUnits,
                null,
                utcNow));
            return true;
        }
    }
}
