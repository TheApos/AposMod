// Hit effects that need the real damage of a hit (Harmony on EntityAlive.damageEntityLocal, runs on the server):
// - Leech affix: heals the attacker by a part of the damage dealt
// - Siphoning Strikes: melee hits heal 4/8/12/16/20% of the damage dealt (instead of the vanilla kill heal)
// - Strength 10 "Overkill": damage beyond a killing blow with a Strength weapon hits the nearest zombie within 4 m
// - Penetrator 5 "Shrapnel": armor-piercing hits deal 40% of the damage to every zombie within 3 m of the target
// - Boomstick 5 "Pump Action": a shotgun kill loads 2 shells into the magazine
// - Demolitions Expert 5 "Chain Reaction": an explosive kill blows the zombie up (250 or 50% of the hit within 4 m)
// - Advanced Engineering 5 "Overclock": your traps and turret blocks deal +50%
// - Strength Mastery 5 "Crippling Blows": the flagged target becomes a crawler
// - Fortitude Mastery 5 "Second Wind" (damage to the player)
// Extra damage is real damage in the player's name (AposSplash.Deal), so kills give XP and count for quests.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

public static class AposCombat
{
    const float OverkillRadius = 4f;
    const float ShrapnelRadius = 3f;
    const float ShrapnelShare = 0.4f;
    const float OverclockShare = 0.5f;
    const float ChainRadius = 4f;
    const int ChainDamage = 250;
    const float SiphonShare = 0.04f;
    const float LeechCap = 0.3f; // all life steal together (affix + weapon + Siphoning Strikes + mastery)
    const float ChainShare = 0.5f;

    static readonly FastTags<TagGroup.Global> StrengthTag = FastTags<TagGroup.Global>.Parse("attStrength");
    static readonly FastTags<TagGroup.Global> ShotgunTag = FastTags<TagGroup.Global>.Parse("shotgun");
    static readonly FastTags<TagGroup.Global> DemolitionsTag = FastTags<TagGroup.Global>.Parse("perkDemolitionsExpert");
    static readonly FastTags<TagGroup.Global> AmmoTag = FastTags<TagGroup.Global>.Parse("ammo");
    static readonly FastTags<TagGroup.Global> MolotovTag = FastTags<TagGroup.Global>.Parse("molotov");
    static readonly FastTags<TagGroup.Global> MeleeTag = FastTags<TagGroup.Global>.Parse("melee");

