using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Radio : MonoBehaviour
{
    AudioSource speaker;
    readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
    readonly Dictionary<string, int> last = new Dictionary<string, int>();
    float idle, age, look, smallAfter, strainAfter, resultWait;
    bool greeted, waited, aside, sawBack, strained, timed;
    int previous, score;
    string resultLine;

    public bool Speaking => speaker.isPlaying;
    public bool CheckBack => !sawBack;

    void Awake()
    {
        speaker = GetComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0;
        speaker.priority = 16;
        string[] groups = { "Start", "Retry", "Win", "Idle", "Patience", "Thirty", "Fifteen", "Joke", "First",
            "CloseWin", "Two", "Practice", "Small", "Back", "Last", "Strain", "Unlock", "Final" };
        foreach (string group in groups)
            clips[group] = Resources.LoadAll<AudioClip>("Voice/" + group);
    }

    void Say(string group, float delay = 0f)
    {
        var pool = clips[group];
        if (pool.Length == 0)
            return;
        int choice = Random.Range(0, pool.Length);
        if (pool.Length > 1 && last.TryGetValue(group, out int skip) && choice == skip)
            choice = (skip + Random.Range(1, pool.Length)) % pool.Length;
        last[group] = choice;
        speaker.Stop();
        speaker.clip = pool[choice];
        if (delay > 0)
            speaker.PlayDelayed(delay);
        else
            speaker.Play();
    }

    public void Stop()
    {
        speaker.Stop();
        resultLine = null;
    }

    public void Menu()
    {
        Stop();
        idle = 0;
        greeted = waited = false;
        smallAfter = 0;
    }

    public void Wait(bool input, float dt)
    {
        idle = input ? 0 : idle + dt;
        if (!greeted && idle >= 7)
        {
            greeted = true;
            idle = 0;
            Say("Idle");
        }
        else if (greeted && !waited && idle >= 35)
        {
            waited = true;
            Say("Patience");
        }
    }

    public void Small()
    {
        if (Time.unscaledTime < smallAfter || speaker.isPlaying)
            return;
        smallAfter = Time.unscaledTime + 10f;
        Say("Small");
    }

    public float Lesson(string id)
    {
        Stop();
        var clip = Resources.Load<AudioClip>("TrainingVoice/" + id);
        if (!clip)
            return 0f;
        speaker.clip = clip;
        speaker.Play();
        return clip.length;
    }

    public void Begin(bool mission, int seconds, bool guided = false)
    {
        Stop();
        timed = mission;
        previous = seconds;
        age = look = strainAfter = 0;
        aside = sawBack = strained = false;
        score = 0;
        if (!mission)
        {
            if (!guided)
                Say("Practice");
        }
        else if (PlayerPrefs.GetInt("RadioRetry", 0) == 1)
        {
            PlayerPrefs.DeleteKey("RadioRetry");
            PlayerPrefs.Save();
            Say("Retry");
        }
        else if (Random.value < .65f)
            Say("Start");
    }

    public void Tick(int seconds, int solved, int total, float twist, bool seesBack, float dt)
    {
        age += dt;
        look = seesBack ? look + dt : 0f;
        bool progress = solved > score;
        score = solved;
        if (twist < .55f)
            strained = false;
        if (timed)
        {
            int from = previous;
            previous = seconds;
            if (seconds <= 3)
            {
                if (speaker.isPlaying)
                    Stop();
                return;
            }
            if (from > 15 && seconds <= 15)
            {
                Say("Fifteen");
                return;
            }
            if (from > 30 && seconds <= 30)
            {
                Say("Thirty");
                return;
            }
        }
        if (speaker.isPlaying)
            return;
        if (twist > .72f && !strained && age >= strainAfter)
        {
            strained = true;
            strainAfter = age + 12f;
            Say("Strain");
            return;
        }
        if (timed && seconds <= 8)
            return;
        if (progress && solved == total - 1)
        {
            Say("Last");
            return;
        }
        if (progress && solved == 1 && Random.value < .40f)
        {
            Say("First");
            return;
        }
        if (!sawBack && look >= .5f)
        {
            sawBack = true;
            Say("Back");
            return;
        }
        if (timed && !aside && age >= 22 && seconds > 36)
        {
            aside = true;
            if (Random.value < .28f)
                Say("Joke");
        }
    }

    public void Finish(bool mission, bool won, int seconds)
    {
        Stop();
        if (!won)
        {
            if (mission)
            {
                PlayerPrefs.SetInt("RadioRetry", 1);
                PlayerPrefs.Save();
            }
            return;
        }
        string group = "Win";
        if (mission && seconds <= 5)
            group = "CloseWin";
        if (mission && seconds == 2)
            group = "Two";
        Say(group, .22f);
    }

    public void Milestone(bool final)
    {
        resultLine = final ? "Final" : "Unlock";
        resultWait = .6f + speaker.clip.length;
    }

    public void Result(float dt)
    {
        if (resultLine == null)
            return;
        resultWait -= dt;
        if (resultWait > 0 || speaker.isPlaying)
            return;
        Say(resultLine);
        resultLine = null;
    }

    public void Pause(bool paused)
    {
        if (paused)
            speaker.Pause();
        else
            speaker.UnPause();
    }
}
