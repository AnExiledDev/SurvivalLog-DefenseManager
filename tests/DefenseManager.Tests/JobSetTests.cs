using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class JobSetTests
{
    private const int Repair = 9121;
    private const int Remove = 199;

    [Fact]
    public void A_job_counts_for_its_target_only()
    {
        var jobs = new JobSet();

        jobs.Add(Repair, 10);

        Assert.True(jobs.HasTarget(10));
        Assert.False(jobs.HasTarget(11));
    }

    /// <summary>A repair lined up for a defense must not show it as being removed, or the other way round.</summary>
    [Fact]
    public void One_kind_of_job_counts_only_when_both_the_action_and_the_target_match()
    {
        var jobs = new JobSet();

        jobs.Add(Repair, 10);
        jobs.Add(Remove, 11);

        Assert.True(jobs.Has(Repair, 10));
        Assert.False(jobs.Has(Remove, 10));
        Assert.False(jobs.Has(Repair, 11));
        Assert.True(jobs.Has(Remove, 11));
    }

    [Fact]
    public void A_new_read_starts_with_no_jobs()
    {
        var jobs = new JobSet();

        jobs.Add(Repair, 10);
        jobs.Clear();

        Assert.False(jobs.HasTarget(10));
        Assert.False(jobs.Has(Repair, 10));
    }
}