    public static void OnDamaged(EntityAlive target, DamageSource source, ref DamageResponse response, int healthBefore)
    {
        if (target == null || source == null) return;
        World world = GameManager.Instance.World;
        if (world == null) return;
        if (target is EntityPlayer)
        {
            if (!response.Fatal) SecondWind(target as EntityPlayer, healthBefore - response.Strength);
            if (target is EntityPlayerLocal) AposKnuckles.Taken(target as EntityPlayerLocal, world.GetEntity(source.getEntityId()) as EntityAlive, Math.Min(response.Strength, healthBefore));
            // Vampire elite heals by half the damage it deals
            EntityAlive biter = world.GetEntity(source.getEntityId()) as EntityAlive;
            if (biter != null && !biter.IsDead() && AposElites.IsElite(biter) && AposElites.Has(biter, "Vampire"))
            {
                biter.AddHealth(Mathf.Max(1, Math.Min(response.Strength, healthBefore) / 2));
            }
            return;
        }

        int dealt = Math.Min(response.Strength, healthBefore);
        if (dealt <= 0) return;
        AposElites.NoteDamaged(target); // Regenerator elites wait 3 s after damage

        // area damage from our own effects: only the kill counts, no leech and no chained splashes
        if (AposSplash.Depth > 0)
        {
            if (response.Fatal) AposMastery.CountKill(world.GetEntity(source.getEntityId()) as EntityPlayer, target);
            return;
        }

        // traps and turret blocks: the damage carries the block position and its owner
        if (source.BlockPosition != Vector3i.zero)
        {
            EntityPlayer owner = world.GetEntity(source.CreatorEntityId) as EntityPlayer ?? world.GetEntity(source.ownerEntityId) as EntityPlayer;
            if (owner != null && AposAffixes.Level(owner, "perkAdvancedEngineering") >= 5)
            {
                Splash(target, Mathf.RoundToInt(dealt * OverclockShare), owner.entityId); // Overclock
            }
            return;
        }

        EntityPlayer attacker = world.GetEntity(source.getEntityId()) as EntityPlayer;
        if (attacker == null) return;

        // the last hit's damage: elemental ticks and the Explosion reaction scale with it (buffs.xml);
        // the full Preacher set makes elements +50% (+5% per forge tier above 6) and reactions recharge in 1.5 s
        bool preacher = attacker.Buffs.HasBuff("buffPreacherSetBonus");
        float elemMult = preacher ? 1.5f + attacker.Buffs.GetCustomVar("aposSetExtra5") : 1f;
        target.Buffs.SetCustomVar("aposHitDmg", response.Strength * elemMult);
        target.Buffs.SetCustomVar("aposPreacher", preacher ? 1f : 0f);
        target.Buffs.SetCustomVar("aposHitBy", attacker.entityId); // splinters and reactions deal damage in this name
        AposSplash.LastHit[attacker.entityId] = response.Strength; // XML area damage can be a share of it (aposSplashPct)

        // Strength Mastery 5 "Crippling Blows": a club/sledge power hit flagged the target (progression.xml)
        if (!response.Fatal && target.Buffs.GetCustomVar("aposCripple") > 0f)
        {
            target.Buffs.SetCustomVar("aposCripple", 0f);
            response.TurnIntoCrawler = true;
        }
        ItemValue weapon = source.AttackingItem;
        if (weapon == null || weapon.IsEmpty()) weapon = attacker.inventory.holdingItemItemValue;
        ItemClass weaponClass = weapon != null ? weapon.ItemClass : null;

        float leech = AposAffixes.StatFraction(weapon, PassiveEffects.HealthSteal);
        if (weaponClass != null && weaponClass.Properties.Contains("AposLeech")) leech += weaponClass.Properties.GetFloat("AposLeech");
        // Siphoning Strikes: every melee weapon hit heals 4% of the damage per perk level
        if (weaponClass != null && weaponClass.ItemTags.Test_AnySet(MeleeTag) && AposShadow.IsWeaponHit(source))
        {
            leech += SiphonShare * AposAffixes.Level(attacker, "perkSiphoningStrikes");
        }
        // Weapon Mastery: hit nodes and kill progress (AposMastery.cs)
        leech += AposMastery.AfterHit(attacker, target, source, response, dealt);
        if (AposMastery.TakeDismember() && !response.Fatal) response.Dismember = true; // mastery: shotgun / MG Shred
        if (response.Fatal) AposMastery.CountKill(attacker, target);
        if (response.Fatal && AposSplash.IsLocal(attacker.entityId)) AposCrossbow.OnMarkedKill(attacker as EntityPlayerLocal, target);
        if (leech > 0f)
        {
            int heal = Mathf.Max(1, Mathf.RoundToInt(dealt * Mathf.Min(leech, LeechCap)));
            attacker.AddHealth(heal);
        }

        if (response.Fatal && weaponClass != null)
        {
            int excess = response.Strength - healthBefore;
            if (excess > 0 && weaponClass.ItemTags.Test_AnySet(StrengthTag) && AposAffixes.Level(attacker, "attStrength") >= 10)
            {
                EntityAlive next = Nearest(world, target, OverkillRadius);
                if (next != null)
                {
                    if (AposSplash.IsLocal(attacker.entityId)) AposReactions.Add(AposReactions.Overkill, excess, 1);
                    Splash(next, excess, attacker.entityId);
                }
            }
            // Demolitions Expert 5 "Chain Reaction": a zombie killed by your explosive blows up too
            if (IsExplosive(weaponClass) && AposAffixes.Level(attacker, "perkDemolitionsExpert") >= 5)
            {
                AposCompat.AddBuff(target.Buffs, "buffAposChainBlast"); // visual only
                int blast = Mathf.Max(ChainDamage, Mathf.RoundToInt(response.Strength * ChainShare));
                List<EntityAlive> hit = new List<EntityAlive>(Around(world, target, ChainRadius));
                if (hit.Count > 0 && AposSplash.IsLocal(attacker.entityId)) AposReactions.Add(AposReactions.ChainReaction, blast, hit.Count);
                foreach (EntityAlive e in hit) Splash(e, blast, attacker.entityId);
            }
        }

        if (AposAffixes.Level(attacker, "perkPenetrator") >= 5 && IsArmorPiercing(source.AttackingItem, attacker))
        {
            int share = Mathf.RoundToInt(dealt * ShrapnelShare);
            if (share > 0)
            {
                List<EntityAlive> hit = new List<EntityAlive>(Around(world, target, ShrapnelRadius));
                if (hit.Count > 0 && AposSplash.IsLocal(attacker.entityId)) AposReactions.Add(AposReactions.Shrapnel, share, hit.Count);
                foreach (EntityAlive e in hit) Splash(e, share, attacker.entityId);
            }
        }
    }

