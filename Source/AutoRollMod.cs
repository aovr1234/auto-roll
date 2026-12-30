using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AutoRoll
{
    public class AutoRollMod : Mod
    {
        public static AutoRollMod Instance;
        public static AutoRollSettings Settings;

        public AutoRollMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<AutoRollSettings>();
            new Harmony("autoroll.startingpawns").PatchAll(typeof(AutoRollMod).Assembly);
        }
    }

    // The character card only gets a randomize callback on the Create characters screen.
    [HarmonyPatch(typeof(CharacterCardUtility), nameof(CharacterCardUtility.DrawCharacterCard))]
    internal static class ButtonPatch
    {
        private static void Postfix(Pawn pawn, Action randomizeCallback, Rect creationRect)
        {
            if (randomizeCallback == null || Find.WindowStack.WindowOfType<Page_ConfigureStartingPawns>() == null) return;
            // Vanilla draws Randomize 200 wide, 6 in from the right edge. Sit just left of it.
            var button = new Rect(creationRect.x + creationRect.width - 318f, creationRect.y + 6f, 104f, 30f);
            if (Widgets.ButtonText(button, "Auto Roll"))
            {
                Find.WindowStack.Add(new FilterWindow(StartingPawnUtility.PawnIndex(pawn)));
            }
        }
    }
}
