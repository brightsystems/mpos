import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface PaymentSettings {
    organizationId: string;
    enableCash: boolean;
    enableChapa: boolean;
    enableTelebirr: boolean;
    hasTelebirrCredentials: boolean;
    telebirrFabricAppId?: string | null;
    telebirrMerchantAppId?: string | null;
    telebirrMerchantCode?: string | null;
    telebirrBaseUrl?: string | null;
    telebirrWebBaseUrl?: string | null;
}

export interface UpsertPaymentSettingsBody {
    enableCash: boolean;
    enableChapa: boolean;
    enableTelebirr: boolean;
    telebirrFabricAppId?: string | null;
    telebirrFabricAppSecret?: string | null;
    telebirrMerchantAppId?: string | null;
    telebirrMerchantCode?: string | null;
    telebirrPrivateKeyPem?: string | null;
    telebirrBaseUrl?: string | null;
    telebirrWebBaseUrl?: string | null;
}

export interface BranchPaymentMethods {
    cash: boolean;
    chapa: boolean;
    telebirr: boolean;
}

@Injectable({ providedIn: 'root' })
export class MposPaymentSettingsService {
    constructor(private readonly api: MposApiService) {}

    get(organizationId: string): Observable<ApiResponse<PaymentSettings>> {
        return this.api.get<PaymentSettings>(`/organizations/${organizationId}/payment-settings`, true);
    }

    upsert(organizationId: string, body: UpsertPaymentSettingsBody): Observable<ApiResponse<PaymentSettings>> {
        return this.api.put<PaymentSettings>(`/organizations/${organizationId}/payment-settings`, body, true);
    }

    getBranchMethods(branchId: string): Observable<ApiResponse<BranchPaymentMethods>> {
        return this.api.get<BranchPaymentMethods>(`/branches/${branchId}/payment-methods`, true);
    }
}
