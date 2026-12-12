#!/usr/bin/env python3
"""build_map.py [hub_json] [out_json]: writes the shared Rome map (Runtime/Resources/SaeculaMap/rome_map.json).

Two sources:
  1. Ancient Empires' Republican hub (capital_slice_republic.json, a copy in Tools~/map/fixtures): imported whole, every record kept
     under "src" so the hub's cut gives the file back unchanged (LayerExport, checked by the pure suite, area 'hubroundtrip').
  2. The districts authored here, in the hub's frame, compressed between districts (Gabriel, 2026-12-10: true street and building
     sizes, gaps about a third of the real ones): the Subura with the slice block, and the route from the Forum past the Palatine to
     the Porta Capena (the hub's cut, Gabriel 2026-12-10). The other core districts are planned as regions only.

Frame: x along the Forum's axis (Capitoline west, Velia east), z toward the Subura (the Palatine at -z), y up; metres. Years BC negative.
Re-run after editing; commit both this script and the JSON.
"""
import json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
HUB = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "fixtures", "capital_slice_republic.json")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Runtime", "Resources", "SaeculaMap", "rome_map.json")

HUB_FROM, HUB_TO = -218, -201          # the hub's dress: the Second Punic War (its "era" line)
LATE = (-100, -44)                       # Subura's time: the late Republic
ALWAYS = (-500, -44)                     # streets and old landmarks standing through the Republic

streets, things, regions = [], [], []


def street(id, name, district, xz, y=None, width=5.0, fill=False, paved=True, years=ALWAYS):
    s = {"id": id, "name": name, "district": district, "width": width, "paved": paved, "fill": fill, "xz": xz, "from": years[0], "to": years[1]}
    if y is not None:
        assert len(y) * 2 == len(xz), id
        s["y"] = y
    streets.append(s)


def thing(id, layer, kind, name, district, x, z, yaw=0, w=0, d=0, h=0, basis=None, years=ALWAYS, storeys=0):
    t = {"id": id, "layer": layer, "kind": kind, "name": name, "district": district, "x": x, "z": z, "yaw": yaw, "w": w, "d": d, "h": h,
         "from": years[0], "to": years[1]}
    if basis: t["basis"] = basis
    if storeys: t["storeys"] = storeys
    things.append(t)


def region(id, name, bounds, year, src=None):
    r = {"id": id, "name": name, "bounds": bounds, "year": year}
    if src: r["src"] = src
    regions.append(r)


# 1. The hub, imported whole -------------------------------------------------------------------------------------------------
hub = json.load(open(HUB))
meta = {k: v for k, v in hub.items() if k not in ("roads", "pieces", "posts", "placeholders", "props")}
for i, r in enumerate(hub["roads"]):
    streets.append({"id": "hub-road-%d" % i, "name": r.get("name", ""), "district": "forum", "width": r["width"], "paved": r.get("paved", True),
                    "fill": False, "xz": r["xz"], "from": HUB_FROM, "to": HUB_TO, "src": r})
for layer, key in (("piece", "pieces"), ("post", "posts"), ("spot", "placeholders"), ("prop", "props")):
    for i, p in enumerate(hub[key]):
        t = {"id": "hub-%s-%d" % (layer, i), "layer": layer, "kind": p.get("kind", p.get("role", "")), "name": p.get("name", ""), "district": "forum",
             "x": p["x"], "z": p["z"], "yaw": p.get("yaw", 0), "w": p.get("w", 0), "d": p.get("d", 0), "h": p.get("h", p.get("height", 0)),
             "from": HUB_FROM, "to": HUB_TO, "src": p}
        if layer == "spot": t["w"] = t["d"] = 0          # trees and stand-ins do not block plots
        if layer in ("post", "prop"): t["w"] = t["d"] = 0
        things.append(t)
region("hub-republic", "Ancient Empires' Republican hub (the Forum, as today)", hub["bounds"], -210, meta)

# 2. The Subura --------------------------------------------------------------------------------------------------------------
# The Argiletum leaves the Forum's north side by the Curia and climbs into the Subura; at the fork the Clivus Suburanus runs
# east up to the Porta Esquilina, the Vicus Patricius north to the Porta Viminalis.
street("argiletum", "Argiletum", "subura", [-58, 203, -58, 226, -45, 300], [0, 0, 2], width=5, fill=True)
# The Clivus Suburanus: its straight stretch x 20..270 is the slice block's main street (it climbs 8 m along the block).
def clivus_y(x):
    return 4 + 8 * (x - 20) / 250.0
