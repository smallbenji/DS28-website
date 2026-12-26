import { apiGet, apiPut } from "@/lib/api";

export interface SiteProgramItem {
    startTime: string;
    title: string;
    description: string;
    icon: string | null;
    isLeadersOnly: boolean;
}

export interface SiteProgramDayInput {
    title: string;
    description: string;
    isPublished: boolean;
    items: SiteProgramItem[];
}

export interface SiteProgramDay extends SiteProgramDayInput {
    campDayId: number;
    date: string;
}

export default class SiteProgramService {
    async list(): Promise<SiteProgramDay[]> {
        return await apiGet<SiteProgramDay[]>("/api/v1/site/program");
    }

    async save(campDayId: number, day: SiteProgramDayInput): Promise<SiteProgramDay> {
        return await apiPut<SiteProgramDay>(`/api/v1/site/program/${campDayId}`, day);
    }
}
