import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface Organization {
    id: string;
    name: string;
    type: string;
    tin: string;
    settlementLevel: string;
    platformFeePercent: number;
    isActive: boolean;
    createdAt: string;
}

export interface Branch {
    id: string;
    organizationId: string;
    name: string;
    address?: string;
    city?: string;
    phone?: string;
    timezone?: string;
    tin?: string;
    effectiveTin: string;
    isActive: boolean;
    createdAt: string;
}

export interface BankAccount {
    id: string;
    bankName: string;
    accountNumber: string;
    accountHolderName: string;
    branchCode?: string;
}

export interface UpdateOrganizationBody {
    name: string;
    type: string;
    tin: string;
    settlementLevel: string;
}

@Injectable({ providedIn: 'root' })
export class MposOrgService {
    constructor(private readonly api: MposApiService) {}

    listMyOrganizations(): Observable<ApiResponse<Organization[]>> {
        return this.api.get<Organization[]>('/organizations', true);
    }

    getOrganization(organizationId: string): Observable<ApiResponse<Organization>> {
        return this.api.get<Organization>(`/organizations/${organizationId}`, true);
    }

    updateOrganization(organizationId: string, body: UpdateOrganizationBody): Observable<ApiResponse<Organization>> {
        return this.api.put<Organization>(`/organizations/${organizationId}`, body, true);
    }

    getBankAccount(organizationId: string): Observable<ApiResponse<BankAccount | null>> {
        return this.api.get<BankAccount | null>(`/organizations/${organizationId}/bank-account`, true);
    }

    upsertBankAccount(
        organizationId: string,
        body: { bankName: string; accountNumber: string; accountHolderName: string; branchCode?: string }
    ): Observable<ApiResponse<BankAccount>> {
        return this.api.put<BankAccount>(`/organizations/${organizationId}/bank-account`, body, true);
    }

    listBranches(organizationId: string): Observable<ApiResponse<Branch[]>> {
        return this.api.get<Branch[]>(`/organizations/${organizationId}/branches`, true);
    }

    getBranch(branchId: string): Observable<ApiResponse<Branch>> {
        return this.api.get<Branch>(`/branches/${branchId}`, true);
    }

    createBranch(
        organizationId: string,
        body: { name: string; address?: string; city?: string; phone?: string; timezone?: string }
    ): Observable<ApiResponse<Branch>> {
        return this.api.post<Branch>(`/organizations/${organizationId}/branches`, body, true);
    }
}
