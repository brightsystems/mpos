import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ApiResponse<T> {
    success: boolean;
    data?: T;
    message?: string;
    errors?: string[];
}

@Injectable({ providedIn: 'root' })
export class MposApiService {
    constructor(private readonly http: HttpClient) {}

    post<T>(path: string, body: unknown, authenticated = false): Observable<ApiResponse<T>> {
        return this.http.post<ApiResponse<T>>(`${environment.apiBaseUrl}${path}`, body, {
            headers: this.headers(authenticated),
        });
    }

    put<T>(path: string, body: unknown, authenticated = false): Observable<ApiResponse<T>> {
        return this.http.put<ApiResponse<T>>(`${environment.apiBaseUrl}${path}`, body, {
            headers: this.headers(authenticated),
        });
    }

    get<T>(path: string, authenticated = false): Observable<ApiResponse<T>> {
        return this.http.get<ApiResponse<T>>(`${environment.apiBaseUrl}${path}`, {
            headers: this.headers(authenticated),
        });
    }

    delete<T>(path: string, authenticated = false): Observable<ApiResponse<T>> {
        return this.http.delete<ApiResponse<T>>(`${environment.apiBaseUrl}${path}`, {
            headers: this.headers(authenticated),
        });
    }

    private headers(authenticated: boolean): HttpHeaders {
        let headers = new HttpHeaders({ 'Content-Type': 'application/json' });

        headers = headers
            .set('X-App-Id', environment.appId)
            .set('X-App-Secret', environment.appSecret);

        if (!authenticated) {
            return headers;
        }

        const raw = localStorage.getItem('mpos_session');

        if (!raw) {
            return headers;
        }

        const session = JSON.parse(raw) as {
            accessToken: string;
            organizationId?: string;
            branchId?: string;
        };

        headers = headers.set('Authorization', `Bearer ${session.accessToken}`);

        if (session.organizationId) {
            headers = headers.set('X-Organization-Id', session.organizationId);
        }

        if (session.branchId) {
            headers = headers.set('X-Branch-Id', session.branchId);
        }

        return headers;
    }
}
