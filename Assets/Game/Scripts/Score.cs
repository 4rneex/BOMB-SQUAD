using System;
using UnityEngine;

public class Score : MonoBehaviour
{
    public AudioSource[] layers;
    [Range(0, 1)] public float volume = .58f;

    const double Bar = 2.53;
    const float Blend = .54f;
    readonly float[] weights = new float[4];
    double origin, savedPhase, changeAt;
    float duration, gain, level;
    int current, target;
    bool running, paused, ending;

    public void Begin(float seconds)
    {
        Silence();
        duration = Mathf.Max(.001f, seconds);
        level = 1;
        weights[0] = 1;
        running = true;
        Schedule(0);
    }

    void Schedule(double phase)
    {
        double start = AudioSettings.dspTime + .08;
        origin = start - phase;
        foreach (var source in layers)
        {
            var clip = source.clip;
            source.timeSamples = (int)(Math.Round(phase * clip.frequency) % clip.samples);
            source.PlayScheduled(start);
        }
    }

    public void Count(double remaining, bool speaking)
    {
        if (!running || ending || paused)
            return;
        float fraction = (float)(remaining / duration);
        int next = 0;
        if (fraction <= .15f)
            next = 3;
        else if (fraction <= .25f)
            next = 2;
        else if (fraction <= .45f)
            next = 1;
        if (next != target)
        {
            double phase = Math.Max(0, AudioSettings.dspTime - origin);
            double grid = next == 3 || next > current + 1 || duration < 30f ? Bar / 4 : Bar;
            changeAt = Math.Ceiling(phase / grid) * grid;
            target = next;
        }
        level = Mathf.InverseLerp(3f, 3.65f, (float)remaining);
        if (speaking)
            level *= .45f;
    }

    void Update()
    {
        if (!running || paused)
            return;
        float dt = Time.unscaledDeltaTime;
        if (target != current && AudioSettings.dspTime - origin >= changeAt)
            current = target;
        float speed = ending ? 6f : level < gain ? 9f : 2f;
        gain = Mathf.MoveTowards(gain, ending ? 0f : level, dt * speed);
        for (int i = 0; i < layers.Length; i++)
        {
            weights[i] = Mathf.MoveTowards(weights[i], i == current ? 1f : 0f, dt / Blend);
            layers[i].volume = volume * gain * Mathf.Sqrt(weights[i]);
        }
        if (ending && gain == 0f)
            Silence();
    }

    public void Finish()
    {
        ending = true;
    }

    public void Pause(bool stop)
    {
        if (!running || paused == stop)
            return;
        paused = stop;
        if (stop)
        {
            savedPhase = Math.Max(0, AudioSettings.dspTime - origin);
            foreach (var source in layers)
                source.Stop();
            gain = 0;
        }
        else
        {
            foreach (var source in layers)
                source.volume = 0;
            Schedule(savedPhase);
        }
    }

    public void Silence()
    {
        foreach (var source in layers)
        {
            source.Stop();
            source.volume = 0;
        }
        Array.Clear(weights, 0, weights.Length);
        running = paused = ending = false;
        current = target = 0;
        gain = 0;
    }
}

