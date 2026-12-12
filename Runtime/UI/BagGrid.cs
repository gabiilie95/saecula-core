using System;
using System.Collections.Generic;
using Ancient.Data;
using Ancient.Items;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The bag as a jigsaw grid with drag and drop, on the UI Toolkit kit, for both games (Documentation~/ITEMS.md, "The jigsaw bag"). Game-free: the game gives it an Inventory and, if it wants, hooks.
    // The body and each carried container (purse, pouches, bag, pack) is a region of squares; a piece takes the squares of its shape (Items/Bag/ItemShape.cs) and can be turned. The rules and their tests are
    // Items/Bag/BagLayout.cs (placement) and BagWeight (what he can carry). Press a piece and move past StartDistance to drag it (a ghost the size of the piece follows the pointer; the squares under it show green
    // where it fits and red where it does not); R, Space or the mouse wheel turns it; let go to drop. Dropped on a stack of the same item the pieces join. The right button, or Shift, takes ONE piece of a stack.
    // A press that never moved is a click: OnClick(cell) (use, eat, wear: the game's choice). Pieces with no room lie in the "No room" strip and can be dragged in. Esc or a lost pointer puts the piece back.
    public sealed class BagGrid
    {
        public const float StartDistance = 5f;
        public const float Cell = 44f;
        public readonly VisualElement Root;
        public readonly Inventory Inv;
        public readonly BagLayout Layout;
        public Action<int> OnClick;                       // a click on a cell (bag index)
        public Action<int, bool> OnMoved;                 // a drop was made: the bag cell, whether one piece was split off
        public Func<ItemDef, string> Label = it => it.displayName;          // the name on the piece
        public Func<ItemDef, Texture2D> Icon;                              // a picture for the piece (none: the name shows)
        public Func<ItemDef, string> Tip;                                  // the hover text (none: name, weight and description)
        public static int Drops;                          // drops made (the picture run logs it)

        sealed class Box { public VisualElement Area; public Label Title; public readonly List<VisualElement> Squares = new List<VisualElement>(); public int Region; }
        readonly List<Box> boxes = new List<Box>();
        readonly List<VisualElement> pieces = new List<VisualElement>();          // the pieces drawn, `userData` = bag cell
        VisualElement tray, ghost, mark; Label weightLine, trayTitle;
        int sig = -1, pressed = -1; bool dragging, one, pressOne, rot; Vector2 pressAt, grab; int pointer = -1;
        int markRegion = -1, markX, markY; bool markOk;

        public BagGrid(string id, Inventory inv, BagLayout layout = null)
        {
            Inv = inv; Layout = layout ?? new BagLayout();
            Root = El.Box(id);
            weightLine = El.Text(id + ".weight", ""); Root.Add(weightLine);
            tray = El.Box(id + ".tray"); trayTitle = El.Dim(id + ".trayTitle", "No room: drag a piece in"); tray.Add(trayTitle);
            tray.style.flexDirection = FlexDirection.Row; tray.style.flexWrap = Wrap.Wrap;
            Root.RegisterCallback<PointerDownEvent>(OnDown);
            Root.RegisterCallback<PointerMoveEvent>(OnMove);
            Root.RegisterCallback<PointerUpEvent>(OnUp);
            Root.RegisterCallback<PointerCaptureOutEvent>(e => Cancel());
            Root.RegisterCallback<WheelEvent>(e => { if (dragging) { Rotate(); e.StopPropagation(); } });
            Root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) Cancel(); else if (dragging && (e.keyCode == KeyCode.R || e.keyCode == KeyCode.Space)) Rotate(); });
            Root.focusable = true;
        }

        public bool Dragging => dragging;

        // Call every frame while the window is up: it only rebuilds what changed.
        public void Tick()
        {
            Layout.Sync(Inv);
            int s = Signature();
            if (s != sig) { sig = s; Rebuild(); }
        }

        int Signature()
        {
            int h = Layout.Regions.Count;
            foreach (var r in Layout.Regions) h = h * 31 + r.W * 7 + r.H + (r.Carrier != null ? r.Carrier.key.GetHashCode() : 0);
            foreach (var e in Layout.Cells) h = h * 17 + (e.Item != null ? e.Item.key.GetHashCode() : 0) + e.Count * 7 + e.Region * 13 + e.X * 3 + e.Y * 5 + (e.Rot ? 1 : 0) + (e.Placed ? 2 : 0);
            return h * 3 + (dragging ? 1 : 0);
        }

        public void Rebuild()
        {
            Layout.Sync(Inv);
            foreach (var b in boxes) { b.Title.RemoveFromHierarchy(); b.Area.RemoveFromHierarchy(); }
            boxes.Clear(); pieces.Clear(); tray.RemoveFromHierarchy();
            for (int r = 0; r < Layout.Regions.Count; r++)
            {
                var reg = Layout.Regions[r];
                var b = new Box { Region = r, Title = El.Dim(Root.name + ".t" + r, reg.Title + "  (" + reg.W * reg.H + " squares)") };
                b.Area = El.Box(Root.name + ".r" + r);
                b.Area.style.width = reg.W * Cell; b.Area.style.height = reg.H * Cell; b.Area.style.marginBottom = 8;
                for (int y = 0; y < reg.H; y++)
                    for (int x = 0; x < reg.W; x++)
                    {
                        var sq = El.Slot(Root.name + ".r" + r + ".c" + x + "_" + y);
                        sq.style.position = Position.Absolute; sq.style.left = x * Cell; sq.style.top = y * Cell; sq.style.width = Cell - 2; sq.style.height = Cell - 2; sq.style.marginRight = 0; sq.style.marginBottom = 0;
                        sq.pickingMode = PickingMode.Ignore; b.Area.Add(sq); b.Squares.Add(sq);
                    }
                Root.Add(b.Title); Root.Add(b.Area); boxes.Add(b);
            }
            bool anyTray = false;
            for (int i = 0; i < Layout.Cells.Count; i++)
            {
                var e = Layout.Cells[i];
                if (e.IsCarrier) continue;
                if (e.Placed) { var pv = Piece(i, e, true); boxes[e.Region].Area.Add(pv); pieces.Add(pv); }
                else { anyTray = true; var pv = Piece(i, e, false); tray.Add(pv); pieces.Add(pv); }
            }
            if (anyTray) Root.Add(tray);
            float load = BagWeight.Load(Inv), lim = BagWeight.Limit(Inv);
            weightLine.text = $"Load {load:0.0} / {lim:0} kg" + (load > lim ? "  (heavy: slower)" : "");
            if (load > lim) weightLine.style.color = new Color(0.95f, 0.45f, 0.3f); else weightLine.style.color = StyleKeyword.Null;
            mark = null;
        }

        VisualElement Piece(int cell, BagLayout.Entry e, bool inRegion)
        {
            var it = e.Item;
            var p = El.Box(Root.name + ".p" + cell, "ae-slot"); UitkTheme.Art(p, ArtKind.Slot);
            p.userData = cell;
            int w = inRegion ? e.Wide : ItemShape.Of(it).w, h = inRegion ? e.Tall : ItemShape.Of(it).h;
            p.style.width = w * Cell - 2; p.style.height = h * Cell - 2; p.style.marginRight = 0; p.style.marginBottom = 0;
            p.style.backgroundColor = new Color(0.22f, 0.18f, 0.12f, 0.95f);
            if (inRegion) { p.style.position = Position.Absolute; p.style.left = e.X * Cell; p.style.top = e.Y * Cell; }
            else { p.style.marginRight = 4; p.style.marginBottom = 4; }
            if (dragging && cell == pressed) p.style.opacity = 0.35f;
            var tex = Icon != null ? Icon(it) : null;
            if (tex != null) { var ic = El.Box(p.name + ".icon", "ae-icon"); ic.style.backgroundImage = new StyleBackground(Background.FromTexture2D(tex)); ic.pickingMode = PickingMode.Ignore; p.Add(ic); }
            var nm = El.Text(p.name + ".name", Label(it), "ae-slotname"); nm.pickingMode = PickingMode.Ignore; p.Add(nm);
            if (e.Count > 1) { var ct = El.Text(p.name + ".count", e.Count.ToString(), "ae-count"); ct.pickingMode = PickingMode.Ignore; p.Add(ct); }
            string tip = Tip != null ? Tip(it) : it.displayName + "\n" + ItemShape.WeightOf(it).ToString("0.0") + " kg" + (e.Count > 1 ? " each" : "") + (string.IsNullOrEmpty(it.description) ? "" : "\n" + it.description);
            El.Tip(p, () => tip);
            return p;
        }

        VisualElement PieceAt(Vector2 world)
        {
            for (int i = pieces.Count - 1; i >= 0; i--) if (pieces[i].worldBound.Contains(world)) return pieces[i];
            return null;
        }

        // The region and square under a point, and the square the piece's top-left corner would take (the point less where it was grabbed).
        bool Hit(Vector2 world, out int region, out int x, out int y)
        {
            for (int r = 0; r < boxes.Count; r++)
            {
                var wb = boxes[r].Area.worldBound;
                if (!wb.Contains(world)) continue;
                var s = UitkHost.Instance != null ? UitkHost.Instance.Root.worldTransform.lossyScale.x : 1f;
                float cell = Cell * (s > 0.01f ? s : 1f);
                region = r;
                x = Mathf.FloorToInt((world.x - wb.x - grab.x * (s > 0.01f ? s : 1f) + cell * 0.5f) / cell);
                y = Mathf.FloorToInt((world.y - wb.y - grab.y * (s > 0.01f ? s : 1f) + cell * 0.5f) / cell);
                return true;
            }
            region = x = y = -1; return false;
        }

        void OnDown(PointerDownEvent e)
        {
            var p = PieceAt(e.position);
            if (p == null) return;
            int cell = (int)p.userData;
            pressed = cell; pressAt = e.position; dragging = false; pointer = e.pointerId; pressOne = e.button == 1 || e.shiftKey;
            var wb = p.worldBound; var sc = UitkHost.Instance != null ? UitkHost.Instance.Root.worldTransform.lossyScale.x : 1f; if (sc < 0.01f) sc = 1f;
            grab = new Vector2((e.position.x - wb.x) / sc, (e.position.y - wb.y) / sc);
            rot = Layout.Cells[cell].Placed && Layout.Cells[cell].Rot;
            Root.CapturePointer(e.pointerId); Root.Focus();
            e.StopPropagation();
        }

        void OnMove(PointerMoveEvent e)
        {
            if (pressed < 0) return;
            if (!dragging && ((Vector2)e.position - pressAt).magnitude >= StartDistance) { dragging = true; one = pressOne; MakeGhost(); sig = -1; }
            if (!dragging) return;
            MoveGhost(e.position);
            ShowMark(e.position);
        }

        void OnUp(PointerUpEvent e)
        {
            if (pressed < 0) return;
            int from = pressed; bool wasDrag = dragging, wasOne = one; var at = (Vector2)e.position;
            Hit(at, out int region, out int x, out int y);
            bool fits = region >= 0 && CanDropAt(from, region, x, y, wasOne);
            var stackTarget = TargetStack(at, from);
            EndPress(e.pointerId);
            if (!wasDrag) { OnClick?.Invoke(from); return; }
            if (stackTarget >= 0 && Join(from, stackTarget, wasOne)) { Drops++; OnMoved?.Invoke(from, wasOne); return; }
            if (fits && DropAt(from, region, x, y, wasOne)) { Drops++; OnMoved?.Invoke(from, wasOne); }
        }

        // A cell of the same item with room under the pointer: the pieces join it.
        int TargetStack(Vector2 world, int from)
        {
            var p = PieceAt(world);
            if (p == null) return -1;
            int c = (int)p.userData;
            if (c == from || c >= Inv.bag.Count || Inv.bag[c] != Inv.bag[from] || Inv.bag.CountAt(c) >= Inventory.StackLimit(Inv.bag[c])) return -1;
            return c;
        }

        bool Join(int from, int to, bool onePiece) => onePiece ? Inv.MoveOneInBag(from, to) : Inv.MoveInBag(from, to);

        bool CanDropAt(int cell, int region, int x, int y, bool onePiece)
        {
            if (onePiece && Inv.bag.CountAt(cell) > 1) return Layout.WouldFit(Inv.bag[cell]) || !Layout.Cells[cell].Placed;          // (a new cell must have room somewhere)
            return Layout.CanPlace(cell, region, x, y, rot);
        }

        // Puts the cell (or one piece of it, as a new cell) on the square.
        public bool DropAt(int cell, int region, int x, int y, bool onePiece)
        {
            if (onePiece && Inv.bag.CountAt(cell) > 1)
            {
                var item = Inv.bag[cell];
                if (!Inv.MoveOneInBag(cell, Inv.bag.Count)) return false;
                Layout.Sync(Inv);
                int nc = Inv.bag.Count - 1;
                if (Layout.Cells[nc].Item == item) Layout.Place(nc, region, x, y, rot);          // (if it does not fit there it keeps the first place it found)
                sig = -1; return true;
            }
            bool ok = Layout.Place(cell, region, x, y, rot);
            sig = -1; return ok;
        }

        // Turns the piece in hand.
        public void Rotate()
        {
            if (pressed < 0) return;
            var s = ItemShape.Of(Layout.Cells[pressed].Item);
            if (s.w == s.h) return;
            rot = !rot;
            if (ghost != null) { ghost.style.width = (rot ? s.h : s.w) * Cell - 2; ghost.style.height = (rot ? s.w : s.h) * Cell - 2; }
        }

        // The drop a pointer would make, from code (the picture run and the tests of a game use the same path).
        public bool TryDrop(int cell, int region, int x, int y, bool turned = false)
        {
            if (cell < 0 || cell >= Layout.Cells.Count) return false;
            rot = turned;
            if (!Layout.CanPlace(cell, region, x, y, turned)) return false;
            Layout.Place(cell, region, x, y, turned);
            Drops++; OnMoved?.Invoke(cell, false); sig = -1; return true;
        }

        public void Cancel()
        {
            if (pressed < 0) return;
            EndPress(pointer);
        }

        void EndPress(int pointerId)
        {
            if (pointerId >= 0 && Root.HasPointerCapture(pointerId)) Root.ReleasePointer(pointerId);
            ClearMark();
            if (ghost != null) { ghost.RemoveFromHierarchy(); ghost = null; }
            pressed = -1; dragging = false; pointer = -1; sig = -1;
        }

        void ShowMark(Vector2 world)
        {
            ClearMark();
            if (!Hit(world, out int r, out int x, out int y)) return;
            var e = Layout.Cells[pressed]; var s = ItemShape.Of(e.Item); int w = rot ? s.h : s.w, h = rot ? s.w : s.h;
            bool ok = CanDropAt(pressed, r, x, y, one) || TargetStack(world, pressed) >= 0;
            mark = El.Box(Root.name + ".mark", ok ? "ae-slot--ok" : "ae-slot--no");
            mark.pickingMode = PickingMode.Ignore; mark.style.position = Position.Absolute;
            mark.style.left = Mathf.Clamp(x, 0, Layout.Regions[r].W - 1) * Cell; mark.style.top = Mathf.Clamp(y, 0, Layout.Regions[r].H - 1) * Cell;
            mark.style.width = w * Cell - 2; mark.style.height = h * Cell - 2; mark.style.opacity = 0.7f;
            boxes[r].Area.Add(mark); markRegion = r;
        }

        void ClearMark() { if (mark != null) { mark.RemoveFromHierarchy(); mark = null; } }

        void MakeGhost()
        {
            var host = UitkHost.Instance;
            if (host == null || pressed < 0 || pressed >= Layout.Cells.Count) return;
            var e = Layout.Cells[pressed]; var it = e.Item; var s = ItemShape.Of(it);
            ghost = El.Box(Root.name + ".ghost", "ae-slot"); UitkTheme.Art(ghost, ArtKind.Slot);
            ghost.pickingMode = PickingMode.Ignore; ghost.style.position = Position.Absolute; ghost.style.opacity = 0.85f;
            ghost.style.backgroundColor = new Color(0.22f, 0.18f, 0.12f, 0.95f); ghost.style.marginRight = 0; ghost.style.marginBottom = 0;
            ghost.style.width = (rot ? s.h : s.w) * Cell - 2; ghost.style.height = (rot ? s.w : s.h) * Cell - 2;
            var tex = Icon != null ? Icon(it) : null;
            if (tex != null) { var ic = El.Box(ghost.name + ".icon", "ae-icon"); ic.style.backgroundImage = new StyleBackground(Background.FromTexture2D(tex)); ic.pickingMode = PickingMode.Ignore; ghost.Add(ic); }
            var nm = El.Text(ghost.name + ".name", Label(it) + (one && e.Count > 1 ? " x1" : ""), "ae-slotname"); nm.pickingMode = PickingMode.Ignore; ghost.Add(nm);
            host.Overlay.Add(ghost);
        }

        void MoveGhost(Vector2 world)
        {
            var host = UitkHost.Instance;
            if (ghost == null || host == null) return;
            var l = host.Overlay.WorldToLocal(world);
            ghost.style.left = l.x - grab.x; ghost.style.top = l.y - grab.y;
        }
    }
}
