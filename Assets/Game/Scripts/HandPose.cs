using UnityEngine;

public class HandPose : ScriptableObject
{
    [System.Serializable]
    public class Bone
    {
        public string name;
        public Quaternion driver, open, shut;
    }

    public Bone[] bones;
}
