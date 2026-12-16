using System;
using UnityEngine;

public class CaseClock : MonoBehaviour
{
    public Segment[] bars;
    public AudioSource sound;
    public AudioSource alarm;
    public AudioSource impact;
    public AudioSource shutdown;
    public Color lit = new Color32(255, 193, 123, 255);
    public Color unlit = new Color32(64, 50, 42, 255);
    static readonly int[] Digits = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
    int displayed = int.MinValue;
    double deadline = -1;
    double nextBeat;
    bool warning;
    bool paused;

    static double NextBeat(double remaining)
    {
        int first = (int)Math.Ceiling(remaining * 12 - .000001) - 1;
        for (int step = first; step >= first - 12; step--)
        {
            double left = step / 12d;
            if (left <= 3)
                return 3;
            int rate = 1;
            if (left <= 15)
                rate = 4;
            else if (left <= 25)
                rate = 3;
            else if (left <= 45)
                rate = 2;
            if (step % (12 / rate) == 0)
                return left;
        }
        return 3;
    }

    public void Count(double remaining)
    {
        Set((int)Math.Ceiling(Math.Max(0, remaining)), false);
        if (paused)
            return;
        if (remaining <= 0)
        {
            StopClock();
            return;
        }
        double now = AudioSettings.dspTime;
        if (deadline < 0 || Math.Abs(deadline - now - remaining) > .12)
        {
            StopClock();
            deadline = now + remaining;
            nextBeat = NextBeat(remaining);
        }
        if (warning)
            return;
        if (remaining < nextBeat - .08)
            nextBeat = NextBeat(remaining + .001);
        if (remaining - nextBeat > .10)
            return;
        double when = now + Math.Max(0, remaining - nextBeat);
        if (nextBeat <= 3)
        {
            warning = true;
            int offset = (int)(Math.Max(0, 3 - remaining) * alarm.clip.frequency);
            alarm.timeSamples = Mathf.Clamp(offset, 0, alarm.clip.samples - 1);
            alarm.PlayScheduled(when);
            return;
        }
        sound.PlayScheduled(when);
        nextBeat = NextBeat(nextBeat);
    }

    void StopClock()
    {
        sound.Stop();
        alarm.Stop();
        deadline = -1;
        warning = false;
    }

    public void Silence()
    {
        StopClock();
        impact.Stop();
        shutdown.Stop();
        paused = false;
    }

    public void PauseAudio(bool value)
    {
        if (paused == value)
            return;
        paused = value;
        if (paused)
        {
            StopClock();
            impact.Pause();
            shutdown.Pause();
        }
        else
        {
            impact.UnPause();
            shutdown.UnPause();
        }
    }

    public void Blast()
    {
        StopClock();
        impact.Play();
    }

    public void Set(int seconds, bool tick)
    {
        if (tick && seconds >= 0)
            sound.PlayOneShot(sound.clip);
        if (displayed == seconds)
            return;
        displayed = seconds;
        if (seconds < 0)
        {
            for (int i = 0; i < 4; i++)
                Digit(i, -1);
            return;
        }
        seconds = Mathf.Clamp(seconds, 0, 5999);
        int minutes = seconds / 60;
        int rest = seconds % 60;
        Digit(0, minutes / 10);
        Digit(1, minutes % 10);
        Digit(2, rest / 10);
        Digit(3, rest % 10);
    }

    void Digit(int place, int number)
    {
        int mask = number < 0 ? 64 : Digits[number];
        for (int i = 0; i < 7; i++)
        {
            bool on = (mask & (1 << i)) != 0;
            bars[place * 7 + i].color = on ? lit : unlit;
        }
    }
}
