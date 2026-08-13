namespace MediapipeFingerGestureSystem.Gestures
{
    public class TwoFingerGesture : AbstractGesture
    {
        public override string GestureName => "2 FINGERS";

        public override bool IsDetected(HandGestureData data)
        {
            return data.ExtendedCount == 2;
        }
    }
}
