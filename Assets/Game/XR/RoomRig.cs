using Meta.XR;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.Android;

public class RoomRig : MonoBehaviour
{
    public Transform Head;
    public Transform Left;
    public Transform Right;
    public EnvironmentRaycastManager depth;
    public MRUK roomData;

    const string ScenePermission = OVRPermissionsRequester.ScenePermission;
    const string AskedKey = "sceneAsked";
    bool started;
    bool hasRoomRequest;
    bool permissionPending;
    System.Threading.Tasks.Task<MRUK.LoadDeviceResult> roomLoad;
    public bool HasRoomMap => roomData && roomData.Rooms != null && roomData.Rooms.Count > 0;

    public void RequestRoomScan()
    {
        if (!roomData || !SceneAccess || Application.platform != RuntimePlatform.Android)
            return;
        if (roomLoad != null && !roomLoad.IsCompleted)
            return;
        roomLoad = roomData.LoadSceneFromDevice(true);
    }


    public bool Ready
    {
        get
        {
            if (Head == null || !OVRManager.isHmdPresent)
                return false;
            if (!OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.EyeCenter))
                return false;
            return Head.localPosition.sqrMagnitude > 0.001f;
        }
    }

    public bool SceneAccess => Application.isEditor || Permission.HasUserAuthorizedPermission(ScenePermission);

    public void OpenRoom()
    {
        RoomSurface.Install(this);
        if (Application.platform != RuntimePlatform.Android || permissionPending)
            return;

        started = true;
        if (SceneAccess)
            LoadRoom();
        else if (!PlayerPrefs.HasKey(AskedKey))
            AskPermission();
    }

    public void RetryAccess()
    {
        if (SceneAccess || permissionPending)
            return;

        if (PlayerPrefs.HasKey(AskedKey) && !Permission.ShouldShowRequestPermissionRationale(ScenePermission))
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var uriType = new AndroidJavaClass("android.net.Uri");
            using var uri = uriType.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier);
            using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri);
            activity.Call("startActivity", intent);
            return;
        }
        AskPermission();
    }

    void AskPermission()
    {
        permissionPending = true;
        PlayerPrefs.SetInt(AskedKey, 1);
        PlayerPrefs.Save();
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += Granted;
        callbacks.PermissionDenied += Denied;
        callbacks.PermissionRequestDismissed += Denied;
        Permission.RequestUserPermission(ScenePermission, callbacks);
    }

    void Denied(string permission)
    {
        permissionPending = false;
    }

    void Granted(string permission)
    {
        permissionPending = false;
        LoadRoom();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!started || !focused)
            return;

        if (SceneAccess)
            LoadRoom();
        else
            hasRoomRequest = false;
    }

    void LoadRoom()
    {
        if (roomData == null || hasRoomRequest)
            return;
        hasRoomRequest = true;
        StartCoroutine(LoadWhenTracked());
    }

    System.Collections.IEnumerator LoadWhenTracked()
    {
        while (!Ready && SceneAccess)
            yield return null;

        if (SceneAccess)
            roomLoad = roomData.LoadSceneFromDevice(false);
    }

    OVRInput.Controller Controller(bool left)
    {
        if (left)
            return OVRInput.Controller.LTouch;

        return OVRInput.Controller.RTouch;
    }

    public bool Tracked(bool left)
    {
        return OVRInput.GetControllerPositionTracked(Controller(left));
    }

    public bool Trigger(bool left)
    {
        return OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, Controller(left));
    }

    public bool Grip(bool left)
    {
        return OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, Controller(left));
    }

    public void Pulse(bool left, float strength, float seconds)
    {
        var node = XRNode.RightHand;
        if (left)
            node = XRNode.LeftHand;
        var device = InputDevices.GetDeviceAtXRNode(node);
        device.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
    }

    public bool TryPoint(Ray ray, out Pose pose)
    {
        pose = Pose.identity;
        if (!SceneAccess || depth == null || !EnvironmentRaycastManager.IsSupported)
            return false;
        if (!depth.Raycast(ray, out var hit, 4f))
            return false;
        if (Vector3.Dot(hit.normal, Vector3.up) < 0.94f)
            return false;
        pose = FacingPose(hit.point);
        return true;
    }

    Pose FacingPose(Vector3 position)
    {
        var forward = Vector3.ProjectOnPlane(position - Head.position, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        return new Pose(position, Quaternion.LookRotation(forward));
    }

    public bool TryTable(Vector2 size, out Pose pose)
    {
        pose = Pose.identity;
        if (roomData == null || roomData.Rooms.Count == 0 || Head == null)
            return false;
        var room = roomData.GetCurrentRoom();
        if (room == null)
            return false;

        float nearest = float.PositiveInfinity;
        foreach (var anchor in room.Anchors)
        {
            if ((anchor.Label & MRUKAnchor.SceneLabels.TABLE) == 0)
                continue;
            var center = anchor.GetAnchorCenter();
            if (!Top(anchor, center + Vector3.up * 2f, out var top))
                continue;
            var target = FacingPose(top);
            float distance = Vector3.Distance(Head.position, top);
            if (distance >= nearest || !Fits(anchor, target, size))
                continue;
            nearest = distance;
            pose = target;
        }
        return nearest < float.PositiveInfinity;
    }

    bool Top(MRUKAnchor anchor, Vector3 above, out Vector3 point)
    {
        point = Vector3.zero;
        if (!anchor.Raycast(new Ray(above, Vector3.down), 3f, out var hit))
            return false;
        if (Vector3.Dot(hit.normal, Vector3.up) < 0.94f)
            return false;
        point = hit.point;
        return true;
    }

    bool Fits(MRUKAnchor anchor, Pose pose, Vector2 size)
    {
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                var edge = new Vector3(x * (size.x / 2f + 0.025f), 0, z * (size.y / 2f + 0.025f));
                var corner = pose.position + pose.rotation * edge;
                if (!Top(anchor, corner + Vector3.up * 0.15f, out var point))
                    return false;
                if (Mathf.Abs(point.y - corner.y) > 0.02f)
                    return false;
            }
        }
        return true;
    }
}
