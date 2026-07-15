import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface TaxDefinition {
    id: string;
    organizationId: string;
    name: string;
    code: string;
    ratePercent: number;
    morTaxCode?: string | null;
    isActive: boolean;
    sortOrder: number;
    updatedAt: string;
}

export interface CreateTaxBody {
    name: string;
    code: string;
    ratePercent: number;
    morTaxCode?: string | null;
    sortOrder?: number;
}

export interface UpdateTaxBody {
    name: string;
    code: string;
    ratePercent: number;
    morTaxCode?: string | null;
    isActive: boolean;
    sortOrder: number;
}

@Injectable({ providedIn: 'root' })
export class MposTaxService {
    constructor(private readonly api: MposApiService) {}

    list(organizationId: string): Observable<ApiResponse<TaxDefinition[]>> {
        return this.api.get<TaxDefinition[]>(`/organizations/${organizationId}/taxes`, true);
    }

    create(organizationId: string, body: CreateTaxBody): Observable<ApiResponse<TaxDefinition>> {
        return this.api.post<TaxDefinition>(`/organizations/${organizationId}/taxes`, body, true);
    }

    update(organizationId: string, taxId: string, body: UpdateTaxBody): Observable<ApiResponse<TaxDefinition>> {
        return this.api.put<TaxDefinition>(`/organizations/${organizationId}/taxes/${taxId}`, body, true);
    }

    deactivate(organizationId: string, taxId: string): Observable<ApiResponse<unknown>> {
        return this.api.delete(`/organizations/${organizationId}/taxes/${taxId}`, true);
    }
}
