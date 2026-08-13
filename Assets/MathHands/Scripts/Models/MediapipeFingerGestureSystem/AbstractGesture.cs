namespace MediapipeFingerGestureSystem
{
    public abstract class AbstractGesture
    {
        public abstract string GestureName { get; }
        public abstract bool IsDetected(HandGestureData data);
    }
}
