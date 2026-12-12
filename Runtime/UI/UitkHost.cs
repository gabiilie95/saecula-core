using Ancient.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // THE HOST of every UI Toolkit screen (docs/plans/ui-toolkit-migration.md, 4.1-4.2): one UIDocument whose PanelSettings is made in code (no YAML asset), scaled from the 1280 x 720 layout like the
    // IMGUI HUD (FitScale) times the player's UI factor (UiScale), three layers (chrome: the always-on HUD and menus; windows: the stack, UitkWindows; overlay: tooltip, drag ghost, toasts), the people's
    // theme (UitkTheme), the hit-test bridge for the map (Over, used by RtsHud.IsOverHud) and a pad driver (NavigationMove / Submit / Cancel from PadInput while a window or menu is up).
    // Made on first use by `Ensure(faction)`: the match's HUD calls it once the master switch is on; the menus call it too (no match needed). Nothing here knows a screen.
    public sealed class UitkHost : MonoBehaviour
    {
        public static UitkHost Instance { get; private set; }
        public PanelSettings Settings { get; private set; }
        public UIDocument Doc { get; private set; }
        public VisualElement Root { get; private set; }
        public VisualElement Chrome { get; private set; }
        public VisualElement Windows { get; private set; }
        public VisualElement Overlay { get; private set; }
        public FactionId Faction { get; private set; }
        public bool ThemeFound, EventSystemMade;

        // Screens that want the pad to move through them even with no window open (a menu) raise this while up.
        public static int PadWanted;
        // A UI Toolkit modal (the pause menu) is up. The IMGUI HUD and its world markers are drawn AFTER every UI Toolkit panel, so they would show on top of it: they skip their painting while this is true
        // (the dimmed game behind the menu is then the world alone). Goes when the markers and labels are UI Toolkit elements themselves (docs/plans/ui-toolkit-migration.md).
        public static bool ModalUp;
        // A picture or test run that has no real pointer says where it is (screen pixels, y from the top, as ScreenToPanel takes it): the tooltip is placed from this, by the same code as for the real pointer.
        public static Vector2? PointerScreenOverride;
        internal Label TipLabel => tip;

        Label tip; string tipText = "";
        float lastScale = -1f;
        bool padBusySet;

        // ------------------------------------------------------------------ making it

        public static UitkHost Ensure(FactionId faction)
        {
            if (Instance == null)
            {
                var go = new GameObject("UitkHost");
                DontDestroyOnLoad(go);
                go.AddComponent<UitkHost>().Build(faction);
            }
            else if (Instance.Faction != faction) Instance.SetFaction(faction);
            return Instance;
        }

        public static void Teardown()
        {
            if (Instance == null) return;
            UitkWindows.Clear();
            UitkTheme.Forget();
            if (Instance.Settings != null) Destroy(Instance.Settings);
            Destroy(Instance.gameObject);
            Instance = null;
        }

        // Counts the hosts made. A screen that keeps its elements in a field (the minimap, the gear window, the pause menu) lives in ONE host's tree: when a test tears the host down and a new one is made, the old elements
        // are gone with it, so a screen compares this with the number it was built under and builds again (otherwise its `built` flag stays true over a destroyed tree and every lookup in the new tree fails).
        public static int Generation { get; private set; }

        void Build(FactionId faction)
        {
            Instance = this;
            Generation++;
            Faction = faction;
            Settings = ScriptableObject.CreateInstance<PanelSettings>();
            Settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            Settings.referenceResolution = new Vector2Int(1280, 720);
            Settings.screenMatchMode = PanelScreenMatchMode.Expand;          // (Expand = the smaller of the two ratios, exactly the IMGUI HUD's own fit, UiScale.Fit: the helpers that say where the UI Toolkit map and its row stand (RtsHud.OverviewMapRect, IsOverHud) are in those units. Shrink is the LARGER ratio (a 640x480 screen got a 960x720 panel instead of 1280x960) and MatchWidthOrHeight 0.5 blended the two)
            Settings.sortingOrder = 50;                                      // (under the spike's 100, over the IMGUI HUD)
            Settings.scale = Application.isBatchMode ? 1f : UitkHooks.Scale();
            var theme = Resources.Load<ThemeStyleSheet>("Uitk/ancient-runtime-theme");          // (a runtime panel needs a theme style sheet; spike finding)
            ThemeFound = theme != null;
            if (theme != null) Settings.themeStyleSheet = theme;

            Doc = gameObject.AddComponent<UIDocument>();
            Doc.panelSettings = Settings;
            Root = Doc.rootVisualElement;
            Root.name = "ae.root";
            Root.pickingMode = PickingMode.Ignore;
            El.Fill(Root);

            // Pointer and navigation events reach a runtime panel through the EventSystem + StandaloneInputModule (the legacy Input Manager). Looked up by type name: the static compile check does not
            // reference UnityEngine.UI.dll, the project does (com.unity.ugui).
            var esType = System.Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");
            var inType = System.Type.GetType(UitkHooks.InputModuleType);
            if (esType != null && inType != null && FindAnyObjectByType(esType) == null)
            {
                var es = new GameObject("UitkEventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent(esType); es.AddComponent(inType);
                EventSystemMade = true;
            }

            Chrome = Layer("ae.chrome"); Windows = Layer("ae.windows"); Overlay = Layer("ae.overlay");
            tip = El.Text("ae.tip", "", "ae-tip"); tip.style.position = Position.Absolute; tip.style.display = DisplayStyle.None;
            Overlay.Add(tip);
            UitkTheme.Apply(Root, faction);
            Root.RegisterCallback<NavigationCancelEvent>(e => { if (UitkWindows.CloseTop()) e.StopPropagation(); });          // (the module's B / Esc cancel closes the top window)
        }

        // The window changed monitor: the event system's input module goes off and on, so the panel's pointer route starts afresh from the engine's new numbers (the panel and its windows are kept).
        public void RestartPointerRoute()
        {
            var esType = System.Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");
            var inType = System.Type.GetType(UitkHooks.InputModuleType);
            if (esType == null || inType == null) return;
            var es = FindAnyObjectByType(esType) as Behaviour;
            if (es == null) return;
            var mod = es.GetComponent(inType) as Behaviour;
            if (mod != null) { mod.enabled = false; mod.enabled = true; }
            es.enabled = false; es.enabled = true;
            Debug.Log("WINMOVE: the panel's pointer route was restarted");
        }

        VisualElement Layer(string name)
        {
            var l = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            El.Fill(l);
            Root.Add(l);
            return l;
        }

        void SetFaction(FactionId f) { Faction = f; UitkTheme.Apply(Root, f); }

        // ------------------------------------------------------------------ the hit-test bridge (RtsHud.IsOverHud / IsOverWindow call it)

        // Is a UI Toolkit element that takes the pointer under this screen point (Unity screen pixels, y up)?
        public static bool Over(Vector2 screen) => Instance != null && Instance.PickName(screen) != null;

        public string PickName(Vector2 screen)
        {
            if (Doc == null || Root == null || Root.panel == null) return null;
            var p = RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(screen.x, Screen.height - screen.y));
            var e = Root.panel.Pick(p);
            if (e == null || e == Root) return null;
            return string.IsNullOrEmpty(e.name) ? "(unnamed)" : e.name;
        }

        // ------------------------------------------------------------------ tooltip

        public static void ShowTip(string text) { if (Instance != null) Instance.tipText = text ?? ""; }
        public static void HideTip() { if (Instance != null) Instance.tipText = ""; }
        public static string TipText => Instance != null ? Instance.tipText : "";          // (what is shown now: whoever set a tip hides only its own)

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (Root == null) return;
            UitkPointerBridge.Tick(this);                                   // (a panel that stopped hearing the pointer is fed it: the second-monitor safety net)
            UitkDisplaySync.Sync(Settings);                                 // (the pointer's display is the panel's display: a window on the second monitor still clicks)
            float user = Application.isBatchMode ? 1f : UitkHooks.Scale();
            if (!Mathf.Approximately(user, lastScale)) { lastScale = user; Settings.scale = user; }
            // The chrome layer (HUD, front menu, skirmish page) is hidden only while a cinematic plays, worked out afresh each frame: a cinematic that is torn down without its end call can never leave the menus hidden.
            if (Chrome != null) { var want = UitkHooks.HideChrome != null && UitkHooks.HideChrome() ? DisplayStyle.None : DisplayStyle.Flex; if (Chrome.style.display != want) Chrome.style.display = want; }

            // tooltip beside the pointer
            if (string.IsNullOrEmpty(tipText)) { if (tip.style.display != DisplayStyle.None) tip.style.display = DisplayStyle.None; }
            else
            {
                if (tip.text != tipText)
                {
                    tip.text = tipText;
                    // a wrapping label in an absolutely placed box is measured at its natural width and then squeezed by max-width, so its box lacks the wrapped lines: a long or multi-line text gets a definite width
                    tip.style.width = tipText.Length > 36 || tipText.IndexOf('\n') >= 0 ? 300f : new StyleLength(StyleKeyword.Auto);
                }
                var p = RuntimePanelUtils.ScreenToPanel(Root.panel, PointerScreenOverride ?? new Vector2(UitkHooks.MouseNow().x, Screen.height - UitkHooks.MouseNow().y));
                float x = p.x + 16f, y = p.y + 18f;
                var pb = Root.worldBound;
                float limit = pb.yMax;
                float floor = UitkHooks.TipFloor != null ? UitkHooks.TipFloor(Root.panel) : float.NaN;          // (Ancient Empires: the old dock's top edge in the panel's units, in the RTS view)
                if (!float.IsNaN(floor)) limit = Mathf.Min(limit, floor - 10f);
                // Anchored by its edge, not by a measured height (a height read before layout is 0): in the lower half the box hangs ABOVE the pointer with its bottom edge fixed (never lower than the dock's
                // top), in the upper half it hangs below the pointer. The layout then places it, whatever its height.
                bool lower = p.y > (pb.y + limit) * 0.5f;
                if (lower)
                {
                    float bottomEdge = Mathf.Min(limit, p.y - 10f);
                    tip.style.top = StyleKeyword.Auto;
                    tip.style.bottom = pb.yMax - bottomEdge;
                }
                else { tip.style.bottom = StyleKeyword.Auto; tip.style.top = y; }
                float tw = Mathf.Max(tip.worldBound.width, tip.resolvedStyle.width > 0f ? tip.resolvedStyle.width : 0f);
                if (tw > 0f && x + tw > pb.xMax) x = Mathf.Max(0f, p.x - tw - 8f);
                tip.style.left = x;
                tip.style.display = DisplayStyle.Flex;
            }

            UitkWindows.Tick();
            DrivePad();
        }

        // The pad moves through an open window or menu with NavigationMove, A presses (Submit), B backs out (Cancel; a window closes). While it does the game's own pad actions wait (GameInput.PadBusy),
        // as for the IMGUI buttons. The mouse takes the pad's place the moment it is touched (PadInput.Active goes false).
        void DrivePad()
        {
            bool want = UitkHooks.Pad() && UnityEngine.Cursor.lockState != CursorLockMode.Locked && (UitkWindows.OpenCount > 0 || PadWanted > 0);
            if (want != padBusySet) { padBusySet = want; UitkHooks.PadBusy?.Invoke(want); }
            if (!want) return;
            var fc = Root.panel.focusController;
            var focus = fc.focusedElement as VisualElement;
            if (focus == null || focus.panel == null) { focus = FirstFocusable(); if (focus == null) return; focus.Focus(); }
            int pad = UitkHooks.PadDir();
            if (pad == 1) Send(focus, NavigationMoveEvent.Direction.Up);
            else if (pad == 2) Send(focus, NavigationMoveEvent.Direction.Down);
            else if (pad == 3) Send(focus, NavigationMoveEvent.Direction.Left);
            else if (pad == 4) Send(focus, NavigationMoveEvent.Direction.Right);
            // A (Submit) and B (Cancel) are NOT sent here: the StandaloneInputModule already sends them from joystick buttons 0 and 1, and a second send pressed twice. The module's Cancel reaches the focused
            // element; a window closes on it through UitkWindows (the host's Cancel callback below).
        }

        static void Send(VisualElement focus, NavigationMoveEvent.Direction d) { using (var e = NavigationMoveEvent.GetPooled(d)) { e.target = focus; focus.SendEvent(e); } }

        VisualElement FirstFocusable()
        {
            VisualElement found = null;
            Root.Query<VisualElement>().Where(v => v.focusable && v.resolvedStyle.display != DisplayStyle.None && v.enabledInHierarchy).ForEach(v => { if (found == null) found = v; });
            return found;
        }

        void OnDestroy() { if (Instance == this) Instance = null; if (padBusySet) UitkHooks.PadBusy?.Invoke(false); }
    }
}
