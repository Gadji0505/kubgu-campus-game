using UnityEngine;

namespace KubGU.ThreeD {
    internal static class CampusAudio {
        const int SampleRate = 22050;

        public static AudioClip CreateTone(string name, float frequency, float seconds, float strength) {
            int count = (int)(SampleRate * seconds);
            var samples = new float[count];
            for (int i = 0; i < count; i++) {
                float t = i / (float)SampleRate;
                float wave = .78f * Mathf.Sin(2 * Mathf.PI * frequency * t) +
                    .22f * Mathf.Sin(4 * Mathf.PI * frequency * t);
                float envelope = Mathf.Min(1, t / .012f) * Mathf.Pow(1 - i / (float)count, 1.6f);
                samples[i] = wave * strength * envelope;
            }
            var clip = AudioClip.Create(name,count,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public static AudioClip CreateAmbience() {
            const int seconds = 16;
            int count = SampleRate * seconds;
            var samples = new float[count];
            float noise = 0, breeze = 0;
            var random = new System.Random(149);
            for (int i = 0; i < count; i++) {
                float t = i / (float)SampleRate;
                noise += (((float)random.NextDouble() * 2 - 1) - noise) * .09f;
                breeze += (noise - breeze) * .025f;
                float fade = Mathf.Min(1, Mathf.Min(t, seconds-t) * 4);
                float swell = .7f + .24f * Mathf.Sin(t * 1.9f);
                float bird = Chirp(t,2.4f,2300) + Chirp(t,2.71f,2640) + Chirp(t,9.2f,1950) + Chirp(t,13.45f,2510);
                samples[i] = (breeze*.27f + noise*.032f + bird*.011f) * swell * fade;
            }
            var clip = AudioClip.Create("Campus breeze",count,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static float Chirp(float time, float start, float frequency) {
            float t = time - start;
            if (t <= 0 || t >= .145f) return 0;
            float envelope = Mathf.Sin(Mathf.PI * t / .145f);
            return Mathf.Sin(2 * Mathf.PI * (frequency*t + 1500*t*t)) * envelope * envelope;
        }

        public static AudioClip CreateFootstep(int variation) {
            const float seconds = .105f;
            int count = (int)(SampleRate*seconds);
            var samples = new float[count];
            var random = new System.Random(712 + variation);
            float grain = 0;
            for (int i = 0; i < count; i++) {
                float t = i / (float)SampleRate;
                grain += (((float)random.NextDouble()*2-1)-grain)*.23f;
                float heel = Mathf.Exp(-t*61);
                float toe = Mathf.Exp(-Mathf.Abs(t-.047f)*96);
                float low = Mathf.Sin(2*Mathf.PI*(89+variation*6)*t);
                samples[i] = (grain*(heel*.20f+toe*.082f)+low*heel*.044f)*Mathf.Min(1,t*630);
            }
            var clip = AudioClip.Create("Footstep "+variation,count,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public static AudioClip CreateRustle() {
            const float seconds = .16f;
            int count = (int)(SampleRate*seconds);
            var samples = new float[count];
            var random = new System.Random(101);
            float previous = 0;
            for (int i = 0; i < count; i++) {
                float t = i/(float)SampleRate;
                float noise = (float)random.NextDouble()*2-1;
                float fold = Mathf.Sin(Mathf.PI*t/seconds) * (.45f+.55f*Mathf.Pow(Mathf.Sin(t*53),2));
                samples[i] = (noise-previous)*fold*.043f;
                previous = noise;
            }
            var clip = AudioClip.Create("Paper rustle",count,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
