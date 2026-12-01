using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace ProgressionWaste
{
    // Pick Up And Haul and Hauler's Dream each add a CompHauledToInventory to pawns; whichever is loaded unloads registered items at storage
    public static class HauledInventory
    {
        private static readonly string[] TypeNames = { "PickUpAndHaul.CompHauledToInventory", "HaulersDream.CompHauledToInventory" };

        private static Dictionary<Type, MethodInfo> registerMethods;

        // Pick Up And Haul's method takes (Thing); Hauler's Dream's takes (Thing, int mergedCount = 0)
        private static Dictionary<Type, MethodInfo> RegisterMethods
        {
            get
            {
                if (registerMethods == null)
                {
                    registerMethods = new Dictionary<Type, MethodInfo>();
                    foreach (string name in TypeNames)
                    {
                        Type type = GenTypes.GetTypeInAnyAssembly(name);
                        if (type == null)
                        {
                            continue;
                        }
                        foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                        {
                            ParameterInfo[] parameters = method.GetParameters();
                            if (method.Name == "RegisterHauledItem" && parameters.Length > 0 && parameters[0].ParameterType == typeof(Thing))
                            {
                                registerMethods[type] = method;
                                break;
                            }
                        }
                    }
                }
                return registerMethods;
            }
        }

        public static ThingComp CompFor(Pawn pawn)
        {
            if (RegisterMethods.Count == 0 || pawn.AllComps == null)
            {
                return null;
            }
            foreach (ThingComp comp in pawn.AllComps)
            {
                if (RegisterMethods.ContainsKey(comp.GetType()))
                {
                    return comp;
                }
            }
            return null;
        }

        public static void Register(ThingComp comp, Thing thing)
        {
            MethodInfo method = RegisterMethods[comp.GetType()];
            ParameterInfo[] parameters = method.GetParameters();
            object[] args = new object[parameters.Length];
            args[0] = thing;
            for (int i = 1; i < parameters.Length; i++)
            {
                args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
            }
            method.Invoke(comp, args);
        }
    }
}
