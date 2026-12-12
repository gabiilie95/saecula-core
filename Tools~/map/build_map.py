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

# 3b. The Forum as it stood in 58 BC (Gabriel 2026-12-12: "can we add the forum part of the map too?"; decided on cards: the player walks straight in
# from the Subura down the Argiletum, no loading; and Ancient Empires' hub uses the same Forum, each game at its own year). Every building carries
# the year it was built (`built`) and the year it went (`gone`); `from`/`to` are those years, except that `from` is held at -200 or later until
# Ancient Empires' hub moves onto this dated Forum (its own stage): the hub's cut at 210 BC stays exactly its file (pure area 'hubroundtrip') and
# the dated Forum is not drawn twice over it. The frame is the hub's (true sizes in the Forum, which is not compressed): the plaza x -65..40,
# z 62..112, the Capitoline to the west (-x), the Velia to the east, the Subura up the Argiletum (+z), the Palatine behind the south side (-z).
# Sources: Platner and Ashby, *A Topographical Dictionary of Ancient Rome* (LacusCurtius entries named below); Coarelli, *Rome and Environs*;
# Livy and Varro as cited there. Sizes ATTESTED where the remains give them, otherwise ASSUMED (said each time). Docs: Documentation~/FORUM.md.
FORUM_START = -200                         # (see above: the earliest `from` until AE's hub reads the dated Forum)
FORUM_STREETS = (FORUM_START, -44)


def dated(built, gone=-44):
    return (max(built, FORUM_START), gone)


def monument(id, kind, name, x, z, yaw, w, d, h, built, gone, basis, storeys=0):
    thing(id, "landmark", kind, name, "forum", x, z, yaw, w, d, h, basis, years=dated(built, gone), storeys=storeys)
    things[-1]["built"] = built
    things[-1]["gone"] = gone


# the paved square and the streets out of it (all on the hub's level ground, y 0; the Clivus climbs the Capitoline)
thing("forum-square", "landmark", "square", "The Forum Romanum", "forum", -12.5, 87, 0, 105, 50, 0.08,
      "the open paved square between the basilicas; Sulla's travertine paving (about 78 BC) is ATTESTED in the excavations; its extent here ASSUMED from the basilicas' fronts",
      years=FORUM_STREETS)
street("forum-argiletum", "Argiletum", "forum", [-62, 112, -62, 160, -58, 203], [0, 0, 0], width=5, fill=True, years=FORUM_STREETS)
street("forum-via-sacra", "Via Sacra", "forum", [40, 100, 80, 113, 110, 113, 140, 77], [0, 0.2, 0.6, 1.0], width=6, years=FORUM_STREETS)
street("forum-vicus-tuscus", "Vicus Tuscus", "forum", [30, 62, 30, 15], [0, 0], width=5, years=FORUM_STREETS)
street("forum-vicus-iugarius", "Vicus Iugarius", "forum", [-75, 62, -78, 15], [0, 0], width=5, years=FORUM_STREETS)
street("forum-clivus-capitolinus", "Clivus Capitolinus", "forum", [-65, 70, -78, 70, -103, 70, -128, 63], [0, 0, 1.2, 4.0], width=5, years=FORUM_STREETS)

# the west end: the Comitium and the Curia, the Rostra, the Carcer, Concord, Saturn, the Basilicas Porcia and Opimia, the Tabularium
monument("forum-comitium", "comitium", "Comitium", -82, 112, 0, 34, 34, 1.6, -600, -44,
         "the assembly place before the Curia, a round stepped space: ATTESTED (Coarelli; the circular steps after about 200 BC); diameter about 40 m ASSUMED, held to 34 m. Caesar levelled it in 44 BC")
monument("forum-curia", "curia", "Curia Hostilia (the Senate house)", -82, 146, 180, 18, 25, 12, -600, -53,
         "the Senate house at the Comitium's north side, enlarged by Sulla in 80 BC: ATTESTED; burnt at Clodius' funeral in 52 BC (it stands in 58). Plan ASSUMED from the Curia Julia's 18 x 27 m")
monument("forum-rostra", "rostra", "The Rostra", -80, 86, 90, 18, 7, 3.4, -338, -45,
         "the speakers' platform at the Comitium's south edge, the bronze prows of Antium (338 BC) on its face: ATTESTED; size ASSUMED (the Republican platform is known only in outline)")
