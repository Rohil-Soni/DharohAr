using System;
using System.Collections.Generic;
using DharohAR.Core;
using DharohAR.Passport;
using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.Voice
{
    /// <summary>"Quiz me": questions read aloud (captions, or the device voice), tap an answer, see the score;
    /// the best score is saved to the passport. Args: <see cref="VoiceGuideArgs"/>.</summary>
    public class QuizScreen : ScreenBase
    {
        VoiceGuideArgs A => Args as VoiceGuideArgs;
        RectTransform _body;
        QuizSession _session;
        IReadOnlyList<GuideQuizQuestion> _questions;

        protected override void Build()
        {
            _body = UiKitScreens.Page(transform, L.Get("quiz.title"), () => Router.Back(), out _);
        }

        protected override void OnShow(object args) => _ = Begin();

        protected override void OnHide()
        {
            if (NarrationPlayer.Existing != null) NarrationPlayer.Existing.Stop();
        }

        async System.Threading.Tasks.Task Begin()
        {
            Clear();
            UiKitScreens.Paragraph(_body, L.Get("common.loading"));
            try
            {
                _questions = await VoiceServices.Guide.GetQuizAsync(A?.SiteId, A?.PoiId, AppState.Language, AppState.Level,
                    destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Quiz", e.Message);
                _questions = Array.Empty<GuideQuizQuestion>();
            }
            if (this == null || !isActiveAndEnabled) return;
            _session = new QuizSession(_questions);
            ShowQuestion();
        }

        void ShowQuestion()
        {
            Clear();
            if (_session.Count == 0)
            {
                UiKitScreens.Paragraph(_body, L.Get("quiz.none"));
                return;
            }
            if (_session.IsFinished)
            {
                ShowScore();
                return;
            }
            var q = _session.Current;
            UiKitScreens.Paragraph(_body, L.Format("quiz.progress", _session.Index + 1, _session.Count),
                UiKit.BodySize * 0.8f, UiKit.Accent);
            UiKitScreens.Paragraph(_body, q.Question, UiKit.TitleSize * 0.6f).fontStyle = FontStyles.Bold;
            Say(q.Question);

            var buttons = new List<Button>();
            for (var i = 0; i < q.Options.Count; i++)
            {
                var index = i;
                buttons.Add(UiKit.Button("Option" + i, _body, q.Options[i], () => Choose(index, buttons), primary: false));
            }
        }

        void Choose(int index, List<Button> buttons)
        {
            if (_session.CurrentAnswered) return;
            var q = _session.Current;
            var right = _session.Answer(index);
            for (var i = 0; i < buttons.Count; i++)
            {
                buttons[i].interactable = false;
                var img = buttons[i].GetComponent<Image>();
                if (i == q.AnswerIndex) img.color = new Color(0.2f, 0.6f, 0.3f);
                else if (i == index) img.color = new Color(0.7f, 0.2f, 0.2f);
            }
            var feedback = right ? L.Get("quiz.right") : L.Format("quiz.wrong", q.Options[q.AnswerIndex]);
            if (!string.IsNullOrEmpty(q.Explanation)) feedback += "\n" + q.Explanation;
            UiKitScreens.Paragraph(_body, feedback, UiKit.BodySize, right ? UiKit.Accent : UiKit.TextPrimary);
            Say(feedback);
            var last = _session.Index == _session.Count - 1;
            UiKit.Button("Next", _body, L.Get(last ? "quiz.finish" : "quiz.next"), () =>
            {
                _session.Next();
                ShowQuestion();
            });
        }

        void ShowScore()
        {
            var text = L.Format("quiz.score", _session.Score, _session.Count);
            UiKitScreens.Paragraph(_body, text, UiKit.TitleSize * 0.7f).fontStyle = FontStyles.Bold;
            if (!string.IsNullOrEmpty(A?.SiteId) &&
                PassportService.RecordQuiz(A.SiteId, string.IsNullOrEmpty(A.PoiId) ? "site" : A.PoiId, _session.Score, _session.Count))
                UiKitScreens.Paragraph(_body, L.Get("quiz.newBest"), UiKit.BodySize * 0.85f, UiKit.TextSecondary);
            Say(text);
            UiKit.Button("Again", _body, L.Get("quiz.again"), () => _ = Begin());
            UiKit.Button("Done", _body, L.Get("common.back"), () => Router.Back(), primary: false);
        }

        static void Say(string text) =>
            NarrationPlayer.Instance.Play(new NarrationItem
            {
                Id = "quiz", Text = text, ShowCaption = false, Speak = true,
                LanguageTag = SpeechLanguages.TagFor(AppState.Language)
            });

        void Clear()
        {
            for (var i = _body.childCount - 1; i >= 0; i--) Destroy(_body.GetChild(i).gameObject);
        }
    }
}
