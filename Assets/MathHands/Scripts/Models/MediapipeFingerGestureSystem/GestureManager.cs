using System;
using System.Collections.Generic;
using UnityEngine;
using MediapipeFingerGestureSystem.Gestures;
using ServiceLocatorFramework;

namespace MediapipeFingerGestureSystem
{
    public class GestureManager : MonoBehaviour, IGestureManager
    {
        private readonly List<AbstractGesture> _gestures = new List<AbstractGesture>(25);

        public event Action<string, AbstractGesture> OnGestureEvaluated;

        private void Awake()
        {
            ServiceLocator.Current.Register<IGestureManager>(this);
            RegisterDefaultGestures();
        }

        private void OnDestroy()
        {
            ServiceLocator.Current.Unregister<IGestureManager>();
        }

        private void RegisterDefaultGestures()
        {
            _gestures.Clear();
            RegisterGesture(new MiddleFingerGesture());
            RegisterGesture(new FistGesture());
            RegisterGesture(new OneFingerGesture());
            RegisterGesture(new TwoFingerGesture());
            RegisterGesture(new ThreeFingerGesture());
            RegisterGesture(new FourFingerGesture());
            RegisterGesture(new FiveFingerGesture());
        }

        public void RegisterGesture(AbstractGesture gesture)
        {
            if (gesture != null && !_gestures.Contains(gesture))
                _gestures.Add(gesture);
        }

        public AbstractGesture EvaluateGesture(HandGestureData data)
        {
            foreach (var gesture in _gestures)
            {
                if (gesture.IsDetected(data))
                {
                    OnGestureEvaluated?.Invoke(data.HandLabel, gesture);
                    return gesture;
                }
            }
            return null;
        }
    }
}
