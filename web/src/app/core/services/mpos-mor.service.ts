import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface MorSettings {
    organizationId: string;
    isConfigured: boolean;
    sellerLegalName: string;
    sellerEmail: string;
    sellerPhone: string;
    sellerRegion: string;
    sellerWoreda: string;
    sellerVatNumber: string;
    systemNumber: string;
    systemType: string;
    documentNumber: number;
    invoiceCounter: number;
    morBaseUrl?: string;
}

export interface UpsertMorSettingsBody {
    morClientId?: string;
    morClientSecret?: string;
    morApiKey?: string;
    sellerLegalName: string;
    sellerEmail: string;
    sellerPhone: string;
    sellerRegion: string;
    sellerWoreda: string;
    sellerVatNumber: string;
    systemNumber: string;
    systemType?: string;
    morBaseUrl?: string;
}

@Injectable({ providedIn: 'root' })
export class MposMorService {
    constructor(private readonly api: MposApiService) {}

    getSettings(organizationId: string): Observable<ApiResponse<MorSettings>> {
        return this.api.get<MorSettings>(`/organizations/${organizationId}/mor-settings`, true);
    }

    upsertSettings(organizationId: string, body: UpsertMorSettingsBody): Observable<ApiResponse<MorSettings>> {
        return this.api.put<MorSettings>(`/organizations/${organizationId}/mor-settings`, body, true);
    }
}