monument("forum-carcer", "carcer", "The Carcer (Tullianum)", -106, 130, 180, 10, 8, 5, -600, -44,
         "the state prison at the Capitoline's foot by the Comitium, its lower cell the Tullianum (Catiline's men were strangled there in 63 BC): ATTESTED; size of the upper chamber about 10 x 8 m")
monument("forum-concord", "temple", "Temple of Concord", -118, 98, 90, 30, 24, 3, -367, -44,
         "Opimius' rebuilding of 121 BC of Camillus' temple, at the Capitoline's foot: ATTESTED; the wide cella across the axis is the Tiberian plan's, taken for the Republican one: ASSUMED; podium height ASSUMED. Cicero met the Senate here against Catiline (63 BC)")
monument("forum-basilica-opimia", "basilica", "Basilica Opimia", -122, 121, 90, 14, 22, 9, -121, -44,
         "built by Opimius beside the Temple of Concord in 121 BC: ATTESTED (Varro); size and form ASSUMED (small, no remains)")
monument("forum-basilica-porcia", "basilica", "Basilica Porcia", -110, 146, 180, 30, 18, 10, -184, -53,
         "Cato's basilica of 184 BC beside the Curia, the tribunes' seat: ATTESTED; burnt with the Curia in 52 BC; size and plan ASSUMED")
monument("forum-saturn", "temple", "Temple of Saturn", -100, 48, 90, 22.5, 40, 6, -497, -44,
         "the temple of 497 BC with the state treasury (aerarium) in its podium: ATTESTED; podium 22.5 x 40 m from the standing temple of 42 BC, taken for the one before it: RECONSTRUCTED; hexastyle Ionic front ASSUMED")
monument("forum-tabularium", "tabularium", "The Tabularium (record office)", -136, 90, 90, 40, 8, 18, -78, -44,
         "Q. Lutatius Catulus' record office of 78 BC on the Capitoline's slope above the Forum, arcades on a blind substructure: ATTESTED (the remains under the Palazzo Senatorio); here only its Forum face")

# the north side: the Argiletum, Janus' shrine, the Basilica Aemilia with the new shops, Cloacina's shrine
monument("forum-janus", "janus", "Shrine of Janus Geminus", -55, 120, 90, 4, 6, 5, -700, -44,
         "the small bronze shrine with two doors, shut only in peace, at the Argiletum's foot: ATTESTED (Livy 1.19, Procopius); form from coins ASSUMED; place ASSUMED east of the street")
monument("forum-basilica-aemilia", "basilica", "Basilica Aemilia (Fulvia) and the new shops", -12, 128, 180, 76, 28, 13, -179, -44,
         "built by the censors M. Aemilius Lepidus and M. Fulvius Nobilior in 179 BC behind the Tabernae Novae (the bankers' shops), the shops across its front: ATTESTED; Paullus' rebuilding begins in 55 BC; size ASSUMED from the later one (about 90 x 27 m), held to 76 x 28", storeys=2)
monument("forum-cloacina", "cloacina", "Shrine of Venus Cloacina", -42, 110, 0, 5, 5, 1.4, -600, -44,
         "a round open enclosure with a low balustrade and two statues, over the Cloaca where it crosses the Forum, before the Basilica Aemilia: ATTESTED (the round base is in place; coins of 42 BC show it)")

# the south side: the Basilica Sempronia with the old shops, the Vicus Tuscus and the Temple of Castor
monument("forum-basilica-sempronia", "basilica", "Basilica Sempronia and the old shops", -25, 44, 0, 90, 34, 12, -169, -55,
         "built by Ti. Sempronius Gracchus in 169 BC on the ground of Scipio's house behind the Tabernae Veteres: ATTESTED (Livy 44.16); Caesar's Basilica Julia replaces it from 54 BC; size ASSUMED", storeys=2)
monument("forum-castor", "temple", "Temple of Castor and Pollux", 50, 42, 0, 28, 40, 7, -484, -44,
         "vowed at Lake Regillus, dedicated 484 BC, rebuilt by L. Caecilius Metellus in 117 BC on a high podium the senators spoke from: ATTESTED; plan ASSUMED from the later temple (about 30 x 40 m)")

# the east end: Vesta, the Regia, the House of the Vestals, the Domus Publica, the Fabian arch, the well-head of Libo
monument("forum-vesta", "tholos", "Temple of Vesta", 62, 78, 0, 15, 15, 2.4, -700, -44,
         "the round temple of the sacred hearth: ATTESTED, about 15 m across, twenty columns (the plan of the later rebuildings, taken for the Republican one)")
