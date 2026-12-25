using UnityEngine;

namespace NightfangHelicopter
{
    // Reine Rechnung fuer den Scheinwerfer-Mod (ohne Spielklassen, damit der Lichttest in Unity denselben Code nutzt).
    // Das Spiel rechnet linear: wirksame Helligkeit = Intensitaet hoch 2,2.
    public static class NightfangBeam
    {
        public const float GroundLight = .85f;   // gewuenschte Helligkeit am Boden im Flug
        static float Att(float d, float range) { float q = d / range; return 1f / (1f + 25f * q * q); }
        static float Raw(float eff) { return Mathf.Pow(eff, 1f / 2.2f); }

        // h = Hoehe ueber Grund, body = Lage des Hubschraubers
        public static void Apply(Light main, Light ground, float h, Quaternion body)
        {
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2f, 9f, h));     // 0 = steht, 1 = fliegt
            Vector3 f = body * Vector3.forward; f.y = 0;
            Quaternion level = f.sqrMagnitude > .01f ? Quaternion.LookRotation(f) : body;

            // Fernlicht: am Boden geradeaus, im Flug auf den Boden voraus gerichtet und gegen Neigen beruhigt
            float aim = Mathf.Atan2(h, 60f + h * .5f) * Mathf.Rad2Deg;
            main.transform.rotation = Quaternion.Slerp(body * Quaternion.Euler(5f, 0, 0), level * Quaternion.Euler(Mathf.Max(aim, 5f), 0, 0), k);
            main.spotAngle = 88f; main.range = Mathf.Lerp(170f, 210f, k); main.intensity = Raw(h < 9f ? Mathf.Lerp(2.6f, 1.5f, k) : Mathf.Lerp(1.5f, 4.5f, Mathf.InverseLerp(9f, 50f, h)));

            // Bodenstrahler: am Boden breites Nahlicht, im Flug schraeg nach unten, wird mit der Hoehe staerker
            float pitch = Mathf.Lerp(24f, 58f, k), d = Mathf.Max(h, 2f) / Mathf.Sin(58f * Mathf.Deg2Rad), range = Mathf.Clamp(d * 2.2f, 60f, 220f);
            float need = GroundLight / (Att(Mathf.Min(d, 100f), range) * .85f);
            ground.transform.rotation = Quaternion.Slerp(body * Quaternion.Euler(24f, 0, 0), level * Quaternion.Euler(pitch, 0, 0), k);
            ground.spotAngle = Mathf.Lerp(110f, 92f, k); ground.range = range; ground.intensity = Raw(Mathf.Lerp(1.3f, need, k));
        }
    }
}
