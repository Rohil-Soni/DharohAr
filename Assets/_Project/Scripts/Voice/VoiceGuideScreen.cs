using System;
using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.Voice
{
    /// <summary>
    /// AI voice guide, in both modes: hold-to-talk (speech → text on the phone), a typed fallback, the
    /// answer spoken through <see cref="NarrationPlayer"/> with captions, the guide character, and Quiz me.
    /// Args: <see cref="VoiceGuideArgs"/>.
    /// </summary>
    public class VoiceGuideScreen : ScreenBase
    {
        enum Mode
        {
            Idle,
            Listening,
            Thinking
        }

        VoiceGuideArgs A => Args as VoiceGuideArgs;
        GuideCharacter _character;
        TextMeshProUGUI _asked;
        TextMeshProUGUI _answer;
        TextMeshProUGUI _talkLabel;
        Image _talkBg;
        TMP_InputField _typed;
        Mode _mode;
        string _partial;

        protected override void Build()
        {
            var body = UiKitScreens.Page(transform, L.Get("voice.title"), () => Router.Back(), out _);
            // Slightly see-through so the AR view stays faintly visible behind the guide.
            transform.Find("Background").GetComponent<Image>().color = new Color(0.07f, 0.07f, 0.09f, 0.94f);

            _character = GuideCharacter.Create(body, 260f);
            _asked = UiKitScreens.Paragraph(body, "", UiKit.BodySize * 0.8f, UiKit.TextSecondary);
            _answer = UiKitScreens.Paragraph(body, L.Get("voice.intro"), UiKit.BodySize);

            var talk = UiKit.Panel("Talk", body, UiKit.Accent);
            _talkBg = talk;
            var le = talk.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = 200f;
            _talkLabel = UiKit.Text("Label", talk.transform, L.Get("voice.hold"), UiKit.BodySize * 1.1f,
                TextAlignmentOptions.Center, Color.black);
            _talkLabel.fontStyle = FontStyles.Bold;
            _talkLabel.rectTransform.Stretch(12f);
            var ptt = talk.gameObject.AddComponent<PushToTalkButton>();
            ptt.Pressed += StartTalking;
            ptt.Released += StopTalking;

            var row = UiKit.Rect("Typed", body);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.TouchTarget;
            var h = UiKit.Row(row);
            h.childForceExpandWidth = false;
            _typed = UiKit.InputField("Field", row, L.Get("voice.typeHint"));
            _typed.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _typed.onSubmit.AddListener(_ => SendTyped());
            UiKit.Button("Send", row, L.Get("voice.send"), SendTyped).GetComponent<LayoutElement>().preferredWidth = 220f;

            UiKit.Button("Quiz", body, L.Get("voice.quiz"), () => Router.Push<QuizScreen>(A), primary: false);
            SetMode(Mode.Idle);
        }

        protected override void OnShow(object args)
        {
            var speech = VoiceServices.Speech;
            speech.Partial += OnPartial;
            speech.Final += OnFinal;
            speech.Failed += OnFailed;
        }

        protected override void OnHide()
        {
            var speech = VoiceServices.Speech;
            speech.Partial -= OnPartial;
            speech.Final -= OnFinal;
            speech.Failed -= OnFailed;
            if (_mode == Mode.Listening) speech.Cancel();
            SetMode(Mode.Idle);
            if (NarrationPlayer.Existing != null && NarrationPlayer.Existing.Current?.Id == AnswerId)
                NarrationPlayer.Existing.Stop();
        }

        const string AnswerId = "guide-answer";

        void StartTalking()
        {
            if (_mode != Mode.Idle) return;
            PermissionScreen.Ensure(Router, AppPermission.Microphone, "perm.mic.title", "perm.mic.body", granted =>
            {
                // Permission was just asked: the finger is no longer on the button, so ask them to hold again.
                if (!granted || this == null) return;
                if (!GetComponentInChildren<PushToTalkButton>().IsHeld) return;
                var speech = VoiceServices.Speech;
                if (!speech.IsAvailable)
                {
                    ShowAnswer(L.Get(Application.isEditor ? "voice.err.device" : "voice.err.language"));
                    return;
                }
                NarrationPlayer.Instance.Stop();
                _partial = "";
                SetMode(Mode.Listening);
                speech.StartListening(SpeechLanguages.TagFor(AppState.Language));
            });
        }

        void StopTalking()
        {
            if (_mode == Mode.Listening) VoiceServices.Speech.StopListening();
        }

        void OnPartial(string text)
        {
            _partial = text;
            _asked.text = L.Format("voice.youAsked", text);
        }

        void OnFinal(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) text = _partial;
            if (string.IsNullOrWhiteSpace(text))
            {
                SetMode(Mode.Idle);
                ShowAnswer(L.Get("voice.err.noMatch"));
                return;
            }
            _ = Ask(text);
        }

        void OnFailed(string key)
        {
            SetMode(Mode.Idle);
            ShowAnswer(L.Get(key));
        }

        void SendTyped()
        {
            var text = _typed.text?.Trim();
            if (string.IsNullOrEmpty(text) || _mode != Mode.Idle) return;
            _typed.text = "";
            _ = Ask(text);
        }

        async System.Threading.Tasks.Task Ask(string text)
        {
            _asked.text = L.Format("voice.youAsked", text);
            SetMode(Mode.Thinking);
            GuideAnswer answer;
            try
            {
                answer = await VoiceServices.Guide.AskAsync(new GuideQuestion
                {
                    SiteId = A?.SiteId, PoiId = A?.PoiId, Language = AppState.Language, Level = AppState.Level,
                    SessionId = VoiceServices.SessionId, InstallId = InstallId.Value, Text = text
                }, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Voice", e.Message);
                answer = new GuideAnswer { Text = OfflineGuideService.OfflineMessage(AppState.Language), Offline = true };
            }
            if (this == null) return;
            SetMode(Mode.Idle);
            ShowAnswer(answer.Text, answer.AudioUri);
        }

        void ShowAnswer(string text, Uri audio = null)
        {
            _answer.text = text;
            NarrationPlayer.Instance.Play(new NarrationItem
            {
                Id = AnswerId, Text = text, AudioUri = audio, ShowCaption = false, Speak = true,
                LanguageTag = SpeechLanguages.TagFor(AppState.Language)
            });
        }

        void SetMode(Mode mode)
        {
            _mode = mode;
            if (_talkLabel == null) return;
            _talkLabel.text = L.Get(mode == Mode.Listening ? "voice.listening" : mode == Mode.Thinking ? "voice.thinking" : "voice.hold");
            _talkBg.color = mode == Mode.Idle ? UiKit.Accent : mode == Mode.Listening ? new Color(0.95f, 0.3f, 0.2f) : UiKit.Surface;
            _character.Listening = mode == Mode.Listening;
            _talkBg.rectTransform.localScale = Vector3.one;
        }

        void Update()
        {
            if (_mode != Mode.Listening || _talkBg == null) return;
            var pulse = 1f + 0.05f * VoiceServices.Speech.Level;
            _talkBg.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    public class VoiceGuideArgs
    {
        public string SiteId;
        public string PoiId;
    }
}
