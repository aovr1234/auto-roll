using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace AutoRoll
{
    public class SkillFilter : IExposable
    {
        public string skill;
        public int minLevel;
        public int minPassion; // 0 none, 1 minor, 2 major

        public void ExposeData()
        {
            Scribe_Values.Look(ref skill, "skill");
            Scribe_Values.Look(ref minLevel, "minLevel");
            Scribe_Values.Look(ref minPassion, "minPassion");
        }
    }

    public class TraitChoice : IExposable
    {
        public string def;
        public int degree;

        public TraitChoice() { }
        public TraitChoice(string def, int degree) { this.def = def; this.degree = degree; }

        public void ExposeData()
        {
            Scribe_Values.Look(ref def, "def");
            Scribe_Values.Look(ref degree, "degree");
        }

        public TraitDef Def => DefDatabase<TraitDef>.GetNamedSilentFail(def);

        public string Label => Def?.DataAtDegree(degree)?.label?.CapitalizeFirst() ?? def + " (missing)";

        public bool Matches(Trait t) => !t.Suppressed && t.def.defName == def && t.Degree == degree;
    }

    public class FilterSet : IExposable
    {
        public string name = "Custom";
        public List<SkillFilter> skills = new List<SkillFilter>();
        public int minAge = 14;
        public int maxAge = 120;
        public List<TraitChoice> required = new List<TraitChoice>();
        public List<TraitChoice> excluded = new List<TraitChoice>();
        public bool nothingIncapable;
        public int blockedTags; // WorkTags bit mask
        public bool noHealthConditions;
        public int gender; // 0 any, 1 male, 2 female
        public int maxAttempts = 5000;

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name", "Custom");
            Scribe_Collections.Look(ref skills, "skills", LookMode.Deep);
            Scribe_Values.Look(ref minAge, "minAge", 14);
            Scribe_Values.Look(ref maxAge, "maxAge", 120);
            Scribe_Collections.Look(ref required, "required", LookMode.Deep);
            Scribe_Collections.Look(ref excluded, "excluded", LookMode.Deep);
            Scribe_Values.Look(ref nothingIncapable, "nothingIncapable");
            Scribe_Values.Look(ref blockedTags, "blockedTags");
            Scribe_Values.Look(ref noHealthConditions, "noHealthConditions");
            Scribe_Values.Look(ref gender, "gender");
            Scribe_Values.Look(ref maxAttempts, "maxAttempts", 5000);
            if (skills == null) skills = new List<SkillFilter>();
            if (required == null) required = new List<TraitChoice>();
            if (excluded == null) excluded = new List<TraitChoice>();
        }

        public SkillFilter Skill(string defName)
        {
            SkillFilter found = skills.FirstOrDefault(s => s.skill == defName);
            if (found == null) skills.Add(found = new SkillFilter { skill = defName });
            return found;
        }

        public FilterSet Copy() => new FilterSet
        {
            name = name,
            skills = skills.Select(s => new SkillFilter { skill = s.skill, minLevel = s.minLevel, minPassion = s.minPassion }).ToList(),
            minAge = minAge,
            maxAge = maxAge,
            required = required.Select(t => new TraitChoice(t.def, t.degree)).ToList(),
            excluded = excluded.Select(t => new TraitChoice(t.def, t.degree)).ToList(),
            nothingIncapable = nothingIncapable,
            blockedTags = blockedTags,
            noHealthConditions = noHealthConditions,
            gender = gender,
            maxAttempts = maxAttempts
        };

        // Adds the name of every filter this pawn fails. An empty result is a match.
        public void Check(Pawn pawn, List<string> failed)
        {
            failed.Clear();
            foreach (SkillFilter f in skills)
            {
                if (f.minLevel <= 0 && f.minPassion <= 0) continue;
                SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(f.skill);
                if (def == null) continue;
                SkillRecord record = pawn.skills?.GetSkill(def);
                bool usable = record != null && !record.TotallyDisabled;
                if (f.minLevel > 0 && (!usable || record.Level < f.minLevel)) failed.Add(def.LabelCap + " level " + f.minLevel + "+");
                if (f.minPassion > 0 && (!usable || (int)record.passion < f.minPassion)) failed.Add(def.LabelCap + " passion");
            }

            int age = pawn.ageTracker.AgeBiologicalYears;
            if (age < minAge || age > maxAge) failed.Add("Age " + minAge + "-" + maxAge);

            List<Trait> traits = pawn.story?.traits?.allTraits ?? new List<Trait>();
            if (required.Count > 0 && !required.Any(c => traits.Any(c.Matches))) failed.Add("Required traits");
            foreach (TraitChoice c in excluded)
            {
                if (traits.Any(c.Matches)) failed.Add("Excluded trait: " + c.Label);
            }

            WorkTags disabled = pawn.CombinedDisabledWorkTags;
            if (nothingIncapable && disabled != WorkTags.None) failed.Add("Incapable of nothing");
            else if (((int)disabled & blockedTags) != 0) failed.Add("Blocked incapabilities");

            if (noHealthConditions && pawn.health.hediffSet.hediffs.Any(h => h.Visible)) failed.Add("No health conditions");
            if (gender == 1 && pawn.gender != Gender.Male) failed.Add("Male");
            if (gender == 2 && pawn.gender != Gender.Female) failed.Add("Female");
        }

        public static List<FilterSet> BuiltIns()
        {
            return new List<FilterSet>
            {
                Preset("Builder", ("Construction", 8), ("Cooking", 6)),
                Preset("Shooter", ("Shooting", 8)),
                Preset("Farmer-Doctor", ("Plants", 8), ("Medicine", 6))
            };
        }

        private static FilterSet Preset(string name, params (string skill, int level)[] needs)
        {
            return new FilterSet
            {
                name = name,
                skills = needs.Select(n => new SkillFilter { skill = n.skill, minLevel = n.level }).ToList(),
                minAge = 18,
                maxAge = 45,
                noHealthConditions = true,
                blockedTags = (int)(WorkTags.Violent | WorkTags.ManualDumb | WorkTags.Firefighting),
                excluded = new List<TraitChoice>
                {
                    new TraitChoice("Pyromaniac", 0),
                    new TraitChoice("Nerves", -2),   // volatile
                    new TraitChoice("Neurotic", 1),
                    new TraitChoice("Neurotic", 2),
                    new TraitChoice("Gourmand", 0),
                    new TraitChoice("DrugDesire", 1), // chemical interest
                    new TraitChoice("DrugDesire", 2)  // chemical fascination
                }
            };
        }
    }

    public class AutoRollSettings : ModSettings
    {
        public List<FilterSet> presets = new List<FilterSet>();
        public FilterSet current;

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref presets, "presets", LookMode.Deep);
            Scribe_Deep.Look(ref current, "current");
            if (presets == null) presets = new List<FilterSet>();
        }
    }
}
