using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The single source of truth for where the philosophers are and what each one talks about
/// (backlog M1). The map (M2), the notebook (M3) and the walk system all read this one asset,
/// so moving a philosopher or adding an example only ever happens here.
///
/// Create one with Assets > Create > MIHLab > Location Registry (one per game is enough) and
/// fill it in the Inspector. The roster it mirrors is the "Roster (task P1)" table in
/// CLAUDE_BACKLOG.md; the target distances are in Docs/layout-plan.md.
///
/// Fields that must match other components:
///   Philosopher.id          = PhilosopherWalker "Philosopher Id" (or the GameObject name if
///                             that is blank). It is also the name used in <<handoff ID>> and
///                             the value stored in $came_from.
///   Philosopher.sceneObject = GameObject name in the scene. When set, LiveWorldPosition()
///                             reads the real position at run time, so the stored position
///                             only has to be roughly right (it is used for the static map).
///   Philosopher.metVariable = Yarn variable set to true the first time the player talks to
///                             them (e.g. $met_descartes). The map greys a pin until it is true.
///   Philosopher.startNode   = the PhilosopherNPC's Start Node (e.g. Talk_Descartes).
///
/// Sample asset definition (what the Inspector should hold; positions are placeholders until
/// Jim places the figures in task P3):
///
///   Areas
///     id: Hub            displayName: Plane tree       region: (none)                               lead: Socrates   centre: (0, 0, 0)
///     id: Epistemology   displayName: Epistemology     region: Metaphysics and Epistemology         lead: Descartes  centre: (60, 0, 20)
///     id: PhilosophyOfMind displayName: Philosophy of Mind region: Metaphysics and Epistemology    lead: Elisabeth  centre: (110, 0, 35)
///
///   Philosophers
///     id: Socrates   displayName: Socrates               area: Hub              position: (0, 0, 2)
///                    startNode: Talk_Socrates   metVariable: $met_socrates
///                    examples: "The examined life", "Would you plug into the experience machine?"
///     id: Descartes  displayName: René Descartes         area: Epistemology     position: (60, 0, 20)
///                    startNode: Talk_Descartes  metVariable: $met_descartes
///                    examples: "The evil demon", "Dreaming argument", "Deepfakes as a modern demon"
///                    questions: "Can you be certain you are not in a simulation right now?"
///     id: Elisabeth  displayName: Elisabeth of Bohemia   area: PhilosophyOfMind position: (110, 0, 35)
///                    startNode: Talk_Elisabeth  metVariable: $met_elisabeth
///                    examples: "How can an immaterial mind move a body?"
///
///   Handoffs
///     edge: E1   from: Descartes   to: Elisabeth   question: "How can an immaterial mind move a body?"
///                node: Handoff_Descartes_Elisabeth
/// </summary>
[CreateAssetMenu(menuName = "MIHLab/Location Registry", fileName = "LocationRegistry")]
public class LocationRegistry : ScriptableObject
{
    [Serializable]
    public class Area
    {
        [Tooltip("Short id with no spaces, e.g. Epistemology. Philosophers point at this.")]
        public string id;
        [Tooltip("Label shown on the map.")]
        public string displayName;
        [Tooltip("PhilPapers top-level region, e.g. Metaphysics and Epistemology. Blank for the hub.")]
        public string region;
        [Tooltip("Id of the area's lead philosopher (where Socrates' Gate_ node sends the player).")]
        public string leadId;
        [Tooltip("World position of the area's centre (used for the area label on the map).")]
        public Vector3 centre;
    }

