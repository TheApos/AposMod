using System;
using System.Reflection;
using UnityEngine;

// Calls into the game whose signature differs between game versions. C# bakes the full parameter list of a
// method into the DLL at compile time (optional parameters included), so a DLL built on one version throws
// MissingMethodException on another. These helpers find the method at runtime and fill the extra parameters
// with their defaults, so one AposMod.dll runs on V3.4 and V3.5.
public static class AposCompat
{
    // EntityBuffs.AddBuff: V3.4 (string, int, bool, bool, float); V3.5 added a 6th parameter, string _instigatorItemName
    static MethodInfo addBuff;
    static object[] addBuffDefaults;

    public static void AddBuff(EntityBuffs buffs, string name, int instigatorId = -1, bool netSync = true, bool fromElectrical = false, float duration = -1f)
    {
        if (buffs == null) return;
        if (addBuff == null) FindAddBuff();
        object[] args = (object[])addBuffDefaults.Clone();
        args[0] = name;
        if (args.Length > 1) args[1] = instigatorId;
        if (args.Length > 2) args[2] = netSync;
        if (args.Length > 3) args[3] = fromElectrical;
        if (args.Length > 4) args[4] = duration;
        try
        {
            addBuff.Invoke(buffs, args);
        }
        catch (TargetInvocationException ex)
        {
            // an error inside the game's AddBuff: report the real one, not the reflection wrapper
            throw ex.InnerException ?? ex;
        }
    }

    static void FindAddBuff()
    {
        foreach (MethodInfo m in typeof(EntityBuffs).GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (m.Name != "AddBuff") continue;
            ParameterInfo[] ps = m.GetParameters();
            if (ps.Length < 5 || ps[0].ParameterType != typeof(string) || ps[1].ParameterType != typeof(int)) continue;
            object[] defs = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].IsOptional && ps[i].DefaultValue != DBNull.Value && ps[i].DefaultValue != Missing.Value) defs[i] = ps[i].DefaultValue;
                else defs[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
            }
            addBuff = m;
            addBuffDefaults = defs;
            Debug.Log("[AposMod] EntityBuffs.AddBuff with " + ps.Length + " parameters");
            return;
        }
        throw new MissingMethodException("EntityBuffs", "AddBuff(string, int, ...)");
    }
}