    static bool IsExplosive(ItemClass ic)
    {
        // rockets, grenades, pipe bombs, exploding arrows arrive as the ammo item; molotov fire does not count
        return ic.ItemTags.Test_AnySet(DemolitionsTag) && ic.ItemTags.Test_AnySet(AmmoTag) && !ic.ItemTags.Test_AnySet(MolotovTag);
    }

    // Fortitude Mastery 5 "Second Wind": once per 5 minutes, dropping below 20% health heals 70% of max health
    static void SecondWind(EntityPlayer player, int healthAfter)
    {
        if (AposAffixes.Level(player, "perkFortitudeMastery") < 5 || player.Buffs.HasBuff("buffAposSecondWindCD")) return;
        float max = player.Stats.Health.Max;
        if (healthAfter <= 0 || healthAfter >= max * 0.2f) return;
        player.AddHealth(Mathf.RoundToInt(max * 0.7f));
        AposCompat.AddBuff(player.Buffs, "buffAposSecondWindCD");
    }

    static bool IsArmorPiercing(ItemValue attacking, EntityPlayer attacker)
    {
        // arrows and bolts arrive as the ammo item, bullets as the weapon with its loaded ammo
        if (attacking != null && attacking.ItemClass != null && IsApAmmo(attacking.ItemClass.Name)) return true;
        ItemClass held = attacker.inventory.holdingItem;
        ItemActionAttack attack = (held != null && held.Actions != null && held.Actions.Length > 0) ? held.Actions[0] as ItemActionAttack : null;
        if (attack == null || attack.MagazineItemNames == null || attack.MagazineItemNames.Length == 0) return false;
        int index = attacker.inventory.holdingItemItemValue.SelectedAmmoTypeIndex;
        if (index < 0 || index >= attack.MagazineItemNames.Length) index = 0;
        return IsApAmmo(attack.MagazineItemNames[index]);
    }

    static bool IsApAmmo(string name)
    {
        return name.StartsWith("ammo") && name.EndsWith("AP");
    }

    static void Splash(EntityAlive e, int damage, int attackerId)
    {
        AposSplash.Deal(e, damage, attackerId, EnumDamageTypes.Piercing);
    }

    // damage to every zombie within the radius of the center (not the center itself)
    public static void SplashAround(EntityAlive center, float radius, int damage, int attackerId)
    {
        World world = GameManager.Instance.World;
        if (world == null) return;
        foreach (EntityAlive e in Around(world, center, radius)) Splash(e, damage, attackerId);
    }

    static IEnumerable<EntityAlive> Around(World world, EntityAlive center, float radius)
    {
        List<Entity> list = world.Entities.list;
        for (int i = 0; i < list.Count; i++)
        {
            EntityAlive e = list[i] as EntityAlive;
            if (e == null || e == center || e is EntityPlayer || e.IsDead()) continue;
            if ((e.position - center.position).sqrMagnitude <= radius * radius) yield return e;
        }
    }

