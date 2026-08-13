using System;

namespace MediapipeFingerGestureSystem
{
    public interface IGestureManager
    {
        event Action<string, AbstractGesture> OnGestureEvaluated;
        void RegisterGesture(AbstractGesture gesture);
        AbstractGesture EvaluateGesture(HandGestureData data);
    }
}
