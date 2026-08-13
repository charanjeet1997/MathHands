namespace MediapipeFingerGestureSystem.Gestures
{
    public class FourFingerGesture : AbstractGesture
    {
        public override string GestureName => "4 FINGERS";

        public override bool IsDetected(HandGestureData data)
        {
            return data.ExtendedCount == 4;
        }
    }
}
