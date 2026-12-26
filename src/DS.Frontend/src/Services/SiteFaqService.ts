import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api';

export interface SiteFaqItem {
    id: number;
    question: string;
    answerHtml: string;
    sortOrder: number;
    isPublished: boolean;
    updatedAt: string;
}

export interface SiteFaqItemInput {
    question: string;
    answerHtml: string;
    isPublished: boolean;
}

export default class SiteFaqService {
    async list(): Promise<SiteFaqItem[]> {
        return await apiGet<SiteFaqItem[]>('/api/v1/site/faq');
    }

    async create(item: SiteFaqItemInput): Promise<SiteFaqItem> {
        return await apiPost<SiteFaqItem>('/api/v1/site/faq', item);
    }

    async update(id: number, item: SiteFaqItemInput): Promise<SiteFaqItem> {
        return await apiPut<SiteFaqItem>(`/api/v1/site/faq/${id}`, item);
    }

    async setOrder(ids: number[]): Promise<SiteFaqItem[]> {
        return await apiPut<SiteFaqItem[]>('/api/v1/site/faq/order', { ids });
    }

    async remove(id: number): Promise<void> {
        await apiDelete<void>(`/api/v1/site/faq/${id}`);
    }
}
