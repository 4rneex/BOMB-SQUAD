using UnityEngine;

[System.Serializable]
public class FieldWords
{
    public string menu;
    public string virtualTable;
    public string select;
    public string distance;
    public string slow;
    public string room;
    public string scan;
    public string setHeight;
    public string kit;
    public string aimDown;
    public string strain;
    public string driver;
    public string trim;
    public string loosen;
    public string lift;
    public string turn;
    public string echo;
    public string retry;
    public string realTable;
    public string lost;
    public string cover;
    public string phase;
    public string stencil;
    public string cut;
    public string hold;
    public string shift, training, trigger, watch, putDown;
    public string replay, seeKeys, tapKeys, done;
    public string undo;

    static FieldWords text;
    public static FieldWords Text
    {
        get
        {
            if (text == null)
                text = JsonUtility.FromJson<FieldWords>(Resources.Load<TextAsset>("FieldWords").text);
            return text;
        }
    }
}