    [Serializable]
    public class Philosopher
    {
        [Tooltip("Must match the PhilosopherWalker Id / <<handoff>> name, e.g. Descartes.")]
        public string id;
        [Tooltip("Name shown on the pin and in the notebook.")]
        public string displayName;
        [Tooltip("Id of the Area this philosopher stands in.")]
        public string areaId;
        [Tooltip("Where they stand (world space). Used for the static map; see sceneObject.")]
        public Vector3 position;
        [Tooltip("Optional GameObject name; if found at run time its position is used instead.")]
        public string sceneObject;
        [Tooltip("The PhilosopherNPC's Start Node, e.g. Talk_Descartes.")]
        public string startNode;
        [Tooltip("Yarn bool set when the player first talks to them, e.g. $met_descartes.")]
        public string metVariable;
        [Tooltip("Examples and thought experiments this philosopher discusses (notebook entries).")]
        public List<string> examples = new List<string>();
        [Tooltip("Questions the conversation leaves the student with (notebook entries).")]
        public List<string> questions = new List<string>();
    }

    [Serializable]
    public class Handoff
    {
        [Tooltip("Roster edge id, e.g. E1. Blank for within-area handoffs.")]
        public string edge;
        public string fromId;
        public string toId;
        [Tooltip("The shared question that links the two.")]
        public string question;
        [Tooltip("Yarn node that offers the handoff, e.g. Handoff_Descartes_Elisabeth.")]
        public string node;
    }

    public List<Area> areas = new List<Area>();
    public List<Philosopher> philosophers = new List<Philosopher>();
    public List<Handoff> handoffs = new List<Handoff>();

    public Philosopher FindPhilosopher(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Philosopher p in philosophers)
            if (string.Equals(p.id, id, StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    }

    public Area FindArea(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Area a in areas)
            if (string.Equals(a.id, id, StringComparison.OrdinalIgnoreCase)) return a;
        return null;
    }

    public IEnumerable<Philosopher> PhilosophersIn(string areaId)
    {
        foreach (Philosopher p in philosophers)
            if (string.Equals(p.areaId, areaId, StringComparison.OrdinalIgnoreCase)) yield return p;
    }

    /// <summary>Handoffs that start at this philosopher (the choices they can offer).</summary>
    public IEnumerable<Handoff> HandoffsFrom(string philosopherId)
    {
        foreach (Handoff h in handoffs)
            if (string.Equals(h.fromId, philosopherId, StringComparison.OrdinalIgnoreCase)) yield return h;
    }

    /// <summary>
    /// The philosopher's current position: the scene object's if it can be found (they may be
    /// walking), otherwise the stored one. GameObject.Find is slow, so callers such as the map
    /// should call this when the map opens, not every frame.
    /// </summary>
    public Vector3 LiveWorldPosition(Philosopher p)
    {
        if (p == null) return Vector3.zero;
        if (!string.IsNullOrEmpty(p.sceneObject))
        {
            GameObject go = GameObject.Find(p.sceneObject);
            if (go != null) return go.transform.position;
        }
        return p.position;
    }

#if UNITY_EDITOR
    // Catches typos in the Inspector: duplicate ids, philosophers in unknown areas,
    // handoffs or leads that name nobody.
    private void OnValidate()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Philosopher p in philosophers)
        {
            if (string.IsNullOrEmpty(p.id)) continue;
            if (!seen.Add(p.id))
                Debug.LogWarning($"[LocationRegistry] Philosopher id '{p.id}' is listed twice.", this);
            if (!string.IsNullOrEmpty(p.areaId) && FindArea(p.areaId) == null)
                Debug.LogWarning($"[LocationRegistry] {p.id}: no area with id '{p.areaId}'.", this);
        }
        foreach (Area a in areas)
            if (!string.IsNullOrEmpty(a.leadId) && FindPhilosopher(a.leadId) == null)
                Debug.LogWarning($"[LocationRegistry] Area {a.id}: lead '{a.leadId}' is not in the philosopher list.", this);
        foreach (Handoff h in handoffs)
        {
            if (!string.IsNullOrEmpty(h.fromId) && FindPhilosopher(h.fromId) == null)
                Debug.LogWarning($"[LocationRegistry] Handoff {h.edge}: no philosopher '{h.fromId}'.", this);
            if (!string.IsNullOrEmpty(h.toId) && FindPhilosopher(h.toId) == null)
                Debug.LogWarning($"[LocationRegistry] Handoff {h.edge}: no philosopher '{h.toId}'.", this);
        }
    }
#endif
}