street("clivus-suburanus", "Clivus Suburanus", "subura", [-45, 300, 20, 330, 270, 330, 420, 400, 470, 420], [2, 4, 12, 20, 24], width=6, fill=True)
street("vicus-patricius", "Vicus Patricius", "subura", [-45, 300, -60, 420, -80, 560], [2, 10, 18], width=5, fill=True)
# The slice's alleys and the crossroads square (compitum) where the west alley meets the clivus.
for ax in (100, 190):
    y = round(clivus_y(ax), 2)
    street("alley-%d-s" % ax, "alley", "subura", [ax, 232, ax, 330], [y - 1.5, y], width=3.2, fill=True)
    north0 = 357 if ax == 100 else 330
    street("alley-%d-n" % ax, "alley", "subura", [ax, north0, ax, 428], [y, y + 1.5], width=3.2, fill=True)
thing("compitum-square", "landmark", "square", "The crossroads (compitum)", "subura", 100, 345, 0, 24, 24, 0,
      "a small open place where two streets cross, with its shrine of the Lares Compitales: ATTESTED type")
thing("compitum-lacus", "landmark", "fountain", "Fountain (lacus)", "subura", 100, 345, 0, 3, 3, 0.9, "a street basin fed by the aqueduct: ATTESTED type")
thing("compitum-shrine", "landmark", "shrine", "Shrine of the Lares Compitales", "subura", 109, 354.5, 180, 2.4, 1.6, 2.8,
      "the crossroads shrine, base of the neighbourhood collegium: ATTESTED type, this one invented")
thing("popina-crossroads", "plot", "popina", "The popina at the crossroads", "subura", 120, 342.3, 180, 16, 18, 10.4,
      "the slice's business: a street bar-kitchen with a masonry counter; invented", years=(-100, -44), storeys=3)
thing("turris-mamilia", "landmark", "tower", "Turris Mamilia", "subura", 322, 371, 25, 8, 8, 20,
      "ATTESTED in the Subura (the October Horse's head was fought over and nailed to it); place and form are guesses", years=(-300, -44))
thing("porta-esquilina", "landmark", "gateway", "Porta Esquilina", "subura", 470, 420, 70, 14, 10, 12, "Servian wall gate: ATTESTED; compressed position")
thing("porta-viminalis", "landmark", "gateway", "Porta Viminalis", "subura", -80, 560, 350, 14, 10, 12, "Servian wall gate: ATTESTED; compressed position")
region("subura-slice", "Subura: the slice's block", [20, 270, 232, 428], -58)
region("subura", "Subura", [-170, 480, 226, 620], -58)

# 2b. Outside the Porta Esquilina: the Esquiline fields (Gabriel 2026-12-12: the city has a small playable area outside its walls) -------------
# Where the Servian wall is an earthen rampart, the Agger, with a ditch (fossa) before it. Outside the gate in 58 BC lies the old paupers' burial
# ground (the puticuli, the common pits; Maecenas' gardens come only about 35 BC), the grove of Venus Libitina where funerals were registered, the
# Campus Esquilinus where slaves were put to death, tombs along the two roads that leave by this gate (Via Labicana, and the Praenestine road),
# market gardens, and the aqueducts' arcades. Positions are compressed like the rest of the Subura (the cemetery is shorter than the 1000 x 300
# feet Horace gives); the order of things along the roads is the point. Tombs are generated, deterministic.
import random
rng = random.Random(58)
street("via-labicana", "Via Labicana", "esquiline", [470, 420, 560, 408, 660, 385, 760, 360, 840, 335], [24, 25, 26.5, 28, 29.5], width=7)
street("via-praenestina", "Via Praenestina", "esquiline", [500, 428, 590, 462, 690, 500, 800, 535, 860, 555], [24.5, 26, 28, 30, 31], width=6)
thing("agger-south", "landmark", "agger", "Servian Agger (south of the gate)", "esquiline", 468, 361.5, 0, 14, 93, 9,
      "the wall here is an earthen rampart about 10 m high and 30 m thick: ATTESTED (Livy, Strabo); stood in at 14 m thick, with a 24 m slot at the gate", years=(-500, -44))
thing("agger-north", "landmark", "agger", "Servian Agger (north of the gate)", "esquiline", 468, 512, 0, 14, 160, 9,
      "the same rampart running north to the Porta Viminalis side", years=(-500, -44))
thing("fossa-south", "landmark", "fossa", "Fossa before the Agger", "esquiline", 482, 361.5, 0, 8, 93, 0.12, "the ditch in front of the rampart: ATTESTED (Dionysius)", years=(-500, -44))
thing("fossa-north", "landmark", "fossa", "Fossa before the Agger", "esquiline", 482, 512, 0, 8, 160, 0.12, "", years=(-500, -44))
thing("puticuli", "landmark", "graveyard", "The puticuli (common graves)", "esquiline", 640, 440, 0, 170, 56, 0.2,
      "the pits where paupers and slaves were thrown, walled off with boundary stones: ATTESTED (Varro, Horace Sat. 1.8); shortened", years=(-300, -35))
