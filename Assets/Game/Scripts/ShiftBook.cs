using UnityEngine;

public static class ShiftBook
{
    static readonly int[] times = { 100, 94, 86, 99, 91, 100, 92, 104, 108, 105 };
    static readonly int[][] jobs =
    {
        new[] {1,6},
        new[] {1,6,7},
        new[] {3,6,7},
        new[] {1,3,4,0},
        new[] {7,8,2,4},
        new[] {0,3,5,7,9},
        new[] {2,4,6,8,9},
        new[] {0,1,3,5,9,10},
        new[] {2,4,5,6,8,10,11},
        new[] {0,2,5,7,8,9,10,11}
    };
    public static int Open => Mathf.Clamp(PlayerPrefs.GetInt("OpenShift", 1), 1, jobs.Length);
    public static int TimeFor(int level) => times[level - 1];
    public static int Count(int level) => jobs[level - 1].Length;
    public static int[] Jobs(int level) => (int[])jobs[level - 1].Clone();
    public static bool Win(int level)
    {
        if (level != Open || PlayerPrefs.GetInt("LastShift", 0) >= level)
            return false;
        PlayerPrefs.SetInt("LastShift", level);
        PlayerPrefs.SetInt("OpenShift", Mathf.Min(jobs.Length, level + 1));
        PlayerPrefs.Save();
        return true;
    }
}
