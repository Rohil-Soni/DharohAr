using System;
using System.Collections.Generic;

namespace DharohAR.Voice
{
    /// <summary>One run through a quiz: answer each question once, then a score.</summary>
    public class QuizSession
    {
        readonly IReadOnlyList<GuideQuizQuestion> _questions;
        readonly bool[] _correct;
        readonly int?[] _chosen;

        public int Index { get; private set; }
        public int Count => _questions.Count;
        public GuideQuizQuestion Current => IsFinished ? null : _questions[Index];
        public bool IsFinished => Index >= Count;
        public bool CurrentAnswered => !IsFinished && _chosen[Index].HasValue;
        public int Score { get; private set; }

        public QuizSession(IReadOnlyList<GuideQuizQuestion> questions)
        {
            _questions = questions ?? throw new ArgumentNullException(nameof(questions));
            _correct = new bool[questions.Count];
            _chosen = new int?[questions.Count];
        }

        /// <summary>Answers the current question. Returns whether it was right; a second answer is ignored.</summary>
        public bool Answer(int optionIndex)
        {
            if (IsFinished) return false;
            if (_chosen[Index].HasValue) return _correct[Index];
            _chosen[Index] = optionIndex;
            _correct[Index] = optionIndex == Current.AnswerIndex;
            if (_correct[Index]) Score++;
            return _correct[Index];
        }

        /// <summary>Moves on once the current question is answered.</summary>
        public bool Next()
        {
            if (IsFinished || !_chosen[Index].HasValue) return false;
            Index++;
            return true;
        }

        public int? ChosenFor(int index) => index >= 0 && index < Count ? _chosen[index] : null;
    }
}
