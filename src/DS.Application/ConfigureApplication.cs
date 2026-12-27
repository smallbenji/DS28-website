using DS.Application.FormTemplates;
using DS.Application.Seeders;
using DS.Application.Services.Email;
using DS.Application.Services.Groups;
using DS.Application.Services.Finance;
using DS.Application.Services.Activities;
using DS.Application.Services.BackgroundJobs;
using DS.Application.Services.Invitations;
using DS.Application.Services.Files;
using DS.Application.Services.Organization;
using DS.Application.Services.Registration;
using DS.Application.Services.Site;
using DS.Application.Services.Users;
using DS.Application.Services.Boards;
using DS.Application.Services.Search;
using DS.Application.Services.Notifications;
using DS.Application.Services.Profile;
using DS.Application.Services.Exports;
using DS.Application.Services.Accounts;
using DS.Application.Services.AccessTokens;
using Microsoft.Extensions.DependencyInjection;
using DS.Application.Services.Materials;

public static class ConfigureApplication
{
    public static IServiceCollection ConfigureDsApplication(this IServiceCollection services)
    {
        services.AddScoped<ActivityService>();
        services.AddScoped<BackgroundJobService>();
        services.AddScoped<FormTemplate, TestFormTemplate>();
        services.AddScoped<FormTemplateService>();
        services.AddScoped<ActivityTeamService>();
        services.AddScoped<EmailService>();
        services.AddScoped<InvitationService>();
        services.AddScoped<GroupInvitationService>();
        services.AddScoped<MaterialService>();
        services.AddScoped<MaterialReservationService>();
        services.AddScoped<MaterialOrderService>();
        services.AddScoped<FileService>();
        services.AddScoped<OrgService>();
        services.AddScoped<EffectiveGroupResolver>();
        services.AddScoped<RegistrationSettingsService>();
        services.AddScoped<CampDayService>();
        services.AddScoped<SitePageService>();
        services.AddScoped<SiteStaffAreaService>();
        services.AddScoped<SiteStaffService>();
        services.AddScoped<SiteFaqService>();
        services.AddScoped<SiteProgramService>();
        services.AddScoped<PublicCatalogService>();
        services.AddScoped<ParticipantPriceService>();
        services.AddScoped<FinanceTreeService>();
        services.AddScoped<ParticipantBillingService>();
        services.AddScoped<BillingBasisService>();
        services.AddScoped<UserService>();
        services.AddScoped<BoardService>();
        services.AddScoped<SearchService>();
        services.AddScoped<MeService>();
        services.AddScoped<NotificationPreferenceService>();
        services.AddScoped<ExportService>();
        services.AddScoped<AccountService>();
        services.AddScoped<AccessTokenService>();
        services.AddScoped<GroupService>();
        services.AddScoped<GroupPreSignupService>();
        services.AddScoped<GroupInfoService>();
        services.AddScoped<GroupAdministrationService>();
        services.AddScoped<GroupMembersService>();
        services.AddScoped<RoleSeeder>();

        return services;
    }
}
