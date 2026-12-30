using UnityEngine;

[assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Unity", "UAL0010", Scope = "namespaceanddescendants", Target = "~N:TrailsFX")]
[assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Unity", "UAL0013", Scope = "namespaceanddescendants", Target = "~N:TrailsFX")]

namespace TrailsFX {

    public static class Misc {

        public static T FindObjectOfType<T>(bool includeInactive = false) where T : Object {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
#else
            return Object.FindObjectOfType<T>(includeInactive);
#endif
        }

        public static T[] FindObjectsOfType<T>(bool includeInactive = false) where T : Object {
#if UNITY_6000_5_OR_NEWER
            return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
#elif UNITY_2023_1_OR_NEWER
#pragma warning disable 618
            return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#pragma warning restore 618
#else
            return Object.FindObjectsOfType<T>(includeInactive);
#endif
        }
    }

}
