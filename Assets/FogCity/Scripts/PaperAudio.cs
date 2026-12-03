using UnityEngine;

namespace FogCity
{
    internal sealed class PaperAudio
    {
        private const int Rate = 22050;
        private readonly AudioSource effects;
        private readonly AudioClip step;
        private readonly AudioClip flap;
        private bool higherStep;

        internal PaperAudio(GameObject parent)
        {
            var ambience = parent.AddComponent<AudioSource>();
            ambience.clip = MakeClip("Cliff air", 4f, 19, true);
            ambience.loop = true;
            ambience.volume = .12f;
            ambience.Play();

            effects = parent.AddComponent<AudioSource>();
            step = MakeClip("Cardstock footstep", .14f, 37, false);
            flap = MakeClip("Paper rustle", .24f, 143, false);
        }

        internal void Step(bool landed)
        {
            effects.pitch = higherStep ? 1.07f : .96f;
            higherStep = !higherStep;
            effects.PlayOneShot(step, landed ? .48f : .25f);
        }

        internal void Page()
        {
            effects.pitch = 1f;
            effects.PlayOneShot(flap, .32f);
        }

        private static AudioClip MakeClip(string name, float duration, int seed, bool air)
        {
            float[] samples = new float[Mathf.RoundToInt(duration * Rate)];
            var random = new System.Random(seed);
            float soft = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                soft += ((float)random.NextDouble() * 2f - 1f - soft) * (air ? .017f : .14f);
                float envelope = air ? Mathf.Sin(Mathf.PI * time / duration)
                                     : Mathf.Min(time * 150f, 1f) * Mathf.Exp(-20f * time);
                float hum = air ? .032f * Mathf.Sin(2f * Mathf.PI * 73f * time) : 0f;
                samples[i] = (soft + hum) * envelope;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
