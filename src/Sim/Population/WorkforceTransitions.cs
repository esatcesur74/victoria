using Sim.Core;

namespace Sim.Population;

public static class WorkforceTransitions
{
    public static void Step(SimState s)
    {
        var demand = new Dictionary<string, double>();
        foreach (var b in s.Buildings)
        {
            var mult = (b.MethodId.Length == 0 ? 1 : s.Defs.Methods[b.MethodId].WorkforceMult) * s.Works.HandsOf(b.DefId);
            foreach (var (job, count) in s.Defs.Buildings[b.DefId].Workforce)
                demand[job] = demand.GetValueOrDefault(job) + count * b.Level * mult;
        }
        foreach (var group in s.Applications.GroupBy(a => a.OwnerId))
        {
            var proposal = group.First();
            foreach (var (job, count) in s.Defs.Buildings[proposal.BuildingId].Workforce)
                demand[job] = demand.GetValueOrDefault(job) + count * .5;
        }
        foreach (var p in s.Pops.ToArray())
        {
            if (p.Size < 2 || p.WorkerRatio <= 0) continue;
            var options = p.Profession switch
            {
                "irgat" => new[] { "ciftci", "hamal", "kalfa_cirak" },
                "kalfa_cirak" => ["esnaf_ustasi"],
                _ => []
            };
            var eligible = options.Where(job => job is not ("kalfa_cirak" or "esnaf_ustasi") || s.Guild.Satisfaction >= (s.Enforcement.GetValueOrDefault("lonca_izni") == "strict" ? 55 : 45))
                .Select(job => (Job: job, Vacancy: demand.GetValueOrDefault(job) - s.Pops.Where(x => x.Profession == job).Sum(x => x.Workers)))
                .Where(x => x.Vacancy >= 1)
                .OrderByDescending(x => x.Vacancy).ThenBy(x => x.Job, StringComparer.Ordinal).ToArray();
            if (eligible.Length == 0) { p.TrainingWeeks = 0; p.TrainingTarget = ""; continue; }
            var selected = eligible.FirstOrDefault(x => x.Job == p.TrainingTarget);
            if (selected.Job is null) { selected = eligible[0]; p.TrainingTarget = selected.Job; p.TrainingWeeks = 0; }
            // Provisional training delays and small batches avoid instant occupation changes.
            var delay = selected.Job == "esnaf_ustasi" ? 104 : selected.Job == "kalfa_cirak" ? 26 : 13;
            if (++p.TrainingWeeks < delay) continue;
            p.TrainingWeeks = 0;
            var people = Math.Min(p.Size / 4, Math.Min(Math.Max(1, (int)(p.Size * .02)), (int)Math.Ceiling(selected.Vacancy / p.WorkerRatio)));
            if (people <= 0) continue;
            if (s.CityId == "izmir_1600") p.EnsureResidence();
            var target = s.Pops.FirstOrDefault(x => x.Profession == selected.Job && x.Millet == p.Millet &&
                x.District == p.District && x.WorkerRatio == p.WorkerRatio);
            // Cohorts round separately. Transfer only a batch whose workers leave the
            // source in exactly the number that will enter the new profession.
            int Workers(int size) => (int)Math.Round(size * p.WorkerRatio, MidpointRounding.AwayFromZero);
            bool ConservesWorkers(int count)
            {
                var leaving = p.Workers - Workers(p.Size - count);
                var joining = Workers((target?.Size ?? 0) + count) - (target?.Workers ?? 0);
                return leaving > 0 && leaving == joining && joining <= selected.Vacancy;
            }
            var preferred = people;
            while (people > 0 && !ConservesWorkers(people)) people--;
            if (people == 0)
            {
                // Allow one worker's household to finish together when rounding
                // makes the normal batch too small to transfer even one worker.
                var limit = Math.Min(p.Size / 4, preferred + Math.Ceiling(1 / p.WorkerRatio));
                people = preferred + 1;
                while (people <= limit && !ConservesWorkers(people)) people++;
                if (people > limit) continue;
            }
            if (target is null)
            {
                target = new() { Id = $"trained_{selected.Job}_{p.Millet}_{s.Pops.Count}", Profession = selected.Job, Millet = p.Millet, Wealth = p.Wealth, WorkerRatio = p.WorkerRatio };
                target.District = p.District;
                s.Pops.Add(target);
            }
            p.Size -= people; target.Size += people;
            if (selected.Job == "esnaf_ustasi") s.Labour.Count("graduation", p.District, people);
        }
    }
}
