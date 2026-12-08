import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api';
import type { StoredFileDto } from '@/types';

export type SitePageType = 'Page' | 'News';
export type SitePageStatus = 'Draft' | 'Published';

export interface SitePageListItem {
    id: number;
    slug: string;
    type: SitePageType;
    title: string;
    status: SitePageStatus;
    publishedAt: string | null;
    menuOrder: number | null;
    updatedAt: string;
}

export interface SitePage extends SitePageListItem {
    summary: string | null;
    bodyHtml: string;
    heroImageFileId: number | null;
    heroImagePublicId: string | null;
    seoDescription: string | null;
}

export interface SitePageInput {
    slug: string;
    type: SitePageType;
    title: string;
    summary: string | null;
    bodyHtml: string;
    heroImageFileId: number | null;
    publishedAt: string | null;
    menuOrder: number | null;
    seoDescription: string | null;
}

export default class SitePageService {
    async list(): Promise<SitePageListItem[]> {
        return await apiGet<SitePageListItem[]>('/api/v1/site/pages');
    }

    async get(id: number): Promise<SitePage> {
        return await apiGet<SitePage>(`/api/v1/site/pages/${id}`);
    }

    async create(page: SitePageInput): Promise<SitePage> {
        return await apiPost<SitePage>('/api/v1/site/pages', page);
    }

    async update(id: number, page: SitePageInput): Promise<SitePage> {
        return await apiPut<SitePage>(`/api/v1/site/pages/${id}`, page);
    }

    async publish(id: number): Promise<SitePage> {
        return await apiPost<SitePage>(`/api/v1/site/pages/${id}/publish`);
    }

    async unpublish(id: number): Promise<SitePage> {
        return await apiPost<SitePage>(`/api/v1/site/pages/${id}/unpublish`);
    }

    async remove(id: number): Promise<void> {
        await apiDelete<void>(`/api/v1/site/pages/${id}`);
    }

    async uploadImage(file: File): Promise<StoredFileDto> {
        const formData = new FormData();
        formData.append('file', file);

        return await apiPost<StoredFileDto>('/api/v1/files/site', formData, {
            headers: { 'Content-Type': undefined }
        });
    }

    publicImageUrl(publicId: string): string {
        return `${window.location.origin}/api/v1/files/public/${publicId}`;
    }
}
