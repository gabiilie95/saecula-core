namespace Ancient.Data
{
    // New kinds go at the end of each list so stored values keep their meaning. See HISTORICAL_GEAR.md for the sources.
    //   Bronze: a muscled bronze cuirass with pteruges (Greek and Punic heavy infantry).
    //   Pectorale: the small square bronze plate over the heart of the Republic's poorer legionaries (Polybius 6.23).
    //   Linothorax: the Greek layered-linen cuirass with shoulder flaps and pteruges.
    //   GallicMail: Celtic mail with a doubled cape over the shoulders, the pattern Rome later copied.
    public enum ArmorKind { Cloth, Bronze, Mail, Segmented, Plate, Pectorale, Linothorax, GallicMail }
    //   Montefortino: the Republic's bronze bowl with a top knob, cheek guards and a short neck peak.
    //   Galea: the iron Imperial Gallic helmet: brow guard, broad neck guard, large cheek guards.
    //   Agen: the Gauls' iron bowl with a brim; crested, it carries a bronze bird like the Ciumesti helmet.
    //   Corinthian: the closed bronze hoplite helmet; Pilos: the conical helmet on Punic stelae;
    //   Sinew: the Iberian sinew or leather cap, crested with three combs (Strabo 3.3.6).
    //   Pileus: the Dacian nobleman's felt cap (the pileati, "the capped", on Trajan's Column).
    //   Wolfskin: the veles' plain bronze cap with a wolf's skin over it (Polybius 6.22). Samnite: the Republican gladiator's
    //   broad-brimmed helmet with a tall crest and a feather either side (reconstructed from later armour and reliefs).
    public enum HelmetKind { None, Cap, Montefortino, Galea, GreatHelm, Agen, Corinthian, Pilos, Sinew, Pileus, Wolfskin, Samnite }
    //   Oval: the Republic's curved oval scutum with spine and spindle boss. Rect: the Empire's curved rectangular scutum.
    //   CelticOval: the Gauls' tall flat shield with spine and strip boss. Aspis: the hoplite's dished round shield.
    //   Caetra: the small round Iberian (and Numidian) buckler.
    //   Parma: the veles' round shield, about three feet across (Polybius 6.22).
    public enum ShieldKind { None, Oval, Rect, Round, Kite, CelticOval, Aspis, Caetra, Parma }
    //   Gladius: the gladius hispaniensis, waisted with a long point. LongSword: the medieval cross-hilted sword.
    //   CelticSword: the long La Tene slashing sword with a bell guard and a rounded tip. Falcata: the curved Iberian blade.
    //   Falx: the Dacian two-handed polearm, a long haft with an inward-curved cutting blade.
    //   Shovel, Chisel, RockHammer, Tongs, Bellows: the diggers', stonecutters' and smiths' tools (Rts/UnitArt.ToolProps.cs; the bellows is a placeholder).
    //   Sickle and Basket: the reaper's iron sickle and the gatherer's wicker basket, tools of the working people.
    //   None: empty hands. Capsa: the medicus' leather case of salves and dressings, hung from his hand by its strap. Crook: the druid's staff with a curled head. Rod: the serpent-wound rod of Eshmun, whom the Greeks called Asklepios. SunStaff: the Dacian
    //   healer-priest's staff, a sun-disc on its top. None of them is a weapon: the men who carry them do not fight (see Rts/Healing.cs).
    public enum WeaponKind { Gladius, Spear, LongSword, Axe, Bow, Sling, Javelin, Crossbow, Pick, CelticSword, Falcata, Falx, Hammer, Sickle, Basket, None, Crook, Rod, SunStaff, Capsa, Bucket, BucketFull, Shovel, Chisel, RockHammer, Tongs, Bellows, Signum, Draco, Cornu, Carnyx, Salpinx }
    public enum SiegeKind { None, Ram, Catapult }
    public enum ProjectileKind { Arrow, Javelin, Stone, Bolt, Torch }          // (Torch: a soldier's or the leader's lit torch, Combat/Projectile.Torch.cs; 4 on the host's arrow event)
    public enum AnimalKind { None, Wolf, Boar, Bear }

    // Troops raised by the people of a village that has been won over, not by any faction.
    public enum AuxKind { Hunter, Woodsman, Levy, Slinger, Sapper, Sellsword, Rider }
}
