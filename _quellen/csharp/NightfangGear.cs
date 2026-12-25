using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NightfangHelicopter
{
    public class ModEntry : IModApi
    {
        public const string Version = "1.4.1";

        public void InitMod(Mod _modInstance)
        {
            new Harmony("de.hewal.nightfanghelicopter").PatchAll(Assembly.GetExecutingAssembly());
            Log.Out("[NightfangHelicopter] Einziehfahrwerk und Flughilfe bereit.");
            Log.Out("[NightfangHelicopter] Version " + Version + " geladen.");
        }
    }

    [HarmonyPatch(typeof(EntityVehicle), "PostInit")]
    public static class Patch_EntityVehicle_PostInit
    {
        [HarmonyPostfix]
        public static void Postfix(EntityVehicle __instance)
        {
            if (__instance == null || __instance.EntityClass == null || __instance.EntityClass.entityClassName != "vehicleNightfang") return;
            Patch_Vehicle_CalcMods.Apply(__instance);
            if (__instance.gameObject.GetComponent<GearAnimator>() == null) __instance.gameObject.AddComponent<GearAnimator>().Vehicle = __instance;
            if (__instance.gameObject.GetComponent<FlightAssist>() == null) __instance.gameObject.AddComponent<FlightAssist>().Vehicle = __instance;
            if (__instance.gameObject.GetComponent<SearchLight>() == null) __instance.gameObject.AddComponent<SearchLight>().Vehicle = __instance;
        }
    }

    // Lager-Mods sichtbar: der erste zeigt die Behaelter (M/Storage, macht das Spiel selbst), der zweite zusaetzlich die Kisten (M/Storage2).
    [HarmonyPatch(typeof(Vehicle), "CalcMods")]
    public static class Patch_Vehicle_CalcMods
    {
        [HarmonyPostfix]
        public static void Postfix(Vehicle __instance) { Apply(__instance.entity); }

        public static void Apply(EntityVehicle v)
        {
            if (v == null || v.EntityClass == null || v.EntityClass.entityClassName != "vehicleNightfang") return;
            foreach (var t in v.GetComponentsInChildren<Transform>(true))
                if (t.name == "Storage2" && t.parent != null && t.parent.name == "M") { t.gameObject.SetActive(v.storageModCount >= 2); return; }
        }
    }

    // Flughilfe, nur in der Luft und nur beim Piloten:
    // 1. Die Flugrichtung folgt der Nase (Kurvenflug). 2. Zusatzschub bei gesenkter Nase bis zur Hoechstgeschwindigkeit.
    // 3. Geradeausflug (Taste X): Nase automatisch in Reiselage, Hoehe wird gehalten. Leertaste oder C beendet ihn.
    [HarmonyPatch(typeof(EntityVehicle), "PhysicsInputMove")]
    public static class Patch_EntityVehicle_PhysicsInputMove
    {
        const float TurnRate = 1.1f, Push = 12f, CruiseDeg = 25f, BackDeg = -10f;
        const float NoseComp = .6f, NoseHold = 1f;   // hoeher = Nase bleibt in Kurven ruhiger

        [HarmonyPostfix]
        public static void Postfix(EntityVehicle __instance)
        {
            if (__instance.EntityClass == null || __instance.EntityClass.entityClassName != "vehicleNightfang") return;
            var assist = __instance.GetComponent<FlightAssist>();
            var rb = __instance.vehicleRB; var input = __instance.movementInput;
            if (rb == null || rb.isKinematic || input == null || !__instance.hasDriver || !__instance.IsEngineRunning || __instance.GetWheelsOnGround() > 0)
            {
                if (assist != null) { assist.Stop(); assist.NoseFree = .4f; }
                return;
            }
            float dt = Time.fixedDeltaTime;
            Vector3 v = rb.velocity, nose = rb.rotation * Vector3.forward;
            float down = Mathf.Asin(Mathf.Clamp(-nose.y, -1f, 1f));
            Vector3 flat = new Vector3(v.x, 0, v.z), dir = new Vector3(nose.x, 0, nose.z);
            if (dir.sqrMagnitude > .05f)
            {
                dir.Normalize();
                float speed = flat.magnitude;
                if (speed > 3f && Vector3.Dot(flat, dir) > 0) flat = Vector3.RotateTowards(flat, dir * speed, TurnRate * dt, 0);
                if (down > 0) flat += dir * (Push * Mathf.Min(Mathf.Sin(down), .6f) * dt);
            }
            // 4. Nasenhalter: Schraeglage + Drehung wuerden die Nase in Kurven immer weiter kippen lassen.
            // Der groesste Teil wird ausgeglichen, ein leichtes Nicken bleibt. C und Leertaste haben immer Vorrang.
            Vector3 right = rb.rotation * Vector3.right, up = rb.rotation * Vector3.up;
            float yaw = Vector3.Dot(rb.angularVelocity, up);
            float comp = Mathf.Clamp(yaw * right.y / Mathf.Max(up.y, .3f), -1f, 1f) * NoseComp;
            if (assist != null && !assist.Active)
            {
                if (input.jump || input.down) { assist.NoseFree = .4f; assist.NoseRef = down; }
                else if (assist.NoseFree > 0) { assist.NoseFree -= dt; assist.NoseRef = down; }
                else if (Mathf.Abs(input.moveStrafe) < .1f && Mathf.Abs(yaw) < .1f && Mathf.Abs(right.y) < .05f) assist.NoseRef = down;
                else
                {
                    Vector3 w = Quaternion.Inverse(rb.rotation) * rb.angularVelocity;
                    w.x = Mathf.MoveTowards(w.x, Mathf.Clamp(comp + (assist.NoseRef - down) * NoseHold, -1f, 1f), 5f * dt);
                    rb.angularVelocity = rb.rotation * w;
                }
            }
            if (assist != null && assist.Active)
            {
                assist.NoseRef = down;
                if (input.jump || input.down) assist.Stop();
                else
                {
                    float fwd = input.moveForward;
                    float goal = (fwd > .1f ? CruiseDeg : fwd < -.1f ? BackDeg : 0f) * Mathf.Deg2Rad;
                    Vector3 w = Quaternion.Inverse(rb.rotation) * rb.angularVelocity;
                    w.x = Mathf.MoveTowards(w.x, Mathf.Clamp(comp + (goal - down) * 2.5f, -1f, 1f), 5f * dt);
                    rb.angularVelocity = rb.rotation * w;
                    float climb = Mathf.Clamp((assist.Height - __instance.position.y) * 1.2f, -3f, 3f);
                    v.y = Mathf.MoveTowards(v.y, climb, 12f * dt);
                    if (Mathf.Abs(fwd) < .1f) flat *= 1f - .6f * dt;
                }
            }
            rb.velocity = new Vector3(flat.x, v.y, flat.z);
        }
    }

    // In der Luft gehoert X dem Geradeausflug. Am Boden und vor Haendlertoren hupt X wie gewohnt.
    [HarmonyPatch(typeof(EntityVehicle), "UseHorn")]
    public static class Patch_EntityVehicle_UseHorn
    {
        [HarmonyPrefix]
        public static bool Prefix(EntityVehicle __instance)
        {
            var assist = __instance.GetComponent<FlightAssist>();
            return assist == null || !Input.GetKey(FlightAssist.Key) || !assist.KeyIsMine();
        }
    }

    public class FlightAssist : MonoBehaviour
    {
        public const KeyCode Key = KeyCode.X;
        public EntityVehicle Vehicle;
        public bool Active;
        public float Height, NoseRef, NoseFree;

        EntityPlayerLocal Pilot() { return Vehicle != null && Vehicle.hasDriver ? Vehicle.GetAttached(0) as EntityPlayerLocal : null; }
        public bool KeyIsMine() { return Active || (Vehicle != null && Vehicle.GetWheelsOnGround() == 0 && Vehicle.HornActivation == null); }
        public void Stop() { if (!Active) return; Active = false; Tell("ttNightfangLevelOff"); }
        void Tell(string key) { var p = Pilot(); if (p != null) GameManager.ShowTooltip(p, Localization.Get(key), true); }

        void Update()
        {
            if (!Input.GetKeyDown(Key)) return;
            var p = Pilot();
            if (p == null || p.PlayerUI == null || p.PlayerUI.windowManager.IsInputActive() || p.PlayerUI.windowManager.IsModalWindowOpen()) return;
            if (Active) { Stop(); return; }
            if (!KeyIsMine() || !Vehicle.IsEngineRunning) return;
            Height = Vehicle.position.y + Mathf.Clamp(Vehicle.vehicleRB.velocity.y * .5f, -2f, 2f);
            Active = true;
            Tell("ttNightfangLevelOn");
        }
    }

    // Scheinwerfer-Mod: ersetzt die schwachen Standardwerte des Spiels, sobald das Mod-Licht an ist (bei allen Mitspielern sichtbar).
    public class SearchLight : MonoBehaviour
    {
        public EntityVehicle Vehicle;
        static readonly RaycastHit[] Hits = new RaycastHit[32];
        Light main, ground;
        float height, goal, nextRay, nextFind;
        bool wasOn;

        bool Find()
        {
            main = ground = null;
            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                var p = l.transform.parent; if (p == null || p.parent == null || p.parent.name != "LightMod") continue;
                if (l.name == "Spot") main = l; else if (l.name == "Ground") ground = l;
            }
            return main != null && ground != null;
        }

        void Measure()
        {
            Vector3 o = transform.position + Vector3.up * .9f;
            int n = Physics.RaycastNonAlloc(o, Vector3.down, Hits, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var self = Vehicle.transform; var body = Vehicle.PhysicsTransform; float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider; if (c == null || c.transform.IsChildOf(self) || (body != null && c.transform.IsChildOf(body))) continue;
                if (Hits[i].distance < best) best = Hits[i].distance;
            }
            if (best < float.MaxValue) goal = Mathf.Max(0, best - .9f);      // ohne Treffer gilt die letzte Hoehe weiter
        }

        void LateUpdate()
        {
            if (Vehicle == null) return;
            if (main == null || ground == null)
            {
                if (Time.time < nextFind) return;
                nextFind = Time.time + 1f;
                if (!Find()) return;
            }
            if (!main.gameObject.activeInHierarchy) { wasOn = false; return; }
            if (Time.time >= nextRay || !wasOn) { nextRay = Time.time + .1f; Measure(); }
            height = wasOn ? Mathf.Lerp(height, goal, 1f - Mathf.Exp(-4f * Time.deltaTime)) : goal;
            wasOn = true;
            NightfangBeam.Apply(main, ground, height, main.transform.parent.rotation);
        }
    }

    // Rein optisch.
    public class GearAnimator : MonoBehaviour
    {
        public EntityVehicle Vehicle;
        static readonly string[] Names = { "GearNose", "GearLeft", "GearRight" };
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        readonly Transform[] gear = new Transform[3];
        readonly Vector3[] rest = new Vector3[3];
        float t, airTime, nextCheck;
        bool airborne, ready;

        bool Find()
        {
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < 3; i++) { gear[i] = null; foreach (var c in all) if (c.name == Names[i]) { gear[i] = c; break; } if (gear[i] == null) return false; rest[i] = gear[i].localPosition; }
            return true;
        }

        bool NearGround()
        {
            if (Vehicle.GetWheelsOnGround() > 0) return true;
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * .9f, Vector3.down, Hits, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var self = Vehicle.transform; var body = Vehicle.PhysicsTransform;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider; if (c == null) continue;
                if (!c.transform.IsChildOf(self) && (body == null || !c.transform.IsChildOf(body))) return true;
            }
            return false;
        }

        void Update()
        {
            if (Vehicle == null) return;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + .1f;
                if (!ready || gear[0] == null) { ready = Find(); t = 0; }
                if (!ready) { nextCheck = Time.time + 1f; return; }
                airTime = NearGround() ? 0 : airTime + .1f;
                airborne = airTime > .2f;
            }
            if (!ready || gear[0] == null) return;
            float goal = airborne ? 1 : 0;
            if (t == goal) return;
            t = Mathf.MoveTowards(t, goal, Time.deltaTime * 1.3f);
            float s = t * t * (3 - 2 * t);
            for (int i = 0; i < 3; i++)
            {
                if (i == 0) gear[i].localRotation = Quaternion.AngleAxis(82 * s, Vector3.right);
                else gear[i].localPosition = rest[i] + new Vector3(-.616f * Mathf.Sign(rest[i].x), .787f, 0) * (.84f * s); // gerade in den Rumpf, an den Lagern vorbei
                if (gear[i].gameObject.activeSelf != t < 1) gear[i].gameObject.SetActive(t < 1);
            }
        }
    }
}
