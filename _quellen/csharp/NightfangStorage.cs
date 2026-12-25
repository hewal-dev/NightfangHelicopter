using HarmonyLib;

namespace NightfangHelicopter
{
    // Das Spiel schliesst Lager- und Wartungsfenster, sobald der Spieler mehr als 5 m von der Fahrzeugmitte entfernt ist.
    // An der Nase laesst sich der Nightfang aber bis gut 6 m ansprechen. Nur fuer ihn gelten darum 7 m.
    [HarmonyPatch(typeof(EntityVehicle), "CheckUIInteraction")]
    public static class Patch_EntityVehicle_CheckUIInteraction
    {
        public const float Reach = 7f;

        [HarmonyPostfix]
        public static void Postfix(EntityVehicle __instance, ref bool __result)
        {
            if (__result || __instance.EntityClass == null || !Applies(__instance.EntityClass.entityClassName)) return;
            var player = GameManager.Instance.World.GetPrimaryPlayer();
            if (player) __result = InReach(__instance.GetDistanceSq(player));
        }

        public static bool Applies(string entityClassName) { return entityClassName == "vehicleNightfang"; }
        public static bool InReach(float distanceSq) { return distanceSq <= Reach * Reach; }
    }

    // Fehler im Spiel (V3.5 b16): Aendert das Raster eines Taschenlagers nach dem Schliessen noch seine Groesse, fragt die Anzeige
    // "hasslotlocks" ab, obwohl Bag schon leer ist, und stuerzt ab. Ohne Tasche gibt es keine gesperrten Plaetze: Antwort "False".
    [HarmonyPatch(typeof(XUiC_BagContainer), "GetBindingValueInternal")]
    public static class Patch_XUiC_BagContainer_GetBindingValueInternal
    {
        [HarmonyPrefix]
        public static bool Prefix(XUiC_BagContainer __instance, ref string _value, string _bindingName, ref bool __result)
        {
            if (_bindingName != "hasslotlocks" || __instance.Bag != null) return true;
            _value = false.ToString();
            __result = true;
            return false;
        }
    }
}
