import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface BranchMember {
    userId: string;
    phone: string;
    fullName?: string;
    role: string;
    isActive: boolean;
}

export interface ShiftQrResponse {
    branchId: string;
    userId: string;
    qrPayload: string;
    expiresAt: string;
    memberName: string;
    role: string;
}

@Injectable({ providedIn: 'root' })
export class MposStaffService {
    constructor(private readonly api: MposApiService) {}

    listBranchMembers(branchId: string): Observable<ApiResponse<BranchMember[]>> {
        return this.api.get<BranchMember[]>(`/branches/${branchId}/members`, true);
    }

    assignBranchMember(branchId: string, phone: string, role: string): Observable<ApiResponse<BranchMember>> {
        return this.api.post<BranchMember>(`/branches/${branchId}/members`, { phone, role }, true);
    }

    generateShiftQr(branchId: string, userId: string): Observable<ApiResponse<ShiftQrResponse>> {
        return this.api.post<ShiftQrResponse>(`/branches/${branchId}/members/${userId}/shift-qr`, {}, true);
    }
}