    static EntityAlive Nearest(World world, EntityAlive center, float radius)
    {
        EntityAlive best = null;
        float bestDist = float.MaxValue;
        foreach (EntityAlive e in Around(world, center, radius))
        {
            float d = (e.position - center.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = e; }
        }
        return best;
    }
}

[HarmonyPatch(typeof(EntityAlive), "damageEntityLocal")]
public static class AposCombatDamagePatch
{
    static void Prefix(EntityAlive __instance, DamageSource _damageSource, ref int _strength, out int __state)
    {
        __state = __instance.Health;
        // Armored elite: half damage except headshots
        if (_damageSource != null && AposElites.IsElite(__instance) && AposElites.Has(__instance, "Armored")
            && (_damageSource.GetEntityDamageBodyPart(__instance) & EnumBodyPartHit.Head) == 0)
        {
            _strength = Mathf.Max(1, _strength / 2);
        }
        // From the Shadows 5 "Shadow Strike": x2 from the Shadow (AposShadow.cs)
        EntityPlayer attacker = _damageSource != null && GameManager.Instance.World != null
            ? GameManager.Instance.World.GetEntity(_damageSource.getEntityId()) as EntityPlayer : null;
        if (attacker != null && attacker != __instance && AposSplash.Depth == 0)
        {
            _strength = AposShadow.OnPlayerHit(attacker, __instance, _damageSource, _strength);
            _strength = AposMastery.ModifyHit(attacker, __instance, _damageSource, _strength); // Weapon Mastery
        }
        // bow mastery "Hunter's Wound": +N% per wound to every attack of the local player (any weapon)
        if (_damageSource != null && __instance.Buffs != null && AposSplash.Depth == 0 && __instance.Buffs.HasBuff("buffAposWound")
            && AposSplash.IsLocal(_damageSource.getEntityId()))
        {
            _strength = Mathf.RoundToInt(_strength * (1f + __instance.Buffs.GetCustomVar("aposWoundDmg") * __instance.Buffs.GetCustomVar("aposWound")));
        }
        // crossbow mastery "Elemental Mark": elements on a marked zombie hit 50% harder
        if (_damageSource != null && __instance.Buffs != null && AposSplash.IsLocal(_damageSource.getEntityId()) && AposCrossbow.ElementBonus(__instance))
        {
            EnumDamageTypes dt = _damageSource.GetDamageType();
            if (dt == EnumDamageTypes.Heat || dt == EnumDamageTypes.Electrical || dt == EnumDamageTypes.Corrosive || dt == EnumDamageTypes.BloodLoss)
                _strength = Mathf.RoundToInt(_strength * 1.5f);
        }
        // club mastery "Concussion": a stunned zombie takes +50% from everything
        if (__instance.Buffs != null && __instance.Buffs.HasBuff("buffAposConcussed") && AposSplash.Depth == 0) _strength = Mathf.RoundToInt(_strength * 1.5f);
        // knife mastery "Open Wounds": your bleeding hits harder
        if (_damageSource != null && _damageSource.GetDamageType() == EnumDamageTypes.BloodLoss && AposSplash.IsLocal(_damageSource.getEntityId()))
            _strength = Mathf.RoundToInt(_strength * (1f + AposKnife.OpenWounds[AposKnife.R("A4")]));
        // club mastery "Berserk": the player takes +25% while holding a club
        if (__instance is EntityPlayerLocal && _damageSource != null)
            _strength = AposMastery.PlayerIncoming(__instance as EntityPlayerLocal, GameManager.Instance.World.GetEntity(_damageSource.getEntityId()) as EntityAlive, _strength);
        // baton mastery "Technician": your turrets and drone deal +200% to shocked zombies
        if (_damageSource != null && !(__instance is EntityPlayer) && __instance.Buffs != null && AposBaton.Technician() && AposBaton.Shocked(__instance))
        {
            Entity from = GameManager.Instance.World.GetEntity(_damageSource.getEntityId());
            if (_damageSource.BlockPosition != Vector3i.zero || from is EntityTurret || from is EntityDrone) _strength *= 3;
        }
        // shotgun mastery "Shattered": a zombie knocked down by a shotgun takes +50% from everyone, any weapon
        if (_damageSource != null && __instance.Buffs != null && __instance.Buffs.HasBuff("buffAposShattered") && AposSplash.Depth == 0)
        {
            _strength = Mathf.RoundToInt(_strength * 1.5f);
        }
    }

