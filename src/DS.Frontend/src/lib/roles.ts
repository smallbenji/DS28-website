export const AppGroup = {
    SysAdmin: "SysAdmin",
    CampAdmin: "CampAdmin",
    EventAdmin: "EventAdmin",
    ActivityAdmin: "ActivityAdmin",
    ActivityUser: "ActivityUser",
    FinanceAdmin: "FinanceAdmin",
    PRAdmin: "PRAdmin",
    FoodAdmin: "FoodAdmin",
    PersonalAssistant: "PersonalAssistant",
    User: "User",
    McpUser: "McpUser"
} as const;

export type AppGroupName = (typeof AppGroup)[keyof typeof AppGroup];

export const AppRole = {
    UsersView: "UsersView",
    UsersCreate: "UsersCreate",
    UsersLock: "UsersLock",
    UsersDelete: "UsersDelete",
    UsersResetPassword: "UsersResetPassword",
    UsersEditProfilePicture: "UsersEditProfilePicture",

    GroupsView: "GroupsView",
    GroupsCreate: "GroupsCreate",
    GroupsDelete: "GroupsDelete",
    PreSignupManage: "PreSignupManage",

    OrgView: "OrgView",
    OrgManage: "OrgManage",

    BoardView: "BoardView",
    BoardViewAll: "BoardViewAll",

    ActivityView: "ActivityView",
    ActivityAdmin: "ActivityAdmin",

    AuditLogView: "AuditLogView",
    ExportsView: "ExportsView",
    AdminAccess: "AdminAccess",
    OpenIddictManage: "OpenIddictManage",

    WordPressEditor: "WordPressEditor",
    WordPressAdmin: "WordPressAdmin",
    SiteStaffManage: "SiteStaffManage",

    HangfireView: "HangfireView",
    HangfireManage: "HangfireManage",

    MaterialView: "MaterialView",
    MaterialCreate: "MaterialCreate",
    MaterialDelete: "MaterialDelete",

    FinanceView: "FinanceView",
    FinanceManage: "FinanceManage"
} as const;

export type AppRoleName = (typeof AppRole)[keyof typeof AppRole];
