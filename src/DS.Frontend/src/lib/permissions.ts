import { useMeStore } from "@/Stores/MeStore";
import { AppRole, type AppGroupName, type AppRoleName } from "@/lib/roles";
import type { ActivityTeamDto, MeDto } from "@/types";

type CurrentUser = MeDto | null | undefined;

export function hasAppRole(me: CurrentUser, role: AppRoleName): boolean {
    return me?.appRoles.includes(role) ?? false;
}

export function hasAnyAppRole(me: CurrentUser, roles: readonly AppRoleName[]): boolean {
    return roles.some((role) => hasAppRole(me, role));
}

export function hasGroup(me: CurrentUser, group: AppGroupName): boolean {
    return me?.roles.includes(group) ?? false;
}

export function canManageTeam(me: CurrentUser, team: Pick<ActivityTeamDto, "members">): boolean {
    if (!me) return false;
    if (hasAppRole(me, AppRole.ActivityAdmin)) return true;

    return team.members.some((member) => member.userId === me.id && member.isAdmin);
}

export function usePermissions() {
    const meStore = useMeStore();

    return {
        hasAppRole: (role: AppRoleName) => hasAppRole(meStore.Me, role),
        hasAnyAppRole: (roles: readonly AppRoleName[]) => hasAnyAppRole(meStore.Me, roles),
        hasGroup: (group: AppGroupName) => hasGroup(meStore.Me, group),
        canManageTeam: (team: Pick<ActivityTeamDto, "members">) => canManageTeam(meStore.Me, team)
    };
}
