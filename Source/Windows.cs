using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AutoRoll
{
    public class FilterWindow : Window
    {
        private readonly int pawnIndex;
        private FilterSet filters;
        private Vector2 scroll;
        private float viewHeight = 900f;

        public FilterWindow(int pawnIndex)
        {
            this.pawnIndex = pawnIndex;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnAccept = false;
            AutoRollSettings s = AutoRollMod.Settings;
            filters = (s.current ?? FilterSet.BuiltIns()[0]).Copy();
        }

        public override Vector2 InitialSize => new Vector2(720f, Mathf.Min(760f, UI.screenHeight - 40f));

        public override void PreClose()
        {
            Remember();
            base.PreClose();
        }

        private void Remember()
        {
            AutoRollMod.Settings.current = filters.Copy();
            AutoRollMod.Instance.WriteSettings();
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width - 30f, 32f), "Auto Roll filters");
            Text.Font = GameFont.Small;

            // Presets
            float y = 40f;
            if (Widgets.ButtonText(new Rect(0f, y, 130f, 30f), "Load preset")) OpenPresetMenu();
            filters.name = Widgets.TextField(new Rect(140f, y, 220f, 30f), filters.name ?? "");
            if (Widgets.ButtonText(new Rect(370f, y, 100f, 30f), "Save")) SavePreset();
            if (AutoRollMod.Settings.presets.Any(p => p.name == filters.name)
                && Widgets.ButtonText(new Rect(480f, y, 100f, 30f), "Delete"))
            {
                AutoRollMod.Settings.presets.RemoveAll(p => p.name == filters.name);
                AutoRollMod.Instance.WriteSettings();
            }

            Rect outRect = new Rect(0f, 80f, rect.width, rect.height - 130f);
            Rect view = new Rect(0f, 0f, outRect.width - 20f, viewHeight);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            viewHeight = DrawFilters(view.width);
            Widgets.EndScrollView();

            if (Widgets.ButtonText(new Rect(rect.width / 2f - 100f, rect.height - 38f, 200f, 38f), "Start rolling"))
            {
                Remember();
                Find.WindowStack.Add(new RollWindow(pawnIndex, filters.Copy()));
                Close();
            }
        }

        private float DrawFilters(float width)
        {
            float y = 0f;
            Header(ref y, width, "Skills (minimum level, minimum passion)");
            foreach (SkillDef def in DefDatabase<SkillDef>.AllDefsListForReading)
            {
                SkillFilter f = filters.Skill(def.defName);
                Widgets.Label(new Rect(0f, y + 3f, 130f, 24f), def.LabelCap);
                Widgets.Label(new Rect(135f, y + 3f, 30f, 24f), f.minLevel.ToString());
                f.minLevel = Slider(new Rect(170f, y + 6f, width - 300f, 20f), f.minLevel, 0, 20);
                string passion = f.minPassion == 2 ? "Major" : f.minPassion == 1 ? "Minor+" : "Any";
                if (Widgets.ButtonText(new Rect(width - 115f, y, 115f, 26f), passion)) f.minPassion = (f.minPassion + 1) % 3;
                y += 30f;
            }

            Header(ref y, width, "Age, gender, health");
            Widgets.Label(new Rect(0f, y + 3f, 165f, 24f), "Minimum age: " + filters.minAge);
            filters.minAge = Slider(new Rect(170f, y + 6f, width - 300f, 20f), filters.minAge, 14, 120);
            y += 30f;
            Widgets.Label(new Rect(0f, y + 3f, 165f, 24f), "Maximum age: " + filters.maxAge);
            filters.maxAge = Slider(new Rect(170f, y + 6f, width - 300f, 20f), filters.maxAge, 14, 120);
            filters.maxAge = Math.Max(filters.maxAge, filters.minAge);
            y += 30f;
            string gender = filters.gender == 1 ? "Male" : filters.gender == 2 ? "Female" : "Any";
            if (Widgets.ButtonText(new Rect(0f, y, 200f, 28f), "Gender: " + gender)) filters.gender = (filters.gender + 1) % 3;
            Widgets.CheckboxLabeled(new Rect(230f, y + 2f, 260f, 24f), "No health conditions", ref filters.noHealthConditions);
            y += 36f;

            TraitList(ref y, width, "Required traits (at least one of these)", filters.required);
            TraitList(ref y, width, "Excluded traits", filters.excluded);

            Header(ref y, width, "Incapable of");
            Widgets.CheckboxLabeled(new Rect(0f, y, 300f, 24f), "Must be capable of everything", ref filters.nothingIncapable);
            y += 30f;
            if (!filters.nothingIncapable)
            {
                Widgets.Label(new Rect(0f, y, width, 24f), "Or reroll anyone incapable of a ticked item:");
                y += 26f;
                int column = 0;
                foreach (WorkTags tag in Enum.GetValues(typeof(WorkTags)))
                {
                    if (tag == WorkTags.None || tag == WorkTags.AllWork) continue;
                    bool on = (filters.blockedTags & (int)tag) != 0;
                    Widgets.CheckboxLabeled(new Rect(column * width / 3f, y, width / 3f - 20f, 24f), tag.LabelTranslated().CapitalizeFirst(), ref on);
                    filters.blockedTags = on ? filters.blockedTags | (int)tag : filters.blockedTags & ~(int)tag;
                    if (++column == 3) { column = 0; y += 28f; }
                }
                if (column != 0) y += 28f;
            }

            Header(ref y, width, "Limit");
            Widgets.Label(new Rect(0f, y + 3f, 165f, 24f), "Max attempts: " + filters.maxAttempts);
            filters.maxAttempts = Slider(new Rect(170f, y + 6f, width - 180f, 20f), filters.maxAttempts / 100, 1, 200) * 100;
            return y + 36f;
        }

        private static int Slider(Rect rect, int value, int min, int max)
        {
            return Mathf.RoundToInt(Widgets.HorizontalSlider(rect, value, min, max, false, null, null, null, 1f));
        }

        private static void Header(ref float y, float width, string label)
        {
            y += 8f;
            Widgets.Label(new Rect(0f, y, width, 24f), label.Colorize(ColoredText.TipSectionTitleColor));
            y += 24f;
            Widgets.DrawLineHorizontal(0f, y, width);
            y += 6f;
        }

        private static void TraitList(ref float y, float width, string title, List<TraitChoice> list)
        {
            Header(ref y, width, title);
            for (int i = 0; i < list.Count; i++)
            {
                Widgets.Label(new Rect(0f, y + 3f, 280f, 24f), list[i].Label);
                if (Widgets.ButtonText(new Rect(290f, y, 90f, 26f), "Remove")) { list.RemoveAt(i); break; }
                y += 28f;
            }
            if (Widgets.ButtonText(new Rect(0f, y, 130f, 28f), "Add trait"))
            {
                var options = DefDatabase<TraitDef>.AllDefsListForReading
                    .SelectMany(d => d.degreeDatas.Select(data => new TraitChoice(d.defName, data.degree)))
                    .Where(c => !list.Any(x => x.def == c.def && x.degree == c.degree))
                    .OrderBy(c => c.Label)
                    .Select(c => new FloatMenuOption(c.Label, () => list.Add(c)))
                    .ToList();
                Find.WindowStack.Add(new FloatMenu(options));
            }
            y += 32f;
        }

        private void OpenPresetMenu()
        {
            var options = FilterSet.BuiltIns().Concat(AutoRollMod.Settings.presets)
                .Select(p => new FloatMenuOption(p.name, () => filters = p.Copy()))
                .ToList();
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void SavePreset()
        {
            string name = (filters.name ?? "").Trim();
            if (name.Length == 0 || FilterSet.BuiltIns().Any(p => p.name == name))
            {
                Messages.Message("Type a new name first. Built-in presets can't be overwritten.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            filters.name = name;
            List<FilterSet> presets = AutoRollMod.Settings.presets;
            presets.RemoveAll(p => p.name == name);
            presets.Add(filters.Copy());
            Remember();
            Messages.Message("Preset saved: " + name, MessageTypeDefOf.TaskCompletion, false);
        }
    }

    public class RollWindow : Window
    {
        private const long FrameBudgetMs = 10;

        private readonly int pawnIndex;
        private readonly FilterSet filters;
        private readonly Dictionary<string, int> failures = new Dictionary<string, int>();
        private readonly List<string> failed = new List<string>();
        private readonly Stopwatch watch = new Stopwatch();
        public int Attempts { get; private set; }
        public bool Matched { get; private set; }
        public bool Finished { get; private set; }
        private string result;

        public RollWindow(int pawnIndex, FilterSet filters)
        {
            this.pawnIndex = pawnIndex;
            this.filters = filters;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            closeOnCancel = true; // Esc closes the window, which stops the loop
        }

        public override Vector2 InitialSize => new Vector2(440f, 220f);

        public override void WindowUpdate()
        {
            base.WindowUpdate();
            Step();
        }

        // Rerolls until the frame budget is used, a match is found or the attempts run out.
        public void Step()
        {
            if (Finished) return;
            try
            {
                watch.Restart();
                do
                {
                    StartingPawnUtility.RandomizePawn(pawnIndex);
                    Attempts++;
                    Pawn pawn = Find.GameInitData.startingAndOptionalPawns[pawnIndex];
                    filters.Check(pawn, failed);
                    if (failed.Count == 0)
                    {
                        Matched = true;
                        Finish("Match found: " + pawn.LabelShortCap);
                    }
                    else
                    {
                        foreach (string reason in failed)
                        {
                            failures.TryGetValue(reason, out int n);
                            failures[reason] = n + 1;
                        }
                        if (Attempts >= filters.maxAttempts) Finish("No match. " + MostFailed());
                    }
                }
                while (!Finished && watch.ElapsedMilliseconds < FrameBudgetMs);
            }
            catch (Exception e)
            {
                Log.Error("[AutoRoll] Rolling stopped: " + e);
                Finish("Stopped by an error. See the log for [AutoRoll].");
            }
        }

        public string MostFailed()
        {
            if (failures.Count == 0) return "";
            var worst = failures.OrderByDescending(f => f.Value).First();
            return "Failed most often: " + worst.Key + " (" + worst.Value + " of " + Attempts + ")";
        }

        private void Finish(string message)
        {
            Finished = true;
            result = message;
        }

        public override void DoWindowContents(Rect rect)
        {
            Widgets.Label(new Rect(0f, 0f, rect.width, 70f), Finished ? result : "Rolling...");
            Widgets.Label(new Rect(0f, 80f, rect.width, 28f), "Attempts: " + Attempts + " / " + filters.maxAttempts);
            if (Widgets.ButtonText(new Rect(rect.width / 2f - 80f, rect.height - 38f, 160f, 38f), Finished ? "Close" : "Cancel"))
            {
                Close();
            }
        }
    }
}
