using System;
using UnityEngine.UIElements;

namespace MathHands
{
    public class SplashScreen : UIScreen
    {
        private Label _status;

        public event Action Finished;

        protected override void Bind(VisualElement root)
        {
            _status = root.Q<Label>("splash-status-label");
        }

        public void SetStatus(string status)
        {
            _status.text = status;
        }

        /// <summary>Called once the camera is confirmed live.</summary>
        public void Complete()
        {
            _status.text = "Ready";
            Finished?.Invoke();
        }
    }
}
