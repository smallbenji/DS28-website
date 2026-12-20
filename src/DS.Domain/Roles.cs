namespace DS.Domain
{
    public enum AppGroups
    {
        SysAdmin,
        CampAdmin,
        EventAdmin,
        ActivityAdmin,
        ActivityUser,
        FinanceAdmin,
        PRAdmin,
        FoodAdmin,
        MaterialAdmin,
        PersonalAssistant,
        User,
        McpUser,
    }

    public enum AppRoles
    {
        UsersView,
        UsersCreate,
        UsersLock,
        UsersDelete,
        UsersResetPassword,
        UsersEditProfilePicture,

        GroupsView,
        GroupsCreate,
        GroupsDelete,
        PreSignupManage,

        OrgView,
        OrgManage,

        BoardView,
        BoardViewAll,

        ActivityView,
        ActivityAdmin,

        AuditLogView,
        ExportsView,
        AdminAccess,
        OpenIddictManage,

        WordPressEditor,
        WordPressAdmin,
        SiteStaffManage,

        HangfireView,
        HangfireManage,

        MaterialView,
        MaterialManage,

        FinanceView,
        FinanceManage,
    }

    public static class AppAccess
    {
        public static readonly Dictionary<AppGroups, string[]> Matrix = new()
        {
            {
                AppGroups.SysAdmin,
                [
                    nameof(AppRoles.UsersView),
                    nameof(AppRoles.UsersCreate),
                    nameof(AppRoles.UsersLock),
                    nameof(AppRoles.UsersDelete),
                    nameof(AppRoles.UsersResetPassword),
                    nameof(AppRoles.UsersEditProfilePicture),

                    nameof(AppRoles.GroupsView),
                    nameof(AppRoles.GroupsCreate),
                    nameof(AppRoles.GroupsDelete),
                    nameof(AppRoles.PreSignupManage),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.WordPressAdmin),
                    nameof(AppRoles.SiteStaffManage),

                    nameof(AppRoles.ActivityView),
                    nameof(AppRoles.ActivityAdmin),

                    nameof(AppRoles.AuditLogView),
                    nameof(AppRoles.ExportsView),
                    nameof(AppRoles.AdminAccess),
                    nameof(AppRoles.OpenIddictManage),

                    nameof(AppRoles.HangfireView),
                    nameof(AppRoles.HangfireManage),

                    nameof(AppRoles.MaterialView),
                    nameof(AppRoles.MaterialManage),

                    nameof(AppRoles.BoardView),
                    nameof(AppRoles.BoardViewAll),

                    nameof(AppRoles.FinanceView),
                    nameof(AppRoles.FinanceManage),
                ]
            },
            {
                AppGroups.PRAdmin,
                [
                    nameof(AppRoles.WordPressAdmin),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.BoardView),
                ]
            },
            {
                AppGroups.CampAdmin,
                [
                    nameof(AppRoles.UsersView),
                    nameof(AppRoles.UsersResetPassword),

                    nameof(AppRoles.GroupsView),
                    nameof(AppRoles.GroupsCreate),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.WordPressEditor),
                    nameof(AppRoles.PreSignupManage),
                    nameof(AppRoles.ActivityAdmin),
                    nameof(AppRoles.ActivityView),

                    nameof(AppRoles.AuditLogView),
                    nameof(AppRoles.ExportsView),
                    nameof(AppRoles.AdminAccess),

                    nameof(AppRoles.BoardView),
                    nameof(AppRoles.BoardViewAll),

                    nameof(AppRoles.FinanceView),
                    nameof(AppRoles.FinanceManage),
                ]
            },
            {
                AppGroups.EventAdmin,
                [
                    nameof(AppRoles.ActivityView),
                    nameof(AppRoles.ActivityAdmin),
                    nameof(AppRoles.WordPressEditor),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.BoardView),
                ]
            },
            {
                AppGroups.ActivityAdmin,
                [
                    nameof(AppRoles.ActivityView),
                    nameof(AppRoles.ActivityAdmin),
                    nameof(AppRoles.WordPressEditor),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.BoardView),
                ]
            },
            {
                AppGroups.FinanceAdmin,
                [
                    nameof(AppRoles.WordPressEditor),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.BoardView),

                    nameof(AppRoles.FinanceView),
                    nameof(AppRoles.FinanceManage),
                    nameof(AppRoles.ActivityView),
                    nameof(AppRoles.ExportsView),
                ]
            },
            {
                AppGroups.ActivityUser,
                [
                    nameof(AppRoles.ActivityView),

                    nameof(AppRoles.OrgView),
                    nameof(AppRoles.OrgManage),

                    nameof(AppRoles.BoardView),
                ]
            },
            {
                AppGroups.MaterialAdmin,
                [
                    nameof(AppRoles.MaterialView),
                    nameof(AppRoles.MaterialManage),
                ]
            },
            {
                AppGroups.PersonalAssistant,
                [
                    nameof(AppRoles.OrgView),

                    nameof(AppRoles.BoardView),
                ]
            },
            {
                AppGroups.User,
                [
                    // nameof(AppRoles.UsersView)
                ]
            }
        };

        public static readonly Dictionary<AppGroups, AppGroups[]> AssignableGroups = new()
        {
            {
                AppGroups.SysAdmin,
                [
                    AppGroups.SysAdmin,
                    AppGroups.CampAdmin,
                    AppGroups.EventAdmin,
                    AppGroups.ActivityAdmin,
                    AppGroups.ActivityUser,
                    AppGroups.FinanceAdmin,
                    AppGroups.PRAdmin,
                    AppGroups.FoodAdmin,
                    AppGroups.MaterialAdmin,
                    AppGroups.PersonalAssistant,
                    AppGroups.User,
                    AppGroups.McpUser,
                ]
            },
            {
                AppGroups.CampAdmin,
                [
                    AppGroups.EventAdmin,
                    AppGroups.ActivityAdmin,
                    AppGroups.ActivityUser,
                    AppGroups.FinanceAdmin,
                    AppGroups.PRAdmin,
                    AppGroups.FoodAdmin,
                    AppGroups.MaterialAdmin,
                    AppGroups.PersonalAssistant,
                    AppGroups.User,
                    AppGroups.McpUser,
                ]
            },
        };

        public static bool CanAssignRole(IEnumerable<string> userGroups, string targetGroup)
        {
            return userGroups.Any(g =>
                Enum.TryParse<AppGroups>(g, out var group) &&
                AssignableGroups.TryGetValue(group, out var assignable) &&
                assignable.Any(a => a.ToString() == targetGroup));
        }

        public static List<string> ResolveAppRoles(IEnumerable<string> roleNames)
        {
            return roleNames
                .SelectMany(roleName =>
                    Enum.TryParse<AppGroups>(roleName, out var group) &&
                    Matrix.TryGetValue(group, out var subRoles)
                        ? subRoles
                        : [])
                .Distinct()
                .ToList();
        }

        public static string GetGroupTitle(AppGroups group)
        {
            return group switch
            {
                AppGroups.SysAdmin => "Systemadministrator",
                AppGroups.CampAdmin => "Lejrchef",
                AppGroups.EventAdmin => "Eventansvarlig",
                AppGroups.ActivityAdmin => "Aktivitetsansvarlig",
                AppGroups.ActivityUser => "Aktivitets-teammedlem",
                AppGroups.FinanceAdmin => "Kasserer",
                AppGroups.PRAdmin => "PR-ansvarlig",
                AppGroups.FoodAdmin => "Madansvarlig",
                AppGroups.MaterialAdmin => "Materialeansvarlig",
                AppGroups.PersonalAssistant => "Personlig assistent",
                AppGroups.User => "Deltager",
                AppGroups.McpUser => "MCP-adgang",
                _ => string.Empty,
            };
        }

        public static string ResolveGroupTitle(IEnumerable<string> roleNames)
        {
            foreach (var group in Enum.GetValues<AppGroups>())
            {
                if (roleNames.Contains(group.ToString()))
                {
                    return GetGroupTitle(group);
                }
            }

            return string.Empty;
        }
    }

}