monument("forum-atrium-vestae", "domus", "House of the Vestal Virgins", 90, 62, 0, 36, 26, 8, -600, -44,
         "the Vestals' house beside their temple: ATTESTED; the Republican house was smaller than the imperial one (size ASSUMED)")
monument("forum-regia", "regia", "The Regia", 68, 95, 0, 22, 14, 6, -600, -44,
         "the old king's house, the pontifex maximus' office, with the shrines of Mars and Ops: ATTESTED (trapezoid plan about 22 x 14 m, here a rectangle)")
monument("forum-domus-publica", "domus", "Domus Publica (Caesar's house)", 118, 74, 0, 20, 16, 7, -600, -44,
         "the pontifex maximus' official house by the Vestals: ATTESTED; Caesar lived here from 63 BC (Suetonius, Iul. 46); size ASSUMED")
monument("forum-fornix-fabianus", "arch", "Fornix Fabianus", 95, 113, 90, 9, 4, 9, -121, -44,
         "the arch of Q. Fabius Maximus Allobrogicus (121 BC) over the Via Sacra by the Regia: ATTESTED; a single arch, size ASSUMED")
monument("forum-puteal", "puteal", "Puteal Libonis", 46, 94, 0, 2, 2, 1, -149, -44,
         "a well-head over a spot struck by lightning, where the moneylenders met: ATTESTED near the Fornix Fabianus; date ASSUMED (Scribonius Libo, 149 BC)")

# in the square
monument("forum-lacus-curtius", "lacus", "Lacus Curtius", -20, 85, 0, 8, 6, 0.6, -600, -44,
         "the paved spot of the old pool where Curtius rode into the chasm: ATTESTED; the slab and its kerb about 9 x 6 m (Sulla's paving)")
monument("forum-marsyas", "statue", "Statue of Marsyas, and the fig, olive and vine", -32, 96, 0, 7, 7, 3, -300, -44,
         "the satyr's statue, the free cities' sign, beside the sacred fig, olive and vine in the middle of the Forum: ATTESTED (Pliny NH 15.78; the Plutei of Trajan show them)")

# The Forum and the Subura walked as one place (Gabriel 2026-12-12, "walk straight in"): the Forum part and the Subura with the Esquiline fields, joined along
# z 232 where the Argiletum climbs out of the Forum. Not the bounding box: the Velia and the Carinae between them are not built.
# Each spot's looks by period (Gabriel 2026-12-12: "build the forum in the way that you can swap pieces for different ages", "but still reuse it"):
# one layout for both games, and on each spot the model of its time, by year (from, to, model: the shared buildings package's model). A game
# takes the look of its own year (Subura 58 BC, Ancient Empires' ages by their years: MapThing.LookAt). Made by Ancient Empires'
# tools/blender/buildings/roman_forum_republic.py; a spot with no look keeps its game's own drawing (Subura's ForumShapes).
FORUM_LOOKS = {
    "forum-castor": [(-484, -118, "RomanTempleCastorArchaic"), (-117, -44, "RomanTempleCastor")],
    "forum-concord": [(-367, -122, "RomanTempleConcordCamillan"), (-121, -44, "RomanTempleConcord")],
    "forum-vesta": [(-700, -242, "RomanAedesVestaeHut"), (-241, -44, "RomanAedesVestae")],
    "forum-curia": [(-600, -53, "RomanCuriaHostilia")],
    "forum-comitium": [(-600, -201, "RomanComitiumEarly"), (-200, -44, "RomanComitium")],
    "forum-rostra": [(-338, -45, "RomanRostraVetera")],
    "forum-regia": [(-600, -149, "RomanRegiaArchaic"), (-148, -44, "RomanRegia")],
    "forum-saturn": [(-497, -44, "RomanTempleSaturn")],
}
for t in things:
    if t["id"] in FORUM_LOOKS:
        looks = FORUM_LOOKS[t["id"]]
        assert looks[0][0] == t["built"] and looks[-1][1] == t["gone"], t["id"] + ": its looks must run from built to gone"
        t["looks"] = [{"from": a, "to": b, "model": mdl} for (a, b, mdl) in looks]

regions.append({"id": "subura-forum", "name": "The Forum, the Argiletum, the Subura and the Esquiline fields", "bounds": [-140, 870, 15, 600], "year": -58,
                "parts": [[-140, 140, 15, 232], [-140, 870, 232, 600]]})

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
