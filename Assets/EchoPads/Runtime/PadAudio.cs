using UnityEngine;

namespace EchoPads
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PadAudio : MonoBehaviour
    {
        private static readonly float[] Pitches = { 1f, 1.189207f, 1.498307f, 1.781797f };
        private AudioSource source;
        private AudioClip note;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.48f;

            const int rate = 44100;
            var samples = new float[rate / 4];
            for (int i = 0; i < samples.Length; i++)
            {
                float seconds = (float)i / rate;
                float phase = 2f * Mathf.PI * 261.626f * seconds;
                float envelope = Mathf.Min(1f, seconds * 200f) * Mathf.Exp(-seconds * 18f);
                float fade = Mathf.Min(1f, (samples.Length - i - 1) / 250f);
                samples[i] = (Mathf.Sin(phase) + 0.24f * Mathf.Sin(phase * 2f) +
                    0.12f * Mathf.Sin(phase * 3f)) * envelope * fade * 0.55f;
            }

            note = AudioClip.Create("Echo Pads synthesized tone", samples.Length, 1, rate, false);
            note.SetData(samples, 0);
        }

        public void SetMuted(bool muted)
        {
            source.mute = muted;
            if (muted)
                source.Stop();
        }

        public void Stop() => source.Stop();

        public void Play(int pad) => PlayPitch(Pitches[pad]);

        public void PlayMistake() => PlayPitch(0.56f);

        private void PlayPitch(float pitch)
        {
            source.Stop();
            source.pitch = pitch;
            source.clip = note;
            source.Play();
        }

        private void OnDestroy() => Destroy(note);
    }
}
