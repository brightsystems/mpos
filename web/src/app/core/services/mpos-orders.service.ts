import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse, MposApiService } from './mpos-api.service';

export interface OrderListItem {
    id: string;
    orderNumber: string;
    status: string;
    createdAt: string;
    createdById?: string | null;
    createdByName?: string | null;
    customerPhone?: string | null;
    totalAmount: number;
    paidAmount: number;
    paymentStatus: string;
    paymentMethods: string[];
}

export interface OrderBranchSummary {
    openDrafts: number;
    paidTodayCount: number;
    paidTodayRevenue: number;
}

export interface PagedOrders {
    items: OrderListItem[];
    page: number;
    pageSize: number;
    totalCount: number;
    summary?: OrderBranchSummary | null;
}

export interface OrderLineTax {
    id: string;
    name: string;
    code: string;
    ratePercent: number;
    morTaxCode?: string | null;
    amount: number;
}

export interface OrderLine {
    id: string;
    menuItemId: string;
    name: string;
    unitPrice: number;
    quantity: number;
    taxAmount: number;
    lineTotal: number;
    taxes: OrderLineTax[];
}

export interface OrderPayment {
    id: string;
    method: string;
    status: string;
    amount: number;
    receivedAmount?: number | null;
    changeAmount?: number | null;
    paidAt?: string | null;
}

export interface OrderDetail {
    id: string;
    organizationId: string;
    branchId: string;
    orderNumber: string;
    status: string;
    customerPhone?: string | null;
    customerName?: string | null;
    customerTin?: string | null;
    subtotal: number;
    taxAmount: number;
    totalAmount: number;
    lines: OrderLine[];
    payments: OrderPayment[];
    createdAt: string;
    updatedAt: string;
    createdById?: string | null;
    createdByName?: string | null;
}

export interface ListOrdersParams {
    status?: string;
    createdById?: string;
    from?: string;
    to?: string;
    page?: number;
    pageSize?: number;
    includeSummary?: boolean;
}

@Injectable({ providedIn: 'root' })
export class MposOrdersService {
    constructor(private readonly api: MposApiService) {}

    list(branchId: string, params: ListOrdersParams = {}): Observable<ApiResponse<PagedOrders>> {
        const query = new URLSearchParams();
        if (params.status) {
            query.set('status', params.status);
        }
        if (params.createdById) {
            query.set('createdById', params.createdById);
        }
        if (params.from) {
            query.set('from', params.from);
        }
        if (params.to) {
            query.set('to', params.to);
        }
        if (params.page) {
            query.set('page', String(params.page));
        }
        if (params.pageSize) {
            query.set('pageSize', String(params.pageSize));
        }
        if (params.includeSummary) {
            query.set('includeSummary', 'true');
        }

        const qs = query.toString();
        return this.api.get<PagedOrders>(`/branches/${branchId}/orders${qs ? `?${qs}` : ''}`, true);
    }

    getById(orderId: string): Observable<ApiResponse<OrderDetail>> {
        return this.api.get<OrderDetail>(`/orders/${orderId}`, true);
    }
}
