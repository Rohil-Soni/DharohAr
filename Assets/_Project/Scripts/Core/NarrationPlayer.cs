using System;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Content;
using UnityEngine;

namespace DharohAR.Core
{
    public enum NarrationState
    {
        Idle,
        Loading,
        Playing,
        Paused
    }

    /// <summary>Something to narrate: text (always, for captions) and optional audio.</summary>
    public class NarrationItem
    {
        public string Id;
        public string Text;
        public Uri AudioUri;
        /// <summary>Show the text in the caption bar (false when the screen already shows it).</summary>
        public bool ShowCaption = true;
    }

    /// <summary>
    /// The one player for POI narration and guide answers, so they never overlap. Plays audio when there is
    /// some; otherwise runs a caption-only timer so progress, pause and seek still work.
    /// </summary>
    public class NarrationPlayer : MonoBehaviour
    {
        const float WordsPerSecond = 2.6f;
        const float MinCaptionSeconds = 3f;

        static NarrationPlayer _instance;
        AudioSource _source;
        CancellationTokenSource _loadCts;
        float _captionPosition;
        float _captionDuration;
        float[] _samples;

        public static NarrationPlayer Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = new GameObject("NarrationPlayer").AddComponent<NarrationPlayer>();
                return _instance;
            }
        }

        /// <summary>The player if one exists (never creates one; safe during teardown).</summary>
        public static NarrationPlayer Existing => _instance;

        public NarrationItem Current { get; private set; }
        public NarrationState State { get; private set; } = NarrationState.Idle;
        public bool HasAudio => _source != null && _source.clip != null;
        public float Duration => HasAudio ? _source.clip.length : _captionDuration;
        public float Position => HasAudio ? _source.time : _captionPosition;
        public float Normalized => Duration > 0f ? Mathf.Clamp01(Position / Duration) : 0f;

        public event Action StateChanged;
        public event Action<NarrationItem> Started;
        public event Action<NarrationItem> Finished;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
            CancelLoad();
            ReleaseClip();
        }

        /// <summary>Stops whatever is playing and plays this item.</summary>
        public void Play(NarrationItem item)
        {
            Stop();
            if (item == null) return;
            Current = item;
            _captionDuration = Mathf.Max(MinCaptionSeconds, WordCount(item.Text) / WordsPerSecond);
            _captionPosition = 0f;
            Started?.Invoke(item);
            if (item.AudioUri != null) _ = LoadAndPlay(item);
            else SetState(NarrationState.Playing);
        }

        async Task LoadAndPlay(NarrationItem item)
        {
            SetState(NarrationState.Loading);
            _loadCts = new CancellationTokenSource();
            var ct = _loadCts.Token;
            AudioClip clip = null;
            try
            {
                clip = await StreamingAssetsReader.ReadAudioClipAsync(item.AudioUri, AudioType.MPEG, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Narration", $"Audio unavailable, captions only: {e.Message}");
            }
            if (ct.IsCancellationRequested || Current != item)
            {
                if (clip != null) Destroy(clip);
                return;
            }
            if (clip != null)
            {
                _source.clip = clip;
                _source.Play();
            }
            SetState(NarrationState.Playing);
        }

        public void Pause()
        {
            if (State != NarrationState.Playing) return;
            if (HasAudio) _source.Pause();
            SetState(NarrationState.Paused);
        }

        public void Resume()
        {
            if (State != NarrationState.Paused) return;
            if (HasAudio) _source.UnPause();
            SetState(NarrationState.Playing);
        }

        public void TogglePause()
        {
            if (State == NarrationState.Playing) Pause();
            else if (State == NarrationState.Paused) Resume();
        }

        /// <summary>Seek to a 0..1 position.</summary>
        public void Seek(float normalized)
        {
            if (Current == null) return;
            normalized = Mathf.Clamp01(normalized);
            if (HasAudio) _source.time = Mathf.Min(normalized * _source.clip.length, _source.clip.length - 0.01f);
            else _captionPosition = normalized * _captionDuration;
        }

        public void Stop()
        {
            CancelLoad();
            var had = Current != null;
            if (_source != null) _source.Stop();
            ReleaseClip();
            Current = null;
            _captionPosition = 0f;
            if (had) SetState(NarrationState.Idle);
        }

        /// <summary>Current output loudness 0..1 (drives the guide character's mouth).</summary>
        public float OutputLevel()
        {
            if (State != NarrationState.Playing) return 0f;
            if (!HasAudio) return 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 14f);
            _samples ??= new float[256];
            _source.GetOutputData(_samples, 0);
            var sum = 0f;
            foreach (var s in _samples) sum += s * s;
            return Mathf.Clamp01(Mathf.Sqrt(sum / _samples.Length) * 6f);
        }

        void Update()
        {
            if (State != NarrationState.Playing || Current == null) return;
            if (HasAudio)
            {
                if (!_source.isPlaying) Complete();
                return;
            }
            _captionPosition += Time.unscaledDeltaTime;
            if (_captionPosition >= _captionDuration) Complete();
        }

        void Complete()
        {
            var item = Current;
            Stop();
            Finished?.Invoke(item);
        }

        void SetState(NarrationState state)
        {
            State = state;
            StateChanged?.Invoke();
        }

        void CancelLoad()
        {
            if (_loadCts == null) return;
            _loadCts.Cancel();
            _loadCts.Dispose();
            _loadCts = null;
        }

        void ReleaseClip()
        {
            if (_source == null || _source.clip == null) return;
            var clip = _source.clip;
            _source.clip = null;
            Destroy(clip);
        }

        static int WordCount(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return text.Split(new[] { ' ', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
