import { Injectable } from '@angular/core';

import { Observable, tap } from 'rxjs';

import { ApiResponse, MposApiService } from './mpos-api.service';



export interface AuthTokens {

    accessToken: string;

    refreshToken: string;

    expiresInSeconds: number;

    user: { id: string; phone: string; fullName?: string };

    memberships: Array<{

        organizationId: string;

        organizationName: string;

        organizationRole?: string;

        branchId?: string;

        branchName?: string;

        branchRole?: string;

    }>;

}



export interface MposSession {

    accessToken: string;

    refreshToken: string;

    organizationId: string;

    organizationName: string;

    organizationRole?: string;

    branchId: string;

    branchName: string;

    branchRole?: string;

    userPhone: string;

    userName?: string;

}



@Injectable({ providedIn: 'root' })

export class MposAuthService {

    constructor(private readonly api: MposApiService) {}



    requestOtp(phone: string): Observable<ApiResponse<{ requestId: string; expiresInSeconds: number; devOtp?: string }>> {

        return this.api.post('/auth/otp/request', { phone });

    }



    verifyOtp(requestId: string, code: string, deviceId: string): Observable<ApiResponse<AuthTokens>> {

        return this.api.post<AuthTokens>('/auth/otp/verify', { requestId, code, deviceId }).pipe(

            tap((response) => {

                if (response.success && response.data) {

                    this.persistSession(response.data);

                }

            })

        );

    }



    getSession(): MposSession | null {

        const raw = localStorage.getItem('mpos_session');



        return raw ? (JSON.parse(raw) as MposSession) : null;

    }



    isLoggedIn(): boolean {

        const session = this.getSession();



        return !!session?.accessToken;

    }



    isOrgAdmin(): boolean {

        const session = this.getSession();



        return session?.organizationRole === 'Owner' || session?.organizationRole === 'OrgAdmin';

    }



    canManageBranch(): boolean {

        const session = this.getSession();



        return this.isOrgAdmin() || session?.branchRole === 'BranchManager';

    }



    displayRole(session: MposSession | null = this.getSession()): string {

        if (!session) {

            return '';

        }



        if (session.organizationRole === 'Owner') {

            return 'Organization owner';

        }



        if (session.organizationRole === 'OrgAdmin') {

            return 'Organization admin';

        }



        if (session.branchRole === 'BranchManager') {

            return 'Branch manager';

        }



        if (session.branchRole) {

            return session.branchRole;

        }



        return 'Member';

    }



    logout(): void {

        localStorage.removeItem('mpos_session');

    }



    private persistSession(tokens: AuthTokens): void {

        const membership =
            tokens.memberships.find((item) => item.organizationRole) ??
            tokens.memberships.find((item) => item.branchId) ??
            tokens.memberships[0];



        const session: MposSession = {

            accessToken: tokens.accessToken,

            refreshToken: tokens.refreshToken,

            organizationId: membership?.organizationId ?? '',

            organizationName: membership?.organizationName ?? '',

            organizationRole: membership?.organizationRole,

            branchId: membership?.branchId ?? '',

            branchName: membership?.branchName ?? '',

            branchRole: membership?.branchRole,

            userPhone: tokens.user.phone,

            userName: tokens.user.fullName,

        };



        localStorage.setItem('mpos_session', JSON.stringify(session));

    }

}

