using UnityEngine;

/// <summary>
/// Sintetiza e reproduz efeitos sonoros básicos de ténis de mesa sem depender de ficheiros externos.
/// </summary>
public class GameAudio : MonoBehaviour
{
    private const int SampleRate = 44100;

    private AudioSource audioSource;
    private AudioClip paddleClip;
    private AudioClip tableClip;
    private AudioClip netClip;
    private AudioClip winClip;
    private AudioClip loseClip;

    private BallController ballController;
    private ScoreManager scoreManager;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        paddleClip = CreatePercussiveTone("PaddleHit", 520f, 320f, 0.055f, 0.45f);
        tableClip = CreatePercussiveTone("TableBounce", 880f, 640f, 0.04f, 0.35f);
        netClip = CreatePercussiveTone("NetHit", 220f, 120f, 0.07f, 0.3f);
        winClip = CreateArpeggio("MatchWin", new[] { 523.25f, 659.25f, 783.99f }, 0.11f, 0.3f);
        loseClip = CreateArpeggio("MatchLose", new[] { 392f, 329.63f, 261.63f }, 0.12f, 0.28f);
    }

    public void Initialize(BallController ball, ScoreManager score)
    {
        Unsubscribe();
        ballController = ball;
        scoreManager = score;

        if (ballController != null)
        {
            ballController.BallHitPaddle += PlayPaddleHit;
            ballController.BallHitTable += PlayTableBounce;
            ballController.BallHitNet += PlayNetHit;
        }

        if (scoreManager != null)
            scoreManager.MatchFinished += PlayMatchResult;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (ballController != null)
        {
            ballController.BallHitPaddle -= PlayPaddleHit;
            ballController.BallHitTable -= PlayTableBounce;
            ballController.BallHitNet -= PlayNetHit;
        }

        if (scoreManager != null)
            scoreManager.MatchFinished -= PlayMatchResult;
    }

    private void PlayPaddleHit()
    {
        PlayClip(paddleClip, Random.Range(0.95f, 1.07f));
    }

    private void PlayTableBounce()
    {
        PlayClip(tableClip, Random.Range(0.96f, 1.05f));
    }

    private void PlayNetHit()
    {
        PlayClip(netClip, 1f);
    }

    private void PlayMatchResult(bool playerWon)
    {
        PlayClip(playerWon ? winClip : loseClip, 1f);
    }

    private void PlayClip(AudioClip clip, float pitch)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
    }

    private static AudioClip CreatePercussiveTone(
        string clipName,
        float startFrequency,
        float endFrequency,
        float duration,
        float volume)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFrequency, endFrequency, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float envelope = Mathf.Pow(1f - t, 2.2f);
            samples[i] = Mathf.Sin(phase) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateArpeggio(
        string clipName,
        float[] frequencies,
        float noteDuration,
        float volume)
    {
        int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
        int totalSamples = samplesPerNote * frequencies.Length;
        float[] samples = new float[totalSamples];

        for (int n = 0; n < frequencies.Length; n++)
        {
            float freq = frequencies[n];
            for (int i = 0; i < samplesPerNote; i++)
            {
                float t = (float)i / samplesPerNote;
                float envelope = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
                float sample = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate) * envelope * volume;
                samples[n * samplesPerNote + i] = sample;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
