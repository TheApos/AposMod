// Bows "Splinter": an arrow hit sets aposSplinterN (fragments) and aposSplinterDmg (negative HP) on the zombie it
// hit (items.xml). Each fragment flies to one of the nearest other zombies within 5 m and deals that damage or half of
// the arrow's hit (whichever is bigger) through buffAposSplash (which reads aposSplashDmg on its owner).
// More Archery levels = more fragments.
// Also the Explosion reaction: buffs.xml sets aposExplodeReq, the damage is a share of the last hit (aposHitDmg).
using System.Collections.Generic;
using UnityEngine;

public class AposSplinter : MonoBehaviour
{
    const float Range = 80f;
    const float SplinterRadius = 5f;
    const float SplinterShare = 0.5f;
    const float SplinterCap = 300f; // a sneak-attack arrow must not turn every fragment into a one-shot
    const string CountVar = "aposSplinterN";
    const string DamageVar = "aposSplinterDmg";
    const string ExplodeVar = "aposExplodeReq";
    const float ExplodeShare = 0.5f;
    const float ExplodeMin = 60f;
    const float ExplodeRadius = 4f;
    const string MolotovVar = "aposMolotovTicks";
    const float MolotovShare = 0.04f;
    const float MolotovMin = 15f;

    readonly List<EntityAlive> near = new List<EntityAlive>();

    void Update()
    {
        long t = AposProf.Start();
        try { UpdateBody(); }
        finally { AposProf.Stop("AposSplinter.Update", t); }
    }

    void UpdateBody()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.World == null) return;
        AposSplash.ProcessXml(gm.World); // Ricochet and other XML area damage
        EntityPlayerLocal player = gm.World.GetPrimaryPlayer();
        if (player == null)
        {
            AposReactions.Clear();
            return;
        }

        List<Entity> list = gm.World.Entities.list;
        for (int i = 0; i < list.Count; i++)
        {
            EntityAlive hit = list[i] as EntityAlive;
            if (hit == null || hit is EntityPlayer) continue;
            if ((hit.position - player.position).sqrMagnitude > Range * Range) continue;
            AposReactions.Watch(hit, player); // Confusion / Miasma for the reaction feed

            // Explosion reaction (fire + acid, buffAposElementCheck): 50% of the last hit, at least 60,
            // to the zombie and everyone within 4 m
            if (hit.Buffs.GetCustomVar(ExplodeVar) > 0f)
            {
                hit.Buffs.SetCustomVar(ExplodeVar, 0f);
                float blast = -Mathf.Max(ExplodeMin, hit.Buffs.GetCustomVar("aposHitDmg") * ExplodeShare);
                int by = HitBy(hit);
                Debug.Log("[AposMod] Explosion reaction on " + hit.EntityName + " (" + hit.entityId + "): fire " + Source(hit, FireBuffs)
                    + ", acid " + Source(hit, new[] { "buffAposCorroded" }) + ", blast " + Mathf.RoundToInt(-blast));
                // copy: dealing damage can change the shared list
                EntityAlive[] around = Near(list, hit, ExplodeRadius).ToArray();
                if (AposReactions.Mine(hit, player)) AposReactions.Add(AposReactions.Explosion, Mathf.RoundToInt(-blast), around.Length + 1);
                foreach (EntityAlive e in around) Splash(e, blast, by, EnumDamageTypes.Heat);
                Splash(hit, blast, by, EnumDamageTypes.Heat);
            }

            // Molotov burn (buffs.xml counts the buff's 1 s updates): 4% of max health per tick, at least 15
            int ticks = (int)hit.Buffs.GetCustomVar(MolotovVar);
            if (ticks > 0)
            {
                hit.Buffs.SetCustomVar(MolotovVar, 0f);
                Splash(hit, -ticks * Mathf.Max(MolotovMin, hit.GetMaxHealth() * MolotovShare), HitBy(hit), EnumDamageTypes.Heat);
                if (hit.IsDead()) continue;
            }

            int fragments = (int)hit.Buffs.GetCustomVar(CountVar);
            if (fragments <= 0) continue;

            // a fragment deals the flat value from items.xml or half of the arrow's hit (aposHitDmg, AposCombat.cs)
            float share = Mathf.Min(SplinterCap, hit.Buffs.GetCustomVar("aposHitDmg") * SplinterShare);
            float damage = Mathf.Min(hit.Buffs.GetCustomVar(DamageVar), -share);
            hit.Buffs.SetCustomVar(CountVar, 0f);
            Scatter(list, hit, fragments, damage);
        }
    }

    void OnGUI()
    {
        long t = AposProf.Start();
        try { OnGUIBody(); }
        finally { AposProf.Stop("AposSplinter.OnGUI", t); }
    }

    void OnGUIBody()
    {
        if (Event.current.type == EventType.Repaint) AposReactions.Draw();
    }

    void Scatter(List<Entity> list, EntityAlive hit, int fragments, float damage)
    {
        List<EntityAlive> sorted = Near(list, hit, SplinterRadius);
        sorted.Sort((a, b) => (a.position - hit.position).sqrMagnitude.CompareTo((b.position - hit.position).sqrMagnitude));

        int n = Mathf.Min(fragments, sorted.Count);
        EntityAlive[] targets = sorted.GetRange(0, n).ToArray(); // dealing damage can change the shared list
        int by = HitBy(hit);
        for (int i = 0; i < n; i++) Splash(targets[i], damage, by, EnumDamageTypes.Piercing);
    }

    // the player whose hit started it (AposCombat.cs sets aposHitBy), so kills give XP
    static int HitBy(EntityAlive hit)
    {
        float id = hit.Buffs.GetCustomVar("aposHitBy");
        return id > 0f ? (int)id : -1;
    }

    List<EntityAlive> Near(List<Entity> list, EntityAlive center, float radius)
    {
        near.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            EntityAlive e = list[i] as EntityAlive;
            if (e == null || e == center || e is EntityPlayer || e.IsDead()) continue;
            if ((e.position - center.position).sqrMagnitude > radius * radius) continue;
            near.Add(e);
        }
        return near;
    }

    static void Splash(EntityAlive e, float damage, int attackerId, EnumDamageTypes type)
    {
        AposSplash.Deal(e, Mathf.RoundToInt(-damage), attackerId, type);
    }

    static readonly string[] FireBuffs = { "buffBurningElement", "buffBurningFlamingArrow", "buffBurningMolotov" };

    // for the log: which of the buffs the zombie has and who put it there
    static string Source(EntityAlive e, string[] buffs)
    {
        foreach (string name in buffs)
        {
            BuffValue b = e.Buffs.GetBuff(name);
            if (b == null) continue;
            Entity from = GameManager.Instance.World.GetEntity(b.InstigatorId);
            return name + " from " + (from != null ? from.GetDebugName() + " (" + b.InstigatorId + ")" : "id " + b.InstigatorId);
        }
        return "none";
    }
}
