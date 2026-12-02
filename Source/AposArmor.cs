using UnityEngine;

// Combat armor (Weapon Mastery 2.1, docs/WeaponIdeas.md): a separate pool filled by melee minor skills
// (knife B10, club B10, sledge A10, spear A10, knuckles A10, baton A10). Zombie hits take it before health.
// - the cap is 50% of the armor rating you wear (the sum of PhysicalDamageResist, what the character window shows);
// - it never drains out of combat; it is kept in the player cvar aposArmor (saved with the player);
// - only hits from enemies (EntityEnemy) are absorbed: bleeding, fire, falls and the like go past it;
// - the bar is drawn by us (IMGUI) above the toolbelt, independent of the health bars, so custom HUD mods do not break it
//   (aposhud armor on|off, aposhud armor y N moves it up / down).
public static class AposArmor
{
    public const string Cvar = "aposArmor";
    public const float Share = 0.5f;

    static float flashUntil;

    // the cap comes from the worn pieces only (their armor with quality and mods), summed again only when the
    // equipment changes (Equipment.OnChanged), plus a safety refresh every 30 s. Reading the player's whole
    // PhysicalDamageResist goes through every buff and perk and made the game stutter, even once a second.
    static float cachedMax, maxAt = -100f;
    static EntityPlayerLocal cachedFor;
    static bool dirty = true;

    static void OnEquipmentChanged() { dirty = true; }

    public static float Max(EntityPlayerLocal p)
    {
        if (p == null || p.equipment == null) return 0f;
        if (p != cachedFor)
        {
            if (cachedFor != null && cachedFor.equipment != null) cachedFor.equipment.OnChanged -= OnEquipmentChanged;
            cachedFor = p;
            p.equipment.OnChanged += OnEquipmentChanged;
            dirty = true;
        }
        if (dirty || Time.time - maxAt >= 30f)
        {
            dirty = false;
            maxAt = Time.time;
            float rating = 0f;
            for (int i = 0; i < p.equipment.GetSlotCount(); i++)
            {
                ItemValue iv = p.equipment.GetSlotItem(i);
                if (iv == null || iv.IsEmpty()) continue;
                rating += EffectManager.GetValue(PassiveEffects.PhysicalDamageResist, iv, 0f, null);
            }
            cachedMax = Mathf.Max(0f, rating * Share);
        }
        return cachedMax;
    }

    public static float Value(EntityPlayerLocal p)
    {
        return p != null && p.Buffs != null ? p.Buffs.GetCustomVar(Cvar) : 0f;
    }

    // a melee minor skill fills the pool (capped by your armor rating)
    public static void Add(EntityPlayerLocal p, float amount)
    {
        if (p == null || p.Buffs == null || amount <= 0f) return;
        float max = Max(p);
        float v = Mathf.Min(max, Value(p) + amount);
        if (v != Value(p)) p.Buffs.SetCustomVar(Cvar, v);
    }

    // AposMastery.PlayerIncoming: an enemy's hit takes the armor first, the rest goes to health
    public static int Absorb(EntityPlayerLocal p, EntityAlive attacker, int strength)
    {
        if (p == null || strength <= 0 || !(attacker is EntityEnemy)) return strength;
        float v = Value(p);
        if (v < 1f) return strength;
        int take = Mathf.Min(strength, Mathf.FloorToInt(v));
        p.Buffs.SetCustomVar(Cvar, v - take);
        flashUntil = Time.time + 0.15f;
        return strength - take;
    }

    // the armor above the cap (you took a piece off) melts down to it; death clears it
    public static void Tick(EntityPlayerLocal p)
    {
        if (p == null || p.Buffs == null) return;
        float v = Value(p);
        if (v <= 0f) return;
        if (p.IsDead()) { p.Buffs.SetCustomVar(Cvar, 0f); return; }
        float max = Max(p);
        if (v > max) p.Buffs.SetCustomVar(Cvar, max);
    }

    // does the held weapon's class have a learned armor skill? then the bar shows even when empty
    static bool Feeds(EntityPlayerLocal p)
    {
        int cls = AposMastery.HeldClass;
        return cls >= 0 && (AposMastery.Rank(cls, "A10") > 0 || AposMastery.Rank(cls, "B10") > 0);
    }

    static Texture2D white;
    static GUIStyle numStyle;
    static string text;
    static int textV = -1, textMax = -1;
    static readonly Color Steel = new Color(0.56f, 0.64f, 0.72f), Empty = new Color(0.56f, 0.64f, 0.72f, 0.14f);

    // a thin segmented bar (10 armor per segment) with the number, centred above the toolbelt
    public static void Draw(EntityPlayerLocal p)
    {
        if (p == null || !AposSettings.ArmorBar) return;
        float v = Value(p), max = Max(p);
        if (max < 1f || (v < 1f && !Feeds(p))) return;
        LocalPlayerUI ui = LocalPlayerUI.GetUIForPlayer(p);
        if (ui == null || ui.windowManager == null || ui.windowManager.IsModalWindowOpen() || !ui.windowManager.IsHUDEnabled()) return;
        if (white == null)
        {
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
        }
        float k = Screen.height / 1080f;
        if (numStyle == null) numStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        int fs = Mathf.Max(8, Mathf.RoundToInt(17f * k));
        if (numStyle.fontSize != fs) numStyle.fontSize = fs;   // a new size rebuilds the font texture: only when it changes

        // the toolbelt is 753 wide, its top 84 above the bottom edge (XUi units, 1080 high)
        float barW = 380f * k, barH = 9f * k, numW = 70f * k;
        float x = Screen.width / 2f - (barW + numW) / 2f;
        float y = Screen.height - (100f + AposSettings.ArmorY) * k - barH;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x - 2f * k, y - 2f * k, barW + 4f * k, barH + 4f * k), white);
        bool flash = Time.time < flashUntil;
        int segs = Mathf.CeilToInt(max / 10f);
        float gap = 2f * k, unit = (barW - gap * (segs - 1)) / max;
        float sx = x;
        for (int i = 0; i < segs; i++)
        {
            float lo = i * 10f, hi = Mathf.Min(max, lo + 10f), w = (hi - lo) * unit;
            GUI.color = Empty;
            GUI.DrawTexture(new Rect(sx, y, w, barH), white);
            float fill = Mathf.Clamp01((v - lo) / (hi - lo));
            if (fill > 0f)
            {
                GUI.color = flash ? Color.white : Steel;
                GUI.DrawTexture(new Rect(sx, y, w * fill, barH), white);
            }
            sx += w + gap;
        }
        GUI.color = new Color(0.88f, 0.91f, 0.94f);
        // the text is built only when the numbers change (no new string every frame)
        int iv = Mathf.FloorToInt(v), im = Mathf.FloorToInt(max);
        if (iv != textV || im != textMax || text == null) { textV = iv; textMax = im; text = iv + " / " + im; }
        GUI.Label(new Rect(x + barW, y - 8f * k, numW, barH + 16f * k), text, numStyle);
        GUI.color = old;
    }
}
