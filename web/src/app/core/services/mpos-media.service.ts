import { Injectable } from '@angular/core';
import { createClient, SupabaseClient } from '@supabase/supabase-js';
import { environment } from '../../../environments/environment';

export interface MenuImageUploadResult {
    /** Public URL saved on MenuItem.ImageUrl */
    publicUrl: string;
    /** Storage object path (image id / key within the bucket) */
    path: string;
}

@Injectable({ providedIn: 'root' })
export class MposMediaService {
    private readonly client: SupabaseClient | null;

    constructor() {
        const url = environment.supabase?.url?.trim();
        const key = environment.supabase?.anonKey?.trim();
        this.client = url && key ? createClient(url, key) : null;
    }

    get isConfigured(): boolean {
        return this.client !== null;
    }

    async uploadMenuImage(file: File, organizationId: string): Promise<MenuImageUploadResult> {
        if (!this.client) {
            throw new Error('Supabase is not configured. Set environment.supabase.url and anonKey.');
        }

        if (!file.type.startsWith('image/')) {
            throw new Error('Only image files are allowed.');
        }

        const maxBytes = 5 * 1024 * 1024;
        if (file.size > maxBytes) {
            throw new Error('Image must be 5 MB or smaller.');
        }

        const bucket = environment.supabase.menuBucket || 'menu-images';
        const ext = this.extensionFor(file);
        const path = `${organizationId}/${crypto.randomUUID()}${ext}`;

        const { error } = await this.client.storage.from(bucket).upload(path, file, {
            cacheControl: '3600',
            upsert: false,
            contentType: file.type || 'image/jpeg',
        });

        if (error) {
            throw new Error(error.message);
        }

        const { data } = this.client.storage.from(bucket).getPublicUrl(path);

        return { publicUrl: data.publicUrl, path };
    }

    private extensionFor(file: File): string {
        const fromName = file.name.includes('.') ? `.${file.name.split('.').pop()!.toLowerCase()}` : '';
        if (fromName && fromName.length <= 5) {
            return fromName;
        }

        switch (file.type) {
            case 'image/png':
                return '.png';
            case 'image/webp':
                return '.webp';
            case 'image/gif':
                return '.gif';
            default:
                return '.jpg';
        }
    }
}
