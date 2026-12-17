using UnityEngine;
using System.Collections.Generic;

// ===================================================================
// LanternFlicker - Gmo
// Put this on any object in MainScene (e.g. the PropScatter object).
// Finds every light named "LanternLight" that PropScatter created.
// Each lantern rolls a type once:
//   Dead   - light is off
//   Dying  - flickers, and sometimes sputters out for a split second
//   Normal - gentle candle flicker
// Uses Perlin noise (smooth randomness) so it drifts instead of strobing.
// ===================================================================
public class LanternFlicker : MonoBehaviour
{
    [Header("Flicker")]
    public float amount = 0.225f;         // brightness swings +/- 22.5%
    public float speed = 1.5f;            // how fast it wobbles

    [Header("Broken Lanterns")]
    [Range(0f, 1f)] public float deadChance = 0.25f;    // 25% are fully off
    [Range(0f, 1f)] public float dyingChance = 0.15f;   // 15% sputter out now and then
    public float sputterSpeed = 3f;                     // how often dying ones check for a sputter
    [Range(0f, 1f)] public float sputterAmount = 0.2f;  // higher = sputters more often

    enum Kind { Normal, Dying, Dead }

    List<Light> lights = new List<Light>();
    List<float> baseIntensity = new List<float>();
    List<float> seeds = new List<float>();
    List<Kind> kinds = new List<Kind>();
    bool found = false;

    void Update()
    {
        // PropScatter builds the lanterns in its own Start(), so look for them
        // on the first frame they exist instead of in our Start()
        if (!found)
        {
            findLights();
            return;
        }

        for (int i = 0; i < lights.Count; i++)
        {
            if (lights[i] == null || kinds[i] == Kind.Dead) continue;

            // normal candle flicker: noise 0..1 -> (1 - amount) .. (1 + amount)
            float n = Mathf.PerlinNoise(seeds[i], Time.time * speed);
            float scale = 1f - amount + n * amount * 2f;

            // dying lanterns: a second, faster noise; when it dips low, the flame nearly goes out
            if (kinds[i] == Kind.Dying)
            {
                float s = Mathf.PerlinNoise(seeds[i] + 50f, Time.time * sputterSpeed);
                if (s < sputterAmount) scale = 0.05f;
            }

            lights[i].intensity = baseIntensity[i] * scale;
        }
    }

    void findLights()
    {
        foreach (Light l in FindObjectsByType<Light>())   // all lights in the scene
        {
            if (l.gameObject.name != "LanternLight") continue;

            // roll once to pick this lantern's type
            float roll = Random.value;
            Kind k = Kind.Normal;
            if (roll < deadChance) k = Kind.Dead;
            else if (roll < deadChance + dyingChance) k = Kind.Dying;

            if (k == Kind.Dead) l.enabled = false;     // switch the light off

            lights.Add(l);
            baseIntensity.Add(l.intensity);            // remember its normal brightness
            seeds.Add(Random.Range(0f, 100f));         // its own flicker pattern
            kinds.Add(k);
        }
        if (lights.Count > 0) found = true;            // keep looking until the lanterns exist
    }
}