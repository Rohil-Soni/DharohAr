using System;
using System.Collections.Generic;
using System.IO;
using DharohAR.Passport;
using DharohAR.Voice;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class QuizTests
    {
        static List<GuideQuizQuestion> Questions(params int[] answers)
        {
            var list = new List<GuideQuizQuestion>();
            foreach (var a in answers)
                list.Add(new GuideQuizQuestion { Question = "q", Options = new List<string> { "a", "b", "c", "d" }, AnswerIndex = a });
            return list;
        }

        [Test]
        public void Scoring_CountsCorrectAnswers()
        {
            var s = new QuizSession(Questions(0, 1, 2));
            Assert.IsTrue(s.Answer(0));
            s.Next();
            Assert.IsFalse(s.Answer(3));
            s.Next();
            Assert.IsTrue(s.Answer(2));
            s.Next();
            Assert.IsTrue(s.IsFinished);
            Assert.AreEqual(2, s.Score);
        }

        [Test]
        public void SecondAnswer_IsIgnored_AndNextNeedsAnAnswer()
        {
            var s = new QuizSession(Questions(1));
            Assert.IsFalse(s.Next(), "can't skip an unanswered question");
            Assert.IsFalse(s.Answer(0));
            Assert.IsFalse(s.Answer(1), "changing the answer doesn't count");
            Assert.AreEqual(0, s.Score);
            Assert.AreEqual(0, s.ChosenFor(0));
        }

        [Test]
        public void EmptyQuiz_IsFinishedImmediately()
        {
            var s = new QuizSession(Questions());
            Assert.IsTrue(s.IsFinished);
            Assert.IsNull(s.Current);
        }

        [Test]
        public void BestScore_OnlyImproves()
        {
            var dir = Path.Combine(Path.GetTempPath(), "dharohar-quiz-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new PassportStore(Path.Combine(dir, "p.json"));
                Assert.IsTrue(store.RecordQuiz("temple1", "gate", 1, 3));
                Assert.IsFalse(store.RecordQuiz("temple1", "gate", 1, 3), "equal is not better");
                Assert.IsFalse(store.RecordQuiz("temple1", "gate", 0, 3));
                Assert.IsTrue(store.RecordQuiz("temple1", "gate", 3, 3));
                Assert.AreEqual(1f, store.BestQuizScore("temple1"));
                Assert.IsTrue(store.RecordQuiz("temple1", "shrine", 1, 2));
                Assert.AreEqual(1f, store.BestQuizScore("temple1"), "site best is the max across its quizzes");
                Assert.IsNull(store.BestQuizScore("elsewhere"));
                Assert.AreEqual(1f, new PassportStore(Path.Combine(dir, "p.json")).BestQuizScore("temple1"), "persisted");
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void BestScore_ClampsBadInput()
        {
            var dir = Path.Combine(Path.GetTempPath(), "dharohar-quiz-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new PassportStore(Path.Combine(dir, "p.json"));
                Assert.IsFalse(store.RecordQuiz("s", "p", 1, 0));
                Assert.IsTrue(store.RecordQuiz("s", "p", 9, 3));
                Assert.AreEqual(1f, store.BestQuizScore("s"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void OfflineQuiz_UsesPoiQuestions_InTheChosenLanguage()
        {
            var site = TestSupport.LoadBundledManifest();
            var qs = OfflineGuideService.Pick(site, "gate", "hi", new Random(1));
            Assert.AreEqual(1, qs.Count);
            Assert.AreEqual("gate", qs[0].PoiId);
            StringAssert.Contains("द्वार", qs[0].Question);
            Assert.AreEqual(4, qs[0].Options.Count);
        }

        [Test]
        public void OfflineQuiz_SiteWide_IsCappedAtThree_AndPoiWithoutQuizFallsBack()
        {
            var site = TestSupport.LoadBundledManifest();
            Assert.AreEqual(3, OfflineGuideService.Pick(site, null, "en", new Random(2)).Count);
            Assert.AreEqual(3, OfflineGuideService.Pick(site, "roof", "en", new Random(3)).Count, "roof has no quiz");
        }

        [Test]
        public void OfflineAnswer_SaysLiveAnswersNeedAConnection()
        {
            var svc = new OfflineGuideService(null);
            var en = svc.AskAsync(new GuideQuestion { Language = "en", Text = "Who built this?" }).Result;
            Assert.IsTrue(en.Offline);
            StringAssert.Contains("internet connection", en.Text);
            var hi = svc.AskAsync(new GuideQuestion { Language = "hi", Text = "?" }).Result;
            StringAssert.Contains("इंटरनेट", hi.Text);
        }
    }
}
