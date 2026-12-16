using Meta.XR.EnvironmentDepth;
using UnityEngine;
using UnityEngine.Rendering;

public static class RoomDepth
{
    public static void StartFor(RoomRig rig)
    {
        if (!EnvironmentDepthManager.IsSupported)
            return;
        var manager = rig.GetComponent<EnvironmentDepthManager>();
        if (!manager)
            manager = rig.gameObject.AddComponent<EnvironmentDepthManager>();
        manager.OcclusionShadersMode = OcclusionShadersMode.HardOcclusion;
        var surface = new GameObject("Depth View");
        surface.transform.SetParent(rig.Head, false);
        surface.transform.localPosition = Vector3.forward;
        surface.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Resources.Load<Material>("DepthView");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.allowOcclusionWhenDynamic = false;
    }
}
