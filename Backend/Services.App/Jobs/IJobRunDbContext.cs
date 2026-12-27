using CommonLibraries;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.App.Jobs;

/// <summary>The tables of the scheduled jobs.</summary>
public interface IJobRunDbContext : IDbContext
{
    DbSet<JobRun> JobRuns { get; }
}
