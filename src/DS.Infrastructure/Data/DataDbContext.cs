using System.Linq.Expressions;
using DS.Application.Data;
using DS.Domain.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DS.Infrastructure.Data;

public class DataDbContext : IdentityDbContext<User, Role, string>, IDataDbContext
{
    public DataDbContext(DbContextOptions<DataDbContext> options) : base(options)
    {
        ChangeTracker.StateChanged += OnStateChanged;
    }

    private void OnStateChanged(object sender, EntityStateChangedEventArgs e)
    {
        if (e.NewState != EntityState.Deleted) return;
        if (e.Entry.Entity is not ISoftDeleteable softDeleteable) return;

        softDeleteable.DeletedAt = DateTime.UtcNow;
        e.Entry.State = EntityState.Modified;
    }

    public DbSet<UserInvitation> Invitations { get; set; }
    public DbSet<UserNotificationPreference> NotificationPreferences { get; set; }
    public DbSet<UserAccessToken> AccessTokens { get; set; }
    public DbSet<RegistrationSettings> RegistrationSettings { get; set; }
    public DbSet<CampDay> CampDays { get; set; }
    public DbSet<ParticipantPrice> ParticipantPrices { get; set; }
    public DbSet<FinanceCategory> FinanceCategories { get; set; }
    public DbSet<FinanceEntry> FinanceEntries { get; set; }
    public DbSet<BillingBasis> BillingBases { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<Patrol> Patrols { get; set; }
    public DbSet<Scout> Scouts { get; set; }
    public DbSet<PatrolMembership> PatrolMemberships { get; set; }
    public DbSet<GroupPreSignup> GroupPreSignups { get; set; }
    public DbSet<ScoutSignup> ScoutSignups { get; set; }
    public DbSet<ScoutCampDay> ScoutCampDays { get; set; }
    public DbSet<HistoricPresignup> HistoricPresignups { get; set; }
    public DbSet<HistoricSignup> HistoricSignups { get; set; }

    public DbSet<Activity> Activities { get; set; }
    public DbSet<ActivityCategory> ActivityCategories { get; set; }
    public DbSet<ActivityTeam> ActivityTeams { get; set; }
    public DbSet<ActivityTeamMembership> ActivityTeamMemberships { get; set; }
    public DbSet<ActivityTimeslot> ActivityTimeslots { get; set; }
    public DbSet<ActivityBudget> ActivityBudgets { get; set; }
    public DbSet<CatalogData> CatalogData { get; set; }
    public DbSet<ActivityFile> ActivityFiles { get; set; }

    public DbSet<ActivityDriveFolder> ActivityDriveFolders { get; set; }

    public DbSet<GoogleConnection> GoogleConnections { get; set; }

    public DbSet<Material> Materials { get; set; }
    public DbSet<MaterialPurchase> MaterialPurchases { get; set; }
    public DbSet<MaterialRequest> MaterialRequests { get; set; }
    public DbSet<MaterialRequestCampDay> MaterialRequestCampDays { get; set; }

    public DbSet<StoredFile> StoredFiles { get; set; }

    public DbSet<SitePage> SitePages { get; set; }
    public DbSet<SiteStaffArea> SiteStaffAreas { get; set; }
    public DbSet<SiteStaffMember> SiteStaffMembers { get; set; }
    public DbSet<SiteRedirect> SiteRedirects { get; set; }
    public DbSet<SiteFaqItem> SiteFaqItems { get; set; }
    public DbSet<SiteProgramDay> SiteProgramDays { get; set; }

    public DbSet<OrgPosition> OrgPositions { get; set; }
    public DbSet<OrgPositionGroup> OrgPositionGroups { get; set; }
    public DbSet<OrgPositionHolder> OrgPositionHolders { get; set; }

    public DbSet<BoardTag> BoardTags { get; set; }
    public DbSet<BoardCardTag> BoardCardTags { get; set; }
    public DbSet<BoardCardPullRequest> BoardCardPullRequests { get; set; }
    public DbSet<Board> Boards { get; set; }
    public DbSet<BoardMember> BoardMembers { get; set; }
    public DbSet<BoardColor> BoardColors { get; set; }
    public DbSet<BoardColumn> BoardColumns { get; set; }
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<BoardCard> BoardCards { get; set; }
    public DbSet<WorkItemLink> WorkItemLinks { get; set; }
    public DbSet<WorkItemDependency> WorkItemDependencies { get; set; }
    public DbSet<WorkItemAssignee> WorkItemAssignees { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("ds28");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DataDbContext).Assembly);

        ApplySoftDeleteQueryFilters(modelBuilder);
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeleteable).IsAssignableFrom(entityType.ClrType)) continue;

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var deletedAt = Expression.Property(parameter, nameof(ISoftDeleteable.DeletedAt));
            var nullConstant = Expression.Constant(null, typeof(DateTime?));
            var filter = Expression.Lambda(Expression.Equal(deletedAt, nullConstant), parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }
}