    static void Postfix(EntityAlive __instance, DamageSource _damageSource, ref DamageResponse __result, int __state)
    {
        try
        {
            AposCombat.OnDamaged(__instance, _damageSource, ref __result, __state);
            if (_damageSource != null)
            {
                AposShadow.AfterHit(GameManager.Instance.World.GetEntity(_damageSource.getEntityId()) as EntityPlayer, __instance, __result.Fatal);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[AposMod] Combat hook failed: " + e);
        }
    }
}

// Area damage from AposMod effects (splinters, Ricochet, reactions, Overkill...). It used to be ModifyStats Health:
// a zombie killed that way had no killer, so the player got no XP and no quest/challenge credit.
// Now it is a real hit in the attacker's name; Depth tells our own damage hook that this is such a hit.
public static class AposSplash
{
    public static int Depth;
    public static readonly Dictionary<int, int> LastHit = new Dictionary<int, int>(); // attacker id -> damage of the last weapon hit

    public static bool IsLocal(int entityId)
    {
        World world = GameManager.Instance.World;
        EntityPlayerLocal p = world != null ? world.GetPrimaryPlayer() : null;
        return p != null && p.entityId == entityId;
    }

    public static void Deal(EntityAlive target, int damage, int attackerId, EnumDamageTypes type)
    {
        if (target == null || damage <= 0 || target.IsDead()) return;
        Depth++;
        try
        {
            target.DamageEntity(new DamageSourceEntity(EnumDamageSource.External, type, attackerId), damage, false, 1f);
        }
        finally
        {
            Depth--;
        }
    }

    // XML effects still set aposSplashDmg (negative) and add buffAposSplash; the buff's instigator is the player
    // whose effect fired. Runs where the zombies live (single player / host / dedicated server).
    public static void ProcessXml(World world)
    {
        ConnectionManager cm = SingletonMonoBehaviour<ConnectionManager>.Instance;
        if (cm == null || !cm.IsServer) return;
        List<Entity> list = world.Entities.list;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            EntityAlive e = list[i] as EntityAlive;
            if (e == null || e is EntityPlayer) continue;
            float dmg = e.Buffs.GetCustomVar("aposSplashDmg");
            if (dmg >= 0f) continue;
            e.Buffs.SetCustomVar("aposSplashDmg", 0f);
            BuffValue b = e.Buffs.GetBuff("buffAposSplash");
            // aposSplashPct: the damage is that share of the attacker's last hit when it is more than the flat value
            float pct = e.Buffs.GetCustomVar("aposSplashPct");
            int last;
            if (pct > 0f)
            {
                e.Buffs.SetCustomVar("aposSplashPct", 0f);
                if (b != null && LastHit.TryGetValue(b.InstigatorId, out last)) dmg = Mathf.Min(dmg, -last * pct);
            }
            int instigator = b != null ? b.InstigatorId : -1;
            // aposSplashKind 1 = EMP (Intellect 10): shown in the reaction feed of the player who released it
            float kind = e.Buffs.GetCustomVar("aposSplashKind");
            if (kind > 0f)
            {
                e.Buffs.SetCustomVar("aposSplashKind", 0f);
                if (IsLocal(instigator)) AposReactions.Add(AposReactions.Emp, Mathf.RoundToInt(-dmg), 1);
            }
            Deal(e, Mathf.RoundToInt(-dmg), instigator, EnumDamageTypes.Piercing);
        }
    }
}