using System.Collections.Generic;
using UnityEngine;

public class MovingPlatformWaveController : MonoBehaviour
{
    private class WaveState
    {
        public double startTime;
        public int refCount;
        public readonly Dictionary<string, double> participantDurations = new Dictionary<string, double>();
        public double period;
    }

    private static MovingPlatformWaveController instance;
    private readonly Dictionary<string, WaveState> waves = new Dictionary<string, WaveState>();

    public static MovingPlatformWaveController GetOrCreate()
    {
        if (!Application.isPlaying)
            return null;

        if (instance != null)
            return instance;

        instance = FindObjectOfType<MovingPlatformWaveController>();
        if (instance != null)
            return instance;

        GameObject controllerObject = new GameObject("MovingPlatformWaveController");
        instance = controllerObject.AddComponent<MovingPlatformWaveController>();
        return instance;
    }

    public double RegisterWave(string waveKey, string participantId, double participantDuration)
    {
        string normalizedKey = NormalizeKey(waveKey);
        string normalizedParticipantId = NormalizeParticipantId(participantId);

        if (waves.TryGetValue(normalizedKey, out WaveState state))
        {
            state.refCount++;
            state.participantDurations[normalizedParticipantId] = Mathf.Max(0f, (float)participantDuration);
            RecalculatePeriod(state);
            return state.startTime;
        }

        state = new WaveState
        {
            startTime = Time.timeAsDouble,
            refCount = 1
        };

        state.participantDurations[normalizedParticipantId] = Mathf.Max(0f, (float)participantDuration);
        RecalculatePeriod(state);
        waves[normalizedKey] = state;
        return state.startTime;
    }

    public double GetWavePeriod(string waveKey)
    {
        string normalizedKey = NormalizeKey(waveKey);
        return waves.TryGetValue(normalizedKey, out WaveState state)
            ? state.period
            : 0d;
    }

    public void UnregisterWave(string waveKey, string participantId)
    {
        string normalizedKey = NormalizeKey(waveKey);
        string normalizedParticipantId = NormalizeParticipantId(participantId);
        if (!waves.TryGetValue(normalizedKey, out WaveState state))
            return;

        state.participantDurations.Remove(normalizedParticipantId);
        state.refCount--;
        if (state.refCount <= 0 || state.participantDurations.Count == 0)
        {
            waves.Remove(normalizedKey);
            return;
        }

        RecalculatePeriod(state);
    }

    private static string NormalizeKey(string waveKey)
    {
        return string.IsNullOrWhiteSpace(waveKey) ? "wave" : waveKey.Trim().ToLowerInvariant();
    }

    private static string NormalizeParticipantId(string participantId)
    {
        return string.IsNullOrWhiteSpace(participantId) ? "Participant" : participantId.Trim();
    }

    private static void RecalculatePeriod(WaveState state)
    {
        double maxDuration = 0d;
        foreach (KeyValuePair<string, double> pair in state.participantDurations)
        {
            if (pair.Value > maxDuration)
                maxDuration = pair.Value;
        }

        state.period = maxDuration;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
