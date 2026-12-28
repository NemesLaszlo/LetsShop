using CommonLibraries;
using LetsShop.Services.App.Models.Jobs;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.App;

/// <summary>The tables of the scheduled jobs.</summary>
public interface IJobRunDbContext : IDbContext
{
    DbSet<JobRun> JobRuns { get; }
}
