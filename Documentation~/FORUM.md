# The Forum Romanum on the shared map (0.29.0)

Gabriel, 2026-12-12: "Can we add the forum part of the map too?" and "let's reuse that for [Rome's] hub but restrict the player".
Decided on cards the same day: **the player walks straight in** from the Subura down the Argiletum (one region, no loading), and
**Ancient Empires' hub uses the same Forum, each game at its own year** (Subura 58 BC; the hub, set in the Second Punic War, shows the
buildings that stood then: no basilicas, the old shops).

## What is on the map

All in `Tools~/map/build_map.py`, section 3b, district `forum`, layer `landmark`, in the hub's frame (the Forum is not compressed).
Each record's `basis` says what is ATTESTED, RECONSTRUCTED or ASSUMED; `built` and `gone` are the real years.

| Id | Kind | Built | Gone | Note |
| --- | --- | --- | --- | --- |
| forum-square | square | | | the paved open square, x -65..40, z 62..112 |
| forum-comitium | comitium | early | 44 BC | round stepped assembly place before the Curia |
| forum-curia | curia | early | 52 BC | Curia Hostilia (Sulla's enlargement); burnt at Clodius' funeral |
| forum-rostra | rostra | 338 BC | 45 BC | the Republican platform with the prows of Antium, at the Comitium's edge |
| forum-carcer | carcer | early | | the prison and the Tullianum |
| forum-concord | temple | 367 BC | | Opimius' rebuilding of 121 BC |
| forum-basilica-opimia | basilica | 121 BC | | small, beside Concord |
| forum-basilica-porcia | basilica | 184 BC | 52 BC | beside the Curia |
| forum-saturn | temple | 497 BC | | the treasury in its podium; the standing temple is of 42 BC |
| forum-tabularium | tabularium | 78 BC | | only its Forum face |
| forum-janus | janus | early | | Janus Geminus at the Argiletum's foot |
| forum-basilica-aemilia | basilica | 179 BC | | the Fulvia, with the Tabernae Novae across its front |
| forum-cloacina | cloacina | early | | round shrine over the Cloaca (the sewer's grating) |
| forum-basilica-sempronia | basilica | 169 BC | 55 BC | with the Tabernae Veteres; the Basilica Julia from 54 BC |
| forum-castor | temple | 484 BC | | Metellus' rebuilding of 117 BC, high podium |
| forum-vesta | tholos | early | | round, about 15 m |
| forum-atrium-vestae, forum-domus-publica | domus | early | | the Vestals' house; Caesar's official house (from 63 BC) |
| forum-regia | regia | early | | |
| forum-fornix-fabianus | arch | 121 BC | | over the Via Sacra |
| forum-puteal, forum-lacus-curtius, forum-marsyas | puteal, lacus, statue | | | small things in the square |

Streets (`forum-*`): the Argiletum from the square to the Subura's Argiletum at (-58, 203), the Via Sacra from the square's east end past the
Regia to the Velia, the Vicus Tuscus and Vicus Iugarius south to the Velabrum, the Clivus Capitolinus up the Capitoline.

Not on the map (built later, so wrong in 58 BC): the Curia Julia, the Basilica Julia, the Temple of Divus Julius, the Augustan Rostra, the
arches of Augustus and Septimius Severus, the imperial fora. Paullus' rebuilding of the Basilica Aemilia begins in 55 BC.

## Years and Ancient Empires' hub

`from` is `max(built, -200)` for now: the hub's region `hub-republic` cut at 210 BC must stay exactly `capital_slice_republic.json`
(pure area `hubroundtrip`) until Ancient Empires' hub reads the dated Forum. That stage (an Ancient Empires job through its runner) lowers
`from` to `built`, drops the hub's own Forum records that the dated ones replace, keeps the hub's posts, and fences the walker in with
`RegionOutline` on the hub's region.

## The walked region

`subura-forum`: bounds `[-140, 870, 15, 600]`, parts `[-140, 140, 15, 232]` (the Forum and the lower Argiletum) and `[-140, 870, 232, 600]`
(the Subura, the Clivus, the gate and the Esquiline fields). `RegionOutline.Edges` gives its outer edge, without the seam at z 232.

## Looks by period (0.30.0)

Gabriel (2026-12-12): "build the forum in the way that you can swap pieces for different ages in saecula", "but still reuse it". The layout is one; a spot's `looks` name the model of each period on the same plot, and each game takes the look of its year with `MapThing.LookAt(year)` (Subura 58 BC; Ancient Empires' hub at the year of its age). A spot with no look is drawn the game's own way. The list is `FORUM_LOOKS` in `Tools~/map/build_map.py`; the models are made by Ancient Empires' `tools/blender/buildings/roman_forum_republic.py` and live in Saecula Buildings (0.7.0).

| Spot | Looks |
|---|---|
| Temple of Castor | `RomanTempleCastorArchaic` 484-118 BC, `RomanTempleCastor` (Metellus) 117-44 |
| Temple of Concord | `RomanTempleConcordCamillan` 367-122, `RomanTempleConcord` (Opimius) 121-44 |
| Vesta | `RomanAedesVestaeHut` 700-242, `RomanAedesVestae` 241-44 |
| Comitium | `RomanComitiumEarly` 600-201, `RomanComitium` (the round steps) 200-44 |
| Regia | `RomanRegiaArchaic` 600-149, `RomanRegia` 148-44 |
| Curia | `RomanCuriaHostilia` 600-53 |
| Rostra | `RomanRostraVetera` 338-45 |
| Saturn | `RomanTempleSaturn` 497-44 (Ancient Empires' model) |
