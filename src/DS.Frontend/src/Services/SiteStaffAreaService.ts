import { apiDelete, apiGet, apiPut } from "@/lib/api";

export interface SiteStaffArea {
    positionId: number;
    publicName: string;
    sortOrder: number;
    logoFileId: number | null;
    logoPublicId: string | null;
    openSpots: number | null;
}

export interface SiteStaffAreaInput {
    publicName: string;
    sortOrder: number;
    logoFileId: number | null;
    openSpots: number | null;
}

export default class SiteStaffAreaService {
    async getAreas(): Promise<SiteStaffArea[]> {
        const data = await apiGet<SiteStaffArea[]>("/api/v1/site/staff-areas");

        return Array.isArray(data) ? data : [];
    }

    async setArea(positionId: number, data: SiteStaffAreaInput): Promise<SiteStaffArea> {
        return await apiPut<SiteStaffArea>(`/api/v1/site/staff-areas/${positionId}`, data);
    }

    async removeArea(positionId: number): Promise<void> {
        await apiDelete<void>(`/api/v1/site/staff-areas/${positionId}`);
    }
}
