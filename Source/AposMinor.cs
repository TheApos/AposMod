using System.Collections.Generic;
using UnityEngine;

// Minor skills of Weapon Mastery 2.1 (docs/WeaponIdeas.md, approved in docs/MasteryPrototype.html): small generic bonuses
// inside the branches, ids A9 / B9 in every tree (2 ranks). The generic ones live here; those that need a class's own
// state are in the class files:
// - knife B10 / club B10 / sledge A10 / spear A10 / knuckles A10 / baton A10 fill the combat armor (AposArmor.cs);
// - MG A9 (longer suppression) AposMG.cs, bow A9 (stamina per splinter target) AposBowTree.cs,
//   crossbow B9 (heal per mine kill) AposCrossbow.cs, club A9 (stunned zombies hit you softer) AposClub.cs.
public static class AposMinor
{
    static int R(int cls, string id) { return AposMastery.Rank(cls, id); }

    // ===== while the class is held: stats read by buffAposMastery (buffs.xml) =====
    static readonly float[] Move = { 0f, 0.03f, 0.08f };       // pistol B9, crossbow A9, knife A9, club B9
    static readonly float[] Block = { 0f, 0.7f, 1.5f };        // sledge A9 Demolition: blocks only
    static readonly float[] Stagger = { 0f, 0.2f, 0.5f };      // knuckles A9 Firm Stance

    public static void Tick(EntityPlayerLocal p, int cls)
    {
        if (p == null || cls < 0) return;
        string move = cls == AposMastery.Pistols ? "B9" : cls == AposMastery.Crossbows ? "A9"
            : cls == AposMastery.Blades ? "A9" : cls == AposMastery.Clubs ? "B9" : null;
        if (move != null && R(cls, move) > 0) AposMastery.SetStat(AposMastery.StatMove, Move[R(cls, move)]);
        if (cls == AposMastery.Sledges && R(cls, "A9") > 0) AposMastery.SetStat(AposMastery.StatBlock, Block[R(cls, "A9")]);
        if (cls == AposMastery.Knuckles && R(cls, "A9") > 0) AposMastery.SetStat(AposMastery.StatStagger, Stagger[R(cls, "A9")]);
    }

    // ===== your hits: armor piercing, damage to elites =====
    static readonly float[] Pierce = { 0f, 0.1f, 0.25f };      // shotgun A9 (slugs), rifle A9, bow B9 (full draw), knife B9
    static readonly float[] PierceSpear = { 0f, 0.2f, 0.5f };  // spear A9
    static readonly float[] PierceSledge = { 0f, 0.3f, 1f };   // sledge B9
    static readonly float[] Giant = { 0f, 0.5f, 1.5f };        // baton B9 Giant Slayer

    public static int ModifyHit(EntityPlayerLocal p, EntityAlive target, int strength, int cls)
    {
        if (p == null || target == null || strength <= 0) return strength;
        float ignore = 0f;
        if (cls == AposMastery.Shotguns && AposShotgun.SlugLoaded(p)) ignore = Pierce[R(cls, "A9")];
        else if (cls == AposMastery.Rifles) ignore = Pierce[R(cls, "A9")];
        else if (cls == AposMastery.Bows && AposBowTree.FullShot()) ignore = Pierce[R(cls, "B9")];
        else if (cls == AposMastery.Blades) ignore = Pierce[R(cls, "B9")];
        else if (cls == AposMastery.Spears) ignore = PierceSpear[R(cls, "A9")];
        else if (cls == AposMastery.Sledges) ignore = PierceSledge[R(cls, "B9")];
        float mult = 1f;
        if (ignore > 0f) mult *= ArmorPierce(target, ignore);
        if (cls == AposMastery.Batons && R(cls, "B9") > 0 && AposElites.IsElite(target)) mult *= 1f + Giant[R(cls, "B9")];
        return mult == 1f ? strength : Mathf.Max(1, Mathf.RoundToInt(strength * mult));
    }

    // how much more a hit deals when a share of the zombie's physical armor is ignored
    public static float ArmorPierce(EntityAlive e, float share)
    {
        float armor = Mathf.Clamp(EffectManager.GetValue(PassiveEffects.PhysicalDamageResist, null, 0f, e) / 100f, 0f, 0.9f);
        if (armor <= 0f) return 1f;
        return (1f - armor * (1f - Mathf.Clamp01(share))) / (1f - armor);
    }

