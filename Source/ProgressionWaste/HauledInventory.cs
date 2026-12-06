using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace ProgressionWaste
{
    // Pick Up And Haul, Hauler's Dream and Pick Up And Haul - Reworked each add a comp to pawns that unloads registered inventory items at storage
    public static class HauledInventory
    {
        private static readonly string[] RegisterTypeNames = { "PickUpAndHaul.CompHauledToInventory", "HaulersDream.CompHauledToInventory" };

        private const string CargoTypeName = "Dreadarm.PickUpAndHaul.Cargo.CargoComp";

        private static bool resolved;
        private static readonly Dictionary<Type, MethodInfo> RegisterMethods = new Dictionary<Type, MethodInfo>();
        private static Type cargoType;
        private static MethodInfo takeIntoInventory;

        private static void Resolve()
        {
            resolved = true;
            foreach (string name in RegisterTypeNames)
            {
                Type type = GenTypes.GetTypeInAnyAssembly(name);
                if (type == null)
                {
                    continue;
                }
                // Pick Up And Haul's method takes (Thing); Hauler's Dream's takes (Thing, int mergedCount = 0)
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    ParameterInfo[] parameters = method.GetParameters();
                    if (method.Name == "RegisterHauledItem" && parameters.Length > 0 && parameters[0].ParameterType == typeof(Thing))
                    {
                        RegisterMethods[type] = method;
                        break;
                    }
                }
            }
            cargoType = GenTypes.GetTypeInAnyAssembly(CargoTypeName);
            if (cargoType != null)
            {
                // Adds the thing to the pawn's inventory, registers it as cargo and merges stacks; false if it can't be added
                MethodInfo method = cargoType.GetMethod("TakeIntoInventory", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Thing) }, null);
                if (method != null && method.ReturnType == typeof(bool))
                {
                    takeIntoInventory = method;
                }
                else
                {
                    Log.Warning("[ProgressionLESS: Waste] Pick Up And Haul - Reworked's cargo method was not found; packed trash is dropped instead of carried to storage.");
                }
            }
        }

        // Puts the thing in the pawn's inventory for whichever hauling mod is loaded to unload at storage; false if none can take it
        public static bool TryStore(Pawn pawn, Thing thing)
        {
            if (!resolved)
            {
                Resolve();
            }
            if (pawn.AllComps == null)
            {
                return false;
            }
            foreach (ThingComp comp in pawn.AllComps)
            {
                Type type = comp.GetType();
                if (type == cargoType)
                {
                    return takeIntoInventory != null && (bool)takeIntoInventory.Invoke(comp, new object[] { thing });
                }
                if (RegisterMethods.TryGetValue(type, out MethodInfo method))
                {
                    pawn.inventory.GetDirectlyHeldThings().TryAddOrTransfer(thing, true);
                    ParameterInfo[] parameters = method.GetParameters();
                    object[] args = new object[parameters.Length];
                    args[0] = thing;
                    for (int i = 1; i < parameters.Length; i++)
                    {
                        args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
                    }
                    method.Invoke(comp, args);
                    return true;
                }
            }
            return false;
        }
    }
}
