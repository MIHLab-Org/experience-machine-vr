using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>
/// The carryable map (backlog M2). A static top-down picture of the world with one pin per
/// philosopher in the LocationRegistry, a "you are here" marker, and pins greyed out until the
/// player has met that philosopher (the registry's metVariable is true in Yarn).
///
/// Opens and closes with M (keyboard), an optional on-screen button (phones), or by calling
/// Toggle() from anything else, e.g. a wrist-menu button in VR (UnityEvent -> MapUI.Toggle).
/// The map reads positions when it opens, then only moves the "you are here" marker while open.
///
/// Clicking or tapping a pin raises PinClicked (and the onPinClicked UnityEvent); the notebook
/// panel (M3) listens to that.
///
/// Setup steps: Docs/how-to-add-map.md.
/// </summary>
public class MapUI : MonoBehaviour
{
    [Header("Data")]
    [Tooltip("The LocationRegistry asset (Assets > Create > MIHLab > Location Registry).")]
    public LocationRegistry registry;
    [Tooltip("Reads $met_ variables. Found automatically if left empty.")]
    public DialogueRunner dialogueRunner;

    [Header("Panel")]
    [Tooltip("Root object shown/hidden by the toggle (the whole map panel).")]
    public GameObject mapPanel;
    [Tooltip("RectTransform of the map image. Pins and the marker are placed inside it.")]
    public RectTransform mapImage;
    [Tooltip("Start with the map open.")]
    public bool startOpen = false;

    [Header("World area the image covers (top-down: X across, Z up)")]
    [Tooltip("World X/Z of the image's bottom-left corner.")]
    public Vector2 worldMin = new Vector2(-50f, -50f);
    [Tooltip("World X/Z of the image's top-right corner.")]
    public Vector2 worldMax = new Vector2(150f, 150f);

    [Header("Pins")]
    [Tooltip("Pin template: a RectTransform with an Image, optionally a Button and a TMP_Text child for the name. Kept disabled; copies are made from it.")]
    public RectTransform pinPrefab;
    [Tooltip("Optional area label template (a TMP_Text). One copy per registry area, at its centre.")]
    public TMP_Text areaLabelPrefab;
    public Color metColor = Color.white;
    public Color unmetColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
    [Tooltip("Show the philosopher's name on pins the player has not met yet.")]
    public bool showUnmetNames = false;

    [Header("You are here")]
    [Tooltip("Marker RectTransform, a child of the map image. Rotates with the player's heading.")]
    public RectTransform youAreHere;
    [Tooltip("The player (XR Origin camera or player body). Falls back to Camera.main.")]
    public Transform player;

    [Header("Input")]
    public Key toggleKey = Key.M;
    [Tooltip("Optional on-screen button for touch screens; it calls Toggle().")]
    public Button mobileToggleButton;

    [Serializable] public class PinEvent : UnityEngine.Events.UnityEvent<string> { }
    [Tooltip("Raised with the philosopher id when a pin is clicked (for the notebook, M3).")]
    public PinEvent onPinClicked = new PinEvent();

    /// <summary>Raised when a pin is clicked, with the registry entry.</summary>
    public event Action<LocationRegistry.Philosopher> PinClicked;
    /// <summary>Raised with true when the map opens and false when it closes.</summary>
    public event Action<bool> OpenChanged;

    public bool IsOpen => mapPanel != null && mapPanel.activeSelf;

    private class Pin
    {
        public LocationRegistry.Philosopher data;
        public RectTransform rect;
        public Graphic[] graphics;
        public TMP_Text label;
    }

    private readonly List<Pin> pins = new List<Pin>();
    private bool built;

    private void Awake()
    {
        if (dialogueRunner == null) dialogueRunner = FindAnyObjectByType<DialogueRunner>();
        if (mobileToggleButton != null) mobileToggleButton.onClick.AddListener(Toggle);
        if (pinPrefab != null) pinPrefab.gameObject.SetActive(false);
        if (areaLabelPrefab != null) areaLabelPrefab.gameObject.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(false);
        if (startOpen) SetOpen(true);
    }