    // ===== after your hit: healing =====
    static readonly float[] HeadKillHeal = { 0f, 4f, 10f };    // pistol A9 Trophy
    static readonly float[] PelletHeal = { 0f, 0.2f, 0.5f };   // shotgun B9 Grit: per zombie hit by a shot
    static readonly float[] LimbHeal = { 0f, 2f, 5f };         // MG B9 Battle High: per torn-off limb
    static readonly float[] Leech = { 0f, 0.02f, 0.05f };      // spear B9 Thirsty Tip: share of the damage
    static readonly Dictionary<int, float> shotHit = new Dictionary<int, float>();
    static float healBank;

    public static void AfterHit(EntityPlayerLocal p, EntityAlive target, DamageResponse response, int dealt, int cls)
    {
        if (p == null || target == null) return;
        if (cls == AposMastery.Pistols && R(cls, "A9") > 0 && response.Fatal && (response.HitBodyPart & EnumBodyPartHit.Head) != 0)
            Heal(p, HeadKillHeal[R(cls, "A9")]);
        if (cls == AposMastery.Shotguns && R(cls, "B9") > 0)
        {
            // pellets of one shot land together: a zombie counts once per shot
            float at;
            if (!shotHit.TryGetValue(target.entityId, out at) || Time.time - at > 0.2f) Heal(p, PelletHeal[R(cls, "B9")]);
            shotHit[target.entityId] = Time.time;
            if (shotHit.Count > 64) shotHit.Clear();
        }
        if (cls == AposMastery.MG && R(cls, "B9") > 0 && response.Dismember) Heal(p, LimbHeal[R(cls, "B9")]);
        if (cls == AposMastery.Spears && R(cls, "B9") > 0 && dealt > 0) Heal(p, dealt * Leech[R(cls, "B9")]);
    }

    // small heals add up until there is a whole point
    public static void Heal(EntityPlayerLocal p, float hp)
    {
        if (p == null || p.IsDead() || hp <= 0f) return;
        healBank += hp;
        int whole = Mathf.FloorToInt(healBank);
        if (whole <= 0) return;
        healBank -= whole;
        p.AddHealth(whole);
    }

    // ===== a kill with the held weapon (AposMastery.CountKill: splash and burning kills count too) =====
    static readonly float[] Scavenger = { 0f, 0.1f, 0.25f };   // rifle B9: a round back into the magazine
    static readonly float[] KillStamina = { 0f, 5f, 12f };     // knuckles B9 Second Breath
    static readonly float[] KillHeal = { 0f, 4f, 10f };        // baton A9 Life Spark
    static readonly float[] RageArmor = { 0f, 4f, 10f };       // club B10 Rage Plating

    public static void OnKill(EntityPlayerLocal p, EntityAlive target, int cls)
    {
        if (p == null) return;
        if (cls == AposMastery.Rifles && R(cls, "B9") > 0 && Random.value < Scavenger[R(cls, "B9")]) AposAmmo.LoadRounds(p, 1);
        if (cls == AposMastery.Knuckles && R(cls, "B9") > 0) p.AddStamina(KillStamina[R(cls, "B9")]);
        if (cls == AposMastery.Batons && R(cls, "A9") > 0) Heal(p, KillHeal[R(cls, "A9")]);
        if (cls == AposMastery.Clubs && R(cls, "B10") > 0) AposArmor.Add(p, RageArmor[R(cls, "B10")]);
    }

    // ===== hits on you =====
    static readonly float[] Ringing = { 0f, 0.15f, 0.35f };    // club A9 Ringing Ears
    static readonly Dictionary<int, float> ringingUntil = new Dictionary<int, float>();

    // AposClub.Stun: this zombie hits you softer until the stun ends + 3 s
    public static void Rung(EntityAlive e, float stun)
    {
        if (e == null || R(AposMastery.Clubs, "A9") <= 0) return;
        ringingUntil[e.entityId] = Time.time + stun + 3f;
        if (ringingUntil.Count > 128) ringingUntil.Clear();
    }

    public static int Incoming(EntityPlayerLocal p, EntityAlive attacker, int strength)
    {
        float until;
        if (attacker == null || strength <= 0 || !ringingUntil.TryGetValue(attacker.entityId, out until)) return strength;
        if (Time.time > until) { ringingUntil.Remove(attacker.entityId); return strength; }
        return Mathf.Max(0, Mathf.RoundToInt(strength * (1f - Ringing[R(AposMastery.Clubs, "A9")])));
    }
}
