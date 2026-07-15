import { Injectable } from '@angular/core';

import { Observable } from 'rxjs';

import { ApiResponse, MposApiService } from './mpos-api.service';

export interface MenuCategory {
    id: string;
    organizationId: string;
    branchId?: string;
    name: string;
    sortOrder: number;
    isActive: boolean;
    updatedAt: string;
}

export interface MenuItemTax {
    id: string;
    name: string;
    code: string;
    ratePercent: number;
    morTaxCode?: string | null;
}

export interface BranchMenuItem {
    id: string;
    categoryId: string;
    categoryName: string;
    name: string;
    description?: string;
    price: number;
    sku?: string;
    imageUrl?: string;
    taxes: MenuItemTax[];
    trackInventory: boolean;
    stockOnHand?: number;
    isBranchSpecific: boolean;
    isAvailable: boolean;
    sortOrder: number;
    updatedAt: string;
}

export interface BranchMenuSync {
    items: BranchMenuItem[];
    syncedAt: string;
}

@Injectable({ providedIn: 'root' })
export class MposMenuService {
    constructor(private readonly api: MposApiService) {}

    listOrgCategories(organizationId: string): Observable<ApiResponse<MenuCategory[]>> {
        return this.api.get<MenuCategory[]>(`/organizations/${organizationId}/menu/categories`, true);
    }

    listBranchCategories(branchId: string): Observable<ApiResponse<MenuCategory[]>> {
        return this.api.get<MenuCategory[]>(`/branches/${branchId}/menu/categories`, true);
    }

    listBranchMenu(branchId: string): Observable<ApiResponse<BranchMenuSync>> {
        return this.api.get<BranchMenuSync>(`/branches/${branchId}/menu`, true);
    }

    createOrgCategory(organizationId: string, name: string, sortOrder = 0): Observable<ApiResponse<MenuCategory>> {
        return this.api.post<MenuCategory>(`/organizations/${organizationId}/menu/categories`, { name, sortOrder }, true);
    }

    createBranchCategory(branchId: string, name: string, sortOrder = 0): Observable<ApiResponse<MenuCategory>> {
        return this.api.post<MenuCategory>(`/branches/${branchId}/menu/categories`, { name, sortOrder }, true);
    }

    createOrgItem(
        organizationId: string,
        body: {
            categoryId: string;
            name: string;
            price: number;
            description?: string;
            sku?: string;
            imageUrl?: string;
            taxIds?: string[];
            trackInventory?: boolean;
            initialStock?: number;
        }
    ): Observable<ApiResponse<unknown>> {
        return this.api.post(`/organizations/${organizationId}/menu/items`, body, true);
    }

    createBranchItem(
        branchId: string,
        body: {
            categoryId: string;
            name: string;
            price: number;
            description?: string;
            sku?: string;
            imageUrl?: string;
            taxIds?: string[];
            trackInventory?: boolean;
            initialStock?: number;
        }
    ): Observable<ApiResponse<unknown>> {
        return this.api.post(`/branches/${branchId}/menu/items`, body, true);
    }

    updateItem(
        itemId: string,
        body: {
            categoryId: string;
            name: string;
            price: number;
            description?: string | null;
            sku?: string | null;
            imageUrl?: string | null;
            taxIds: string[];
            trackInventory: boolean;
            isActive: boolean;
        }
    ): Observable<ApiResponse<unknown>> {
        return this.api.put(`/menu/items/${itemId}`, body, true);
    }
}
