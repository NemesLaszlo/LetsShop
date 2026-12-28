using CommonLibraries;
using LetsShop.Services.Email.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Email;

/// <summary>The table of the mails that wait.</summary>
public interface IEmailDbContext : IDbContext
{
    DbSet<OutboxEmail> OutboxEmails { get; }
}
