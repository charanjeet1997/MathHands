namespace MediapipeFingerGestureSystem.Gestures
{
    public class ThreeFingerGesture : AbstractGesture
    {
        public override string GestureName => "3 FINGERS";

        public override bool IsDetected(HandGestureData data)
        {
            return data.ExtendedCount == 3;
        }
    }
}
