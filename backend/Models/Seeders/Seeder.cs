using backend.Data;
using Microsoft.EntityFrameworkCore;

namespace backend.Models.Seeders;

public static class Seeder
{
    // ========== Helpers ==========
    private static readonly string[] domains =
    [
        "loopback.com",
        "youtube.com",
        "spotify.com",
        "claude.ai",
        "vscode.org",
        "benyar.ch",
        "skmei.ch",
        "qq.com",
        "marvo.com",
    ];
    private static readonly string[] email_names =
    [
        "admin",
        "worker",
        "manager",
        "partnerships",
        "support",
        "affiliates",
        "service",
    ];
    private static string[] emails = domains
        .SelectMany(domain => email_names.Select(name => $"{name}@{domain}"))
        .ToArray();

    private const string DefaultPassword = "12345678";

    // ========== Seeder records ==========
    public sealed record OrganizationSeeder(string Name, bool IsPlatformOrganization = false);

    public sealed record UserSeeder(
        string Organization,
        string Email,
        string Password,
        UserRole Role
    );

    public sealed record IssueTemplate(string Title, string Description);

    public sealed record IssueSeeder(
        string Organization,
        string ReportedByEmail,
        string Title,
        string Description,
        IssueSeverity Severity,
        IssueStatus Status,
        string? AssignedToEmail,
        DateTimeOffset? DueDate
    );

    //
    private static readonly OrganizationSeeder[] Organizations =
    [
        new("Loopback", true),
        new("YouTube"),
        new("Spotify"),
        new("Claude"),
        new("VSCode"),
        new("Benyar"),
        new("Skmei"),
        new("Q&Q"),
        new("Marvo"),
    ];

    private static readonly UserSeeder[] Users = domains
        .SelectMany(
            (domain, i) =>
                email_names.Select(name => new UserSeeder(
                    Organizations[i].Name,
                    $"{name}@{domain}",
                    DefaultPassword,
                    name switch
                    {
                        "admin" => UserRole.Admin,
                        "manager" => UserRole.Manager,
                        _ => UserRole.Member,
                    }
                ))
        )
        .ToArray();

    private static readonly IssueTemplate[] IssueTemplates =
    [
        new("Login page not loading", "Users get a blank screen after entering their credentials."),
        new("Password reset email missing", "Password reset emails never arrive for some users."),
        new("Dashboard is slow", "The main dashboard takes over 10 seconds to load."),
        new("Typo on pricing page", "\"Anual\" should be \"Annual\" in the pricing table."),
        new("Export to CSV fails", "Exporting more than 1000 rows returns a 500 error."),
        new("Dark mode contrast issues", "Some buttons are unreadable in dark mode."),
        new("Notifications sent twice", "Users receive every notification email two times."),
        new(
            "Mobile menu won't close",
            "On mobile, the navigation menu stays open after selecting a link."
        ),
    ];

    // Each organization gets every template; severity, status, assignee and due date vary by index
    private static readonly IssueSeeder[] Issues = domains
        .SelectMany(
            (domain, i) =>
                IssueTemplates.Select(
                    (t, j) =>
                        new IssueSeeder(
                            Organizations[i].Name,
                            $"support@{domain}",
                            t.Title,
                            t.Description,
                            (IssueSeverity)((i + j) % 4), // Low, Normal, High, Critical
                            (IssueStatus)((i + j) % 3), // New, Pending, Resolved
                            j % 2 == 0 ? $"worker@{domain}" : null,
                            j % 3 == 0 ? DateTimeOffset.UtcNow.AddDays(7 + j) : null
                        )
                )
        )
        .ToArray();

    public static async Task SeedAsync(AppDbContext db)
    {
        // Organizations
        foreach (var seed in Organizations)
        {
            var orgExists = await db.Organizations.AnyAsync(o =>
                o.Name == seed.Name && !o.IsDeleted
            );

            if (!orgExists)
                db.Organizations.Add(
                    new Organization
                    {
                        Name = seed.Name,
                        IsPlatformOrganization = seed.IsPlatformOrganization,
                    }
                );
        }

        await db.SaveChangesAsync();

        // Users
        var orgIds = await db.Organizations.ToDictionaryAsync(o => o.Name, o => o.Id);

        foreach (var seed in Users)
        {
            var orgId = orgIds[seed.Organization];
            bool exists = await db.Users.AnyAsync(u =>
                u.OrganizationId == orgId && u.Email == seed.Email
            );
            if (!exists)
                db.Users.Add(
                    new User
                    {
                        OrganizationId = orgId,
                        Email = seed.Email,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                            seed.Password,
                            workFactor: 12
                        ),
                        Role = seed.Role,
                    }
                );
        }

        await db.SaveChangesAsync();

        // Issues
        var userIds = await db.Users.ToDictionaryAsync(u => u.Email, u => u.Id);

        foreach (var seed in Issues)
        {
            var orgId = orgIds[seed.Organization];
            bool exists = await db.Issues.AnyAsync(x =>
                x.OrganizationId == orgId && x.Title == seed.Title
            );
            if (!exists)
                db.Issues.Add(
                    new Issue
                    {
                        OrganizationId = orgId,
                        ReportedById = userIds[seed.ReportedByEmail],
                        AssignedToId = seed.AssignedToEmail is null
                            ? null
                            : userIds[seed.AssignedToEmail],
                        Title = seed.Title,
                        Description = seed.Description,
                        Severity = seed.Severity,
                        Status = seed.Status,
                        DueDate = seed.DueDate,
                    }
                );
        }

        await db.SaveChangesAsync();
    }
}
