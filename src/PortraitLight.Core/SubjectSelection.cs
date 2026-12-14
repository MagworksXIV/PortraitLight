// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
namespace PortraitLight.Core;

public static class SubjectSelection
{
    // Keep an explicit subject when Brio selects a light/camera while editing the rig.
    // Resolve all selected actors, rather than assuming the first selected entity is an actor.
    // A sole actor is unambiguous; multiple unselected actors must be chosen by the user.
    public static T? Resolve<T>(IReadOnlyCollection<T> available, T? current, IEnumerable<T> selected) where T : class
    {
        if (current != null && available.Contains(current)) return current;
        foreach (var candidate in selected)
            if (available.Contains(candidate)) return candidate;
        return available.Count == 1 ? available.First() : null;
    }
}
