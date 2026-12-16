using Meta.XR.MRUtilityKit;
using UnityEngine;

public static class RoomSurface
{
    public const int Layer = 25;
    public const int Mask = 1 << Layer;

    public static void Install(RoomRig rig)
    {
        if (!rig.roomData || rig.GetComponent<EffectMesh>())
            return;
        var surface = rig.gameObject.AddComponent<EffectMesh>();
        surface.Labels = (MRUKAnchor.SceneLabels)(-1) & ~MRUKAnchor.SceneLabels.INVISIBLE_WALL_FACE;
        surface.CutHoles = MRUKAnchor.SceneLabels.DOOR_FRAME | MRUKAnchor.SceneLabels.WINDOW_FRAME;
        surface.Layer = Layer;
        surface.Colliders = true;
        surface.MeshMaterial = Resources.Load<Material>("RoomMask");
        surface.HideMesh = !surface.MeshMaterial;
        surface.CastShadow = false;
        surface.SpawnOnStart = MRUK.RoomFilter.AllRooms;
    }

    public static float Floor(RoomRig rig, Vector3 position)
    {
        if (rig && rig.HasRoomMap)
        {
            var ray = new Ray(position + Vector3.up * .15f, Vector3.down);
            float level = float.NegativeInfinity;
            foreach (var room in rig.roomData.Rooms)
            {
                if (!room)
                    continue;
                foreach (var floor in room.FloorAnchors)
                    if (floor && floor.Raycast(ray, 4f, out var hit))
                        level = Mathf.Max(level, hit.point.y);
            }
            if (!float.IsNegativeInfinity(level))
                return level;
        }
        if (rig && rig.Head && rig.Head.parent)
            return rig.Head.parent.position.y;
        return rig ? rig.transform.position.y : 0f;
    }
}
