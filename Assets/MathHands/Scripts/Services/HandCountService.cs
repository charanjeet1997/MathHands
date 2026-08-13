using System;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// Turns a raw per-frame finger count into an answer, by requiring it to hold steady.
    ///
    /// The hand *count* is part of the stability condition, not just the total: while the
    /// player raises a second hand to show 6-10 the total passes through valid-looking
    /// one-hand values, and locking on those would submit answers nobody meant to give.
    /// </summary>
    public class HandCountService
    {
        private readonly IHandLandmarkProvider _provider;
        private readonly float _holdSeconds;

        private int _candidateCount = -1;
        private int _candidateHands = -1;
        private float _heldFor;
        private bool _locked;

        public int RawCount { get; private set; }
        public int HandsTracked { get; private set; }
        public bool HandsDetected => HandsTracked > 0;

        /// <summary>Raised once when a count has held steady long enough to be an answer.</summary>
        public event Action<int> CountLockedIn;

        public HandCountService(IHandLandmarkProvider provider, float holdSeconds = 0.6f)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _holdSeconds = Mathf.Max(0.05f, holdSeconds);
        }

        public void Tick(float deltaTime)
        {
            if (!_provider.TryGetRawCount(out int total, out int handsTracked))
            {
                RawCount = 0;
                HandsTracked = 0;
                ResetCandidate();
                return;
            }

            RawCount = total;
            HandsTracked = handsTracked;

            if (total != _candidateCount || handsTracked != _candidateHands)
            {
                _candidateCount = total;
                _candidateHands = handsTracked;
                _heldFor = 0f;
                return;
            }

            if (_locked)
            {
                return;
            }

            _heldFor += deltaTime;
            if (_heldFor < _holdSeconds)
            {
                return;
            }

            _locked = true;
            CountLockedIn?.Invoke(total);
        }

        /// <summary>
        /// Re-arms the lock. Called after a wrong answer so the player can keep trying
        /// within the same problem, and on every new problem.
        /// </summary>
        public void ResetLock()
        {
            _locked = false;
            ResetCandidate();
        }

        private void ResetCandidate()
        {
            _candidateCount = -1;
            _candidateHands = -1;
            _heldFor = 0f;
        }
    }
}
