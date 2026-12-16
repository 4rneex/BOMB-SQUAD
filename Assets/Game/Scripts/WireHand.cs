using UnityEngine;

public class WireHand : MonoBehaviour
{
    public Transform[] joints;
    public int[] fingers;
    public Vector3[] axes;
    public Quaternion[] rest;
    public Transform grip;
    public Transform finger;
    public Transform point;
    public HandPose poses;
    Quaternion wrist;
    bool wristReady;
    float driverWeight;
    float cutterWeight;

    public void Pose(InputMode.Hand hand)
    {
        Draw(hand, Time.unscaledDeltaTime);
    }

    void Draw(InputMode.Hand hand, float delta)
    {
        float speed = delta / .115f;
        driverWeight = Mathf.MoveTowards(driverWeight, hand.tool == ToolKind.Driver || hand.tool == ToolKind.Pen || hand.tool == ToolKind.Lens ? 1f : 0f, speed);
        cutterWeight = Mathf.MoveTowards(cutterWeight, hand.tool == ToolKind.Cutter ? 1f : 0f, speed);
        float driverMix = Mathf.SmoothStep(0f, 1f, driverWeight);
        float cutterMix = Mathf.SmoothStep(0f, 1f, cutterWeight);
        if (!wristReady)
        {
            wrist = transform.localRotation;
            wristReady = true;
        }
        transform.localRotation = Quaternion.AngleAxis(69f * cutterMix, Vector3.right) * wrist;
        float close = hand.Close;
        float thumb = hand.stickTouch || hand.primaryTouch || hand.secondaryTouch ? 27f : 10f;
        float index = 6f + hand.pull * 61f;
        float grip = 13f + hand.squeeze * 55f;
        if (hand.holding && hand.tool != ToolKind.Driver && hand.tool != ToolKind.Cutter)
        {
            thumb = 33f;
            index = Mathf.Max(index, 54f);
            grip = Mathf.Max(grip, 63f);
        }
        for (int i = 0; i < joints.Length; i++)
        {
            float angle = grip;
            if (fingers[i] < 0)
                angle = 0f;
            if (fingers[i] == 0)
                angle = thumb;
            if (fingers[i] == 1)
                angle = index;
            var rotation = rest[i] * Quaternion.AngleAxis(angle, axes[i]);
            if (driverWeight > 0f)
                rotation = Quaternion.Slerp(rotation, poses.bones[i].driver, driverMix);
            if (cutterWeight > 0f)
            {
                var bone = poses.bones[i];
                var cutter = Quaternion.Slerp(bone.open, bone.shut, close);
                rotation = Quaternion.Slerp(rotation, cutter, cutterMix);
            }
            joints[i].localRotation = rotation;
        }
    }
}