for i, (cx, cz) in enumerate(((555, 412), (725, 412), (555, 468), (725, 468))):
    thing("puticuli-cippus-%d" % i, "landmark", "cippus", "Boundary stone of the puticuli", "esquiline", cx, cz, 0, 1.2, 1.2, 2.2, "ATTESTED type (Horace: a stone marks its front and depth)", years=(-300, -35))
for i in range(12):
    thing("puticulus-%d" % i, "landmark", "pit", "A common pit", "esquiline", 575 + (i % 6) * 26, 428 + (i // 6) * 26, 0, 6, 6, 0.1, "", years=(-300, -35))
thing("libitina-temple", "landmark", "temple", "Shrine of Venus Libitina", "esquiline", 590, 340, 90, 7, 10, 6,
      "ATTESTED: in her grove the deaths were registered and the funeral goods were bought; the shrine's form is assumed", years=(-300, -44))
thing("libitina-grove", "landmark", "grove", "Grove of Libitina (the undertakers)", "esquiline", 590, 340, 0, 44, 40, 8, "ATTESTED (Dionysius); size assumed", years=(-300, -44))
thing("campus-esquilinus", "landmark", "campus", "Campus Esquilinus (the place of punishments)", "esquiline", 570, 520, 0, 70, 56, 0.1,
      "ATTESTED: slaves were executed outside the Esquiline gate", years=(-300, -44))
for i in range(4):
    thing("gibbet-%d" % i, "landmark", "gibbet", "A gibbet", "esquiline", 545 + i * 16, 540, 0, 0.4, 0.4, 3.6, "", years=(-300, -44))
thing("caupona-esquilina", "plot", "inn", "Inn at the Esquiline gate (caupona)", "esquiline", 525, 382, 340, 18, 22, 7,
      "a roadside inn with a stable yard for travellers who come late and cannot enter by night; invented", years=(-100, -44), storeys=2)
thing("aqueduct-arcade", "landmark", "aqueduct", "Arcade of the aqueducts (Marcia, Tepula)", "esquiline", 630, 530, 70.9, 3.6, 275, 11,
      "the arcades bring the Marcia (144 BC) and Tepula (125 BC) over the Esquiline: ATTESTED; course assumed", years=(-144, -44))
for i, (cx, cz, w, d) in enumerate(((680, 322, 44, 34), (735, 318, 44, 38), (690, 280, 40, 30), (745, 276, 44, 32))):
    thing("hortus-%d" % i, "landmark", "field", "Market garden (hortus)", "esquiline", cx, cz, 0, w, d, 0.1, "", years=(-300, -44))
thing("farm-esquiline", "landmark", "farm", "A farmstead", "esquiline", 790, 312, 15, 16, 12, 5, "invented", years=(-300, -44))
thing("kiln", "landmark", "kiln", "A lime kiln", "esquiline", 640, 300, 0, 5, 5, 4, "", years=(-300, -44))
thing("milestone-labicana", "landmark", "milestone", "Milestone: Via Labicana", "esquiline", 836, 337, 20, 0.8, 0.8, 2.4,
      "where the playable fields end and the road leaves for the far regions", years=(-300, -44))
thing("milestone-praenestina", "landmark", "milestone", "Milestone: Via Praenestina", "esquiline", 855, 551, 15, 0.8, 0.8, 2.4, "", years=(-300, -44))
# tombs along the roads, on both sides, a few metres off the pavement; varied kinds and sizes
def road_pts(xz, step):
    pts = []
    for k in range(0, len(xz) // 2 - 1):
        ax, az, bx, bz = xz[2*k], xz[2*k+1], xz[2*k+2], xz[2*k+3]
        import math
        L = math.hypot(bx-ax, bz-az); n = max(1, int(L // step))
        for j in range(n):
            t = j / n; pts.append((ax + (bx-ax)*t, az + (bz-az)*t, math.degrees(math.atan2(bx-ax, bz-az))))
    return pts
import math
tid = 0
for road, xz, off in (("labicana", [470, 420, 560, 408, 660, 385, 760, 360, 840, 335], 11), ("praenestina", [500, 428, 590, 462, 690, 500, 800, 535, 860, 555], 10)):
    for (px, pz, yaw) in road_pts(xz, 21):
        if px < 520 or (640 - 90 < px < 640 + 90 and 405 < pz < 475): continue
        for side in (-1, 1):
            if rng.random() < 0.28: continue
            o = off + rng.random() * 4
            nx, nz = math.cos(math.radians(yaw)), -math.sin(math.radians(yaw))
            x, z = px + side * nx * o, pz + side * nz * o
            kind = rng.choice(["tomb", "tomb", "tomb", "altar-tomb", "columbarium", "tumulus"])
            w, d, h = {"tomb": (4.5, 4.5, 4.5), "altar-tomb": (2.4, 2.4, 3.2), "columbarium": (9, 7, 5.5), "tumulus": (10, 10, 2.6)}[kind]
            w += rng.random() * 1.5; d += rng.random() * 1.5
            tid += 1
            thing("tomb-%d" % tid, "landmark", kind, "A tomb on the Via " + road.capitalize(), "esquiline", round(x, 1), round(z, 1), round(yaw + 90 * (1 if side > 0 else -1) - 90, 1), round(w, 1), round(d, 1), round(h, 1),
                  "ATTESTED type: the roads out of Rome were lined with tombs, freedmen's and collegia's among them; invented", years=(-300, -44))
thing("cypress-avenue-note", "landmark", "grove", "Cypresses by the tombs", "esquiline", 700, 405, 0, 6, 6, 10, "", years=(-300, -44))
region("subura-esquiline", "Subura and the Esquiline fields (the slice's block, the Clivus to the gate, and the playable ground outside)", [20, 870, 232, 600], -58)

# 3. The Forum to the Porta Capena (the hub's new cut) ----------------------------------------------------------------------
# Owner decided 2026-12-10 ("Real valley, shortened"): the road lies on Rome's REAL ground as Ancient Empires' hub has it
# (Resources/Ground/rome, tools/terrain): out of the Forum's east end, over the Velia's northern shoulder (the line of least grade, at most
# about 21 percent, found on the ground's heights), down into the valley of the later Colosseum, then south down the valley between the
# Palatine (west) and the Caelian (east). The gate stands about 330 m short of its real place (the valley shortened), so the walk is about
# 700 m, not 1.1 km. Unlike the Subura, this district is NOT compressed sideways: the hills stand where the real ground has them. Heights `y`
# are the ground's (metres above the hub's datum).
street("via-sacra-east", "Via Sacra", "forum", [140, 77, 260, 76, 295, 110, 425, 110, 450, 85, 450, 35, 470, 15], [1.0, 6.2, 13.3, 18.2, 12.3, 9.0, 6.8], width=8, fill=True, years=ALWAYS)
street("capena-road", "The road to the Porta Capena", "caelian", [470, 15, 520, -20, 540, -100, 545, -180, 545, -250], [6.8, 3.5, 8.5, 6.6, 7.1], width=8, fill=True)
street("via-appia", "Via Appia", "caelian", [545, -250, 548, -330], [7.1, 6.3], width=8, years=(-312, -44))
thing("palatine-east-slope", "landmark", "slope", "The Palatine's east slope", "palatine", 440, -150, 0, 40, 260, 18,
      "the hill rises west of the road (the real ground carries it in Ancient Empires); a stand-in until the hill is modelled")
thing("porta-capena", "landmark", "gateway", "Porta Capena", "caelian", 545, -250, 0, 14, 10, 12,
      "Servian wall gate where the Via Appia begins: ATTESTED; set about 330 m north of its real place (the valley shortened)")
thing("temple-honos", "landmark", "temple", "Temple of Honos", "caelian", 566, -290, 270, 12, 18, 9,
      "outside the Porta Capena on the Via Appia: ATTESTED (Fabius Maximus, 234 BC); size ASSUMED", years=(-234, -44))
thing("temple-honos-virtus", "landmark", "temple", "Temple of Honos and Virtus", "caelian", 566, -312, 270, 12, 18, 9,
      "Marcellus' double temple beside it: ATTESTED (dedicated 205 BC); size ASSUMED", years=(-205, -44))
thing("camenae-spring", "landmark", "fountain", "Spring of the Camenae", "caelian", 528, -298, 0, 4, 4, 1,
      "the grove and spring outside the Porta Capena whose water the Vestals drew: ATTESTED; place ASSUMED west of the road")
region("hub-capena", "Ancient Empires' hub: the Forum to the Porta Capena", [-138, 600, -340, 226], -210, meta)

# 4. The other core districts, planned only (Gabriel 2026-12-10: core Rome first) -------------------------------------------
region("palatine", "Palatine", [0, 200, -260, 0], -58)
region("velabrum", "Velabrum", [-140, 0, -140, 5], -58)
region("forum-boarium", "Forum Boarium", [-270, -120, -260, -100], -58)
region("docks", "Tiber docks", [-380, -250, -320, 20], -58)
region("circus", "Circus Maximus valley", [-120, 240, -330, -260], -58)

out = {"frame": "Saecula hub frame: metres, x along the Forum's axis (Capitoline west), z toward the Subura (Palatine at -z), y up; "
                "compressed between districts; years BC negative (built by Tools~/map/build_map.py)",
       "streets": streets, "things": things, "regions": regions}
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w") as f:
    json.dump(out, f, indent=1, ensure_ascii=False)
    f.write("\n")
print("wrote", OUT, len(streets), "streets,", len(things), "things,", len(regions), "regions")