    private void OnDestroy()
    {
        if (mobileToggleButton != null) mobileToggleButton.onClick.RemoveListener(Toggle);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame) Toggle();
        if (IsOpen) UpdateYouAreHere();
    }

    public void Toggle() => SetOpen(!IsOpen);
    public void Open() => SetOpen(true);
    public void Close() => SetOpen(false);

    public void SetOpen(bool open)
    {
        if (mapPanel == null)
        {
            Debug.LogWarning("[MapUI] No Map Panel assigned.", this);
            return;
        }
        if (open == IsOpen) return;
        mapPanel.SetActive(open);
        if (open) Refresh();
        OpenChanged?.Invoke(open);
    }

    /// <summary>Re-reads positions and met flags. Called each time the map opens.</summary>
    public void Refresh()
    {
        if (registry == null || mapImage == null || pinPrefab == null)
        {
            Debug.LogWarning("[MapUI] Registry, Map Image and Pin Prefab must all be assigned.", this);
            return;
        }
        if (!built) Build();

        foreach (Pin pin in pins)
        {
            pin.rect.anchoredPosition = WorldToMap(registry.LiveWorldPosition(pin.data));
            bool met = HasMet(pin.data);
            foreach (Graphic g in pin.graphics)
                if (g != pin.label) g.color = met ? metColor : unmetColor;
            if (pin.label != null)
                pin.label.text = met || showUnmetNames ? Name(pin.data) : "?";
        }
        UpdateYouAreHere();
    }

    private void Build()
    {
        built = true;
        Transform parent = mapImage;

        if (areaLabelPrefab != null)
        {
            foreach (LocationRegistry.Area area in registry.areas)
            {
                TMP_Text label = Instantiate(areaLabelPrefab, parent);
                label.gameObject.SetActive(true);
                label.name = "Area_" + area.id;
                label.text = string.IsNullOrEmpty(area.displayName) ? area.id : area.displayName;
                label.rectTransform.anchoredPosition = WorldToMap(area.centre);
            }
        }

        foreach (LocationRegistry.Philosopher p in registry.philosophers)
        {
            if (string.IsNullOrEmpty(p.id)) continue;
            RectTransform rect = Instantiate(pinPrefab, parent);
            rect.gameObject.SetActive(true);
            rect.name = "Pin_" + p.id;

            var pin = new Pin
            {
                data = p,
                rect = rect,
                graphics = rect.GetComponentsInChildren<Graphic>(true),
                label = rect.GetComponentInChildren<TMP_Text>(true),
            };
            pins.Add(pin);

            Button button = rect.GetComponent<Button>();
            if (button != null)
            {
                LocationRegistry.Philosopher captured = p;
                button.onClick.AddListener(() => OnPin(captured));
            }

            if (string.IsNullOrEmpty(p.metVariable))
                Debug.LogWarning($"[MapUI] {p.id} has no Met Variable in the registry, so its pin stays grey.", this);
        }

        // Keep the marker drawn above the pins.
        if (youAreHere != null && youAreHere.parent == parent) youAreHere.SetAsLastSibling();
    }

    private void OnPin(LocationRegistry.Philosopher p)
    {
        PinClicked?.Invoke(p);
        onPinClicked.Invoke(p.id);
    }

    private void UpdateYouAreHere()
    {
        if (youAreHere == null || mapImage == null) return;
        Transform t = player;
        if (t == null && Camera.main != null) t = Camera.main.transform;
        if (t == null)
        {
            youAreHere.gameObject.SetActive(false);
            return;
        }
        youAreHere.gameObject.SetActive(true);
        youAreHere.anchoredPosition = WorldToMap(t.position);
        // North (+Z) is up on the map, so a heading of yaw degrees turns the marker clockwise.
        youAreHere.localRotation = Quaternion.Euler(0f, 0f, -t.eulerAngles.y);
    }

    /// <summary>
    /// World position to a position inside mapImage (anchoredPosition for a child whose
    /// anchors are at the image's centre, the default for a new UI element).
    /// </summary>
    public Vector2 WorldToMap(Vector3 world)
    {
        Rect r = mapImage.rect;
        float u = Mathf.InverseLerp(worldMin.x, worldMax.x, world.x);
        float v = Mathf.InverseLerp(worldMin.y, worldMax.y, world.z);
        return new Vector2((u - 0.5f) * r.width, (v - 0.5f) * r.height);
    }

    /// <summary>True when the philosopher's $met_ variable is true in Yarn.</summary>
    public bool HasMet(LocationRegistry.Philosopher p)
    {
        if (p == null || string.IsNullOrEmpty(p.metVariable)) return false;
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null) return false;
        string varName = p.metVariable.StartsWith("$") ? p.metVariable : "$" + p.metVariable;
        return dialogueRunner.VariableStorage.TryGetValue<bool>(varName, out bool met) && met;
    }

    private static string Name(LocationRegistry.Philosopher p) =>
        string.IsNullOrEmpty(p.displayName) ? p.id : p.displayName;
}
