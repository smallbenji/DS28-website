import { apiDelete, apiGet, apiPut } from "@/lib/api";
import type { District, ImageReferenceDto } from "@/types";

export interface SiteStaffCandidate {
    userId: string;
    firstName: string;
    lastName: string;
    profilePicture: ImageReferenceDto | null;
    positionTitle: string | null;
    areaName: string | null;
    groupDistrict: District | null;
    isListed: boolean;
    title: string | null;
    district: District | null;
    sortOrder: number;
}

export interface SiteStaffMemberInput {
    title: string | null;
    district: District | null;
    sortOrder: number;
}

export default class SiteStaffService {
    async getCandidates(): Promise<SiteStaffCandidate[]> {
        const data = await apiGet<SiteStaffCandidate[]>("/api/v1/site/staff");

        return Array.isArray(data) ? data : [];
    }

    async setMember(userId: string, data: SiteStaffMemberInput): Promise<void> {
        await apiPut<void>(`/api/v1/site/staff/${encodeURIComponent(userId)}`, data);
    }

    async removeMember(userId: string): Promise<void> {
        await apiDelete<void>(`/api/v1/site/staff/${encodeURIComponent(userId)}`);
    }
}
