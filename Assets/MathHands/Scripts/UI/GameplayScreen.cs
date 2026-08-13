using ServiceLocatorFramework;
using UnityEngine;
using UnityEngine.UIElements;

namespace MathHands
{
    /// <summary>
    /// The only screen with per-frame work: the live finger count and the countdown.
    /// Both are guarded so the visual tree is touched only when the displayed value moves.
    /// <see cref="Tick"/> is driven by <see cref="UIManager"/>, since this is not a
    /// MonoBehaviour and has no Update of its own.
    /// </summary>
    public class GameplayScreen : UIScreen
    {
        // Fractions of the clock left when the timer bar turns amber, then red.
        private const float WarningAt = 0.5f;
        private const float CriticalAt = 0.25f;

        private ScoreManager _score;
        private LivesManager _lives;
        private LevelManager _levels;
        private RoundTimer _timer;
        private HandCountService _hands;

        private Image _webcam;
        private Label _cameraStatus;
        private Label _expression;
        private Label _count;
        private Label _hint;
        private Label _scoreLabel;
        private Label _levelLabel;
        private Label _livesLabel;
        private Label _feedbackLabel;
        private VisualElement _timerFill;
        private VisualElement _feedbackBanner;

        private int _shownCount = -1;
        private bool? _shownDetected;
        private int _shownSeconds = -1;

        protected override void Bind(VisualElement root)
        {
            ServiceLocator locator = ServiceLocator.Current;
            _score = locator.Get<ScoreManager>();
            _lives = locator.Get<LivesManager>();
            _levels = locator.Get<LevelManager>();
            _timer = locator.Get<RoundTimer>();
            _hands = locator.Get<HandCountService>();

            _webcam = root.Q<Image>("webcam-view");
            _cameraStatus = root.Q<Label>("camera-status-label");
            _expression = root.Q<Label>("expression-label");
            _count = root.Q<Label>("count-label");
            _hint = root.Q<Label>("hint-label");
            _scoreLabel = root.Q<Label>("score-label");
            _levelLabel = root.Q<Label>("level-label");
            _livesLabel = root.Q<Label>("lives-label");
            _feedbackLabel = root.Q<Label>("feedback-label");
            _timerFill = root.Q<VisualElement>("timer-fill");
            _feedbackBanner = root.Q<VisualElement>("feedback-banner");
        }

        protected override void OnShown()
        {
            SetScore(_score.Score);
            SetLives(_lives.LivesRemaining);
            SetLevel(_levels.CurrentLevel);
        }

        public void Tick()
        {
            if (!IsVisible)
            {
                return;
            }

            UpdateCount();
            UpdateTimer();
        }

        private void UpdateCount()
        {
            int value = _hands.RawCount;
            if (value != _shownCount)
            {
                _shownCount = value;
                _count.text = value.ToString();
            }

            bool detected = _hands.HandsDetected;
            if (_shownDetected != detected)
            {
                _shownDetected = detected;
                _count.EnableInClassList("stale", !detected);
                _hint.text = detected ? "Hold steady to answer" : "Show me your hands";
            }
        }

        private void UpdateTimer()
        {
            float normalized = _timer.Normalized;
            _timerFill.style.width = Length.Percent(normalized * 100f);

            int seconds = Mathf.CeilToInt(_timer.SecondsRemaining);
            if (seconds == _shownSeconds)
            {
                return;
            }

            _shownSeconds = seconds;
            _timerFill.EnableInClassList("warning", normalized <= WarningAt && normalized > CriticalAt);
            _timerFill.EnableInClassList("critical", normalized <= CriticalAt);
        }

        public void SetProblem(Problem problem)
        {
            _expression.text = problem.Expression;
            HideBanner();
        }

        public void ShowBanner(string text, bool correct)
        {
            _feedbackLabel.text = text;
            _feedbackBanner.EnableInClassList("correct", correct);
            _feedbackBanner.EnableInClassList("incorrect", !correct);
            _feedbackBanner.EnableInClassList("hidden", false);
        }

        public void HideBanner() => _feedbackBanner.EnableInClassList("hidden", true);

        /// <summary>
        /// Bound once to the provider's RenderTexture, which keeps updating on its own.
        /// UI Toolkit cannot bind a raw WebCamTexture, hence the RenderTexture indirection.
        /// </summary>
        public void SetCameraFeed(RenderTexture feed)
        {
            if (feed == null)
            {
                return;
            }

            _webcam.style.backgroundImage = Background.FromRenderTexture(feed);
            _cameraStatus.EnableInClassList("hidden", true);
        }

        public void SetScore(int score) => _scoreLabel.text = $"Score {score}";

        public void SetLevel(int level) => _levelLabel.text = $"Level {level}";

        public void SetLives(int lives) => _livesLabel.text = new string('*', Mathf.Max(0, lives));
    }
}
