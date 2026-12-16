using UnityEngine;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;

public class InputMode : MonoBehaviour
{
    public RoomRig rig;
    public LineRenderer[] rays;
    public Transform[] dots;
    public Color live = new Color(0.95f, 0.97f, 1f, 0.85f);
    public Color idle = new Color(0.72f, 0.76f, 0.8f, 0.54f);

    public class Hand
    {
        public Transform pose;
        public WireHand view;
        public bool holding;
        public ToolKind tool;
        public bool toolArmed;
        public float Close
        {
            get
            {
                if (tool != ToolKind.Cutter || !toolArmed)
                    return 0f;
                float t = Mathf.InverseLerp(.035f, .88f, pull);
                return t * (2f - t);
            }
        }
        public Transform Palm => view ? view.grip : pose;
        public Transform Finger => view ? view.finger : pose;
        public Vector3 Point => view && view.point ? view.point.position : pose.position;
        public bool tracked;
        public bool trigger;
        public bool grip;
        public bool gripHint;
        public float squeeze;
        public float pull;
        public bool click;
        public bool grab;
        public bool left;
        public UIKey key;
        public float reach;
        public bool primary;
        public bool secondary;
        public bool primaryDown;
        public bool secondaryDown;
        public bool primaryTouch;
        public bool secondaryTouch;
        public bool triggerTouch;
        public bool stickTouch;
        public bool stick;
        public bool stickDown;
        public Vector2 axis;
        public Ray Ray => new Ray(pose.position, pose.forward);
    }

    public Hand[] hands = { new Hand(), new Hand() };
    public int Pointer { get; private set; } = 1;
    bool primed;

    void Start()
    {
        for (int i = 0; i < 2; i++)
        {
            Transform anchor = i == 0 ? rig.Left : rig.Right;
            if (!anchor)
                continue;
            var hand = Resources.Load<WireHand>(i == 0 ? "LeftHand" : "RightHand");
            if (!hand)
                continue;
            var old = anchor.GetComponentInChildren<OVRControllerHelper>(true);
            if (old)
                old.gameObject.SetActive(false);
            hands[i].view = Instantiate(hand, anchor, false);
            hands[i].view.gameObject.SetActive(false);
        }
    }

    static bool Flag(InputDevice device, InputFeatureUsage<bool> usage)
    {
        return device.TryGetFeatureValue(usage, out bool value) && value;
    }

    static float Amount(InputDevice device, InputFeatureUsage<float> usage)
    {
        device.TryGetFeatureValue(usage, out float value);
        return value;
    }


    static void ReadTouches(Hand hand, bool tracked, bool raw, OVRInput.Controller side, InputDevice device)
    {
        bool left = hand.left;
        hand.primaryTouch = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawTouch.X : OVRInput.RawTouch.A, side) : Flag(device, CommonUsages.primaryTouch));
        hand.secondaryTouch = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawTouch.Y : OVRInput.RawTouch.B, side) : Flag(device, CommonUsages.secondaryTouch));
        hand.triggerTouch = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawTouch.LIndexTrigger : OVRInput.RawTouch.RIndexTrigger, side) : hand.pull > .02f);
        hand.stickTouch = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawTouch.LThumbstick : OVRInput.RawTouch.RThumbstick, side) : Flag(device, CommonUsages.primary2DAxisTouch));
    }

    public void Read(bool menus)
    {
        for (int i = 0; i < hands.Length; i++)
        {
            Hand hand = hands[i];
            hand.left = i == 0;
            hand.pose = hand.left ? rig.Left : rig.Right;
            bool left = hand.left;
            var side = left ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            bool raw = (OVRInput.GetConnectedControllers() & side) == side;
            bool tracked = hand.pose && (raw ? rig.Tracked(left) : Flag(device, CommonUsages.isTracked));
            hand.pull = raw ? OVRInput.Get(left ? OVRInput.RawAxis1D.LIndexTrigger : OVRInput.RawAxis1D.RIndexTrigger, side) : Amount(device, CommonUsages.trigger);
            hand.squeeze = raw ? OVRInput.Get(left ? OVRInput.RawAxis1D.LHandTrigger : OVRInput.RawAxis1D.RHandTrigger, side) : Amount(device, CommonUsages.grip);
            bool trigger = tracked && hand.pull > (hand.trigger ? .32f : .52f);
            bool grip = tracked && hand.squeeze > (hand.grip ? .26f : .48f);
            hand.gripHint = tracked && hand.squeeze > .07f;
            bool primary = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawButton.X : OVRInput.RawButton.A, side) : Flag(device, CommonUsages.primaryButton));
            bool secondary = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawButton.Y : OVRInput.RawButton.B, side) : Flag(device, CommonUsages.secondaryButton));
            bool stick = tracked && (raw ? OVRInput.Get(left ? OVRInput.RawButton.LThumbstick : OVRInput.RawButton.RThumbstick, side) : Flag(device, CommonUsages.primary2DAxisClick));
            bool ready = primed && hand.tracked;
            hand.primaryDown = ready && primary && !hand.primary;
            hand.secondaryDown = ready && secondary && !hand.secondary;
            hand.stickDown = ready && stick && !hand.stick;
            hand.primary = primary;
            hand.secondary = secondary;
            hand.stick = stick;
            ReadTouches(hand, tracked, raw, side, device);
            hand.axis = Vector2.zero;
            if (tracked && raw)
                hand.axis = OVRInput.Get(left ? OVRInput.RawAxis2D.LThumbstick : OVRInput.RawAxis2D.RThumbstick, side);
            else if (tracked)
                device.TryGetFeatureValue(CommonUsages.primary2DAxis, out hand.axis);
            hand.click = primed && hand.tracked && !hand.trigger && trigger;
            hand.grab = primed && hand.tracked && !hand.grip && grip;
            hand.tracked = tracked;
            hand.trigger = trigger;
            hand.grip = grip;
            if (hand.view)
            {
                hand.view.gameObject.SetActive(tracked);
                if (tracked)
                    hand.view.Pose(hand);
            }
            hand.key = null;
            hand.reach = 1.25f;
            if (menus && tracked && Physics.Raycast(hand.Ray, out RaycastHit hit, 5f, 1 << 5, QueryTriggerInteraction.Collide))
            {
                hand.key = hit.collider.GetComponent<UIKey>();
                if (hand.key)
                    hand.reach = hit.distance;
            }
        }
        int other = 1 - Pointer;
        if (hands[other].tracked && (!hands[Pointer].tracked || hands[other].click || (!hands[Pointer].key && hands[other].key)))
            Pointer = other;
        primed = true;
    }

    public void Draw(bool show, Vector3? end)
    {
        for (int i = 0; i < hands.Length; i++)
        {
            Hand hand = hands[i];
            bool visible = show && hand.tracked && (i == Pointer || hand.key);
            rays[i].enabled = visible;
            dots[i].gameObject.SetActive(visible);
            if (!visible)
                continue;
            Vector3 tip = hand.Ray.GetPoint(hand.reach);
            bool active = hand.key;
            if (i == Pointer && !hand.key && end.HasValue)
            {
                tip = end.Value;
                active = true;
            }
            rays[i].SetPosition(0, hand.Ray.GetPoint(0.035f));
            rays[i].SetPosition(1, tip);
            rays[i].startColor = active ? live : idle;
            rays[i].endColor = rays[i].startColor;
            dots[i].position = tip;
        }
    }

    public void DrawRight(Vector3? point)
    {
        Pointer = 1;
        Draw(true, point);
    }

    public void Clear()
    {
        primed = false;
    }
}
