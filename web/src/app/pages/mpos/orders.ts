import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DrawerModule } from 'primeng/drawer';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { Branch, MposOrgService } from '../../core/services/mpos-org.service';
import { BranchMember, MposStaffService } from '../../core/services/mpos-staff.service';
import {
    MposOrdersService,
    OrderDetail,
    OrderListItem,
    OrderBranchSummary,
} from '../../core/services/mpos-orders.service';

@Component({
    selector: 'app-orders',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        TableModule,
        ButtonModule,
        SelectModule,
        TagModule,
        DrawerModule,
        DatePickerModule,
        ToastModule,
    ],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex flex-wrap items-center justify-between gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">Orders</h2>
                    <p class="text-muted-color mt-2 mb-0">Open drafts and paid tickets for this branch.</p>
                </div>
            </div>

            @if (!auth.canManageBranch()) {
                <p class="text-muted-color">Only organization admins and branch managers can view orders.</p>
            } @else {
                <div class="flex flex-wrap gap-3 mb-4">
                    @if (auth.isOrgAdmin()) {
                        <p-select
                            [options]="branches"
                            optionLabel="name"
                            optionValue="id"
                            [(ngModel)]="selectedBranchId"
                            placeholder="Branch"
                            styleClass="w-14rem"
                            (onChange)="onBranchChange()"
                        />
                    }
                    <p-select
                        [options]="statusOptions"
                        optionLabel="label"
                        optionValue="value"
                        [(ngModel)]="status"
                        styleClass="w-10rem"
                        (onChange)="loadOrders()"
                    />
                    <p-select
                        [options]="waiterOptions"
                        optionLabel="label"
                        optionValue="value"
                        [(ngModel)]="createdById"
                        placeholder="Waiter"
                        [showClear]="true"
                        styleClass="w-14rem"
                        (onChange)="loadOrders()"
                    />
                    <p-datepicker
                        [(ngModel)]="fromDate"
                        dateFormat="yy-mm-dd"
                        placeholder="From"
                        [showIcon]="true"
                        (onSelect)="loadOrders()"
                        (onClear)="loadOrders()"
                        [showClear]="true"
                    />
                    <p-datepicker
                        [(ngModel)]="toDate"
                        dateFormat="yy-mm-dd"
                        placeholder="To"
                        [showIcon]="true"
                        (onSelect)="loadOrders()"
                        (onClear)="loadOrders()"
                        [showClear]="true"
                    />
                    <p-button label="Refresh" icon="pi pi-refresh" [outlined]="true" (onClick)="loadOrders()" [loading]="loading()" />
                </div>

                @if (summary) {
                    <div class="grid grid-cols-12 gap-3 mb-4">
                        <div class="col-span-12 md:col-span-4">
                            <div class="summary-tile">
                                <span class="summary-label">Open drafts</span>
                                <span class="summary-value">{{ summary.openDrafts }}</span>
                            </div>
                        </div>
                        <div class="col-span-12 md:col-span-4">
                            <div class="summary-tile">
                                <span class="summary-label">Paid today</span>
                                <span class="summary-value">{{ summary.paidTodayCount }}</span>
                            </div>
                        </div>
                        <div class="col-span-12 md:col-span-4">
                            <div class="summary-tile">
                                <span class="summary-label">Revenue today</span>
                                <span class="summary-value">{{ summary.paidTodayRevenue | number: '1.2-2' }} ETB</span>
                            </div>
                        </div>
                    </div>
                }

                <p-table [value]="orders" [loading]="loading()" [paginator]="true" [rows]="pageSize" [totalRecords]="totalCount" [lazy]="true" (onLazyLoad)="onPage($event)">
                    <ng-template pTemplate="header">
                        <tr>
                            <th>Order</th>
                            <th>Time</th>
                            <th>Waiter</th>
                            <th>Customer</th>
                            <th>Total</th>
                            <th>Paid</th>
                            <th>Payment</th>
                            <th></th>
                        </tr>
                    </ng-template>
                    <ng-template pTemplate="body" let-row>
                        <tr>
                            <td>
                                <div class="font-semibold">{{ row.orderNumber }}</div>
                                <p-tag [value]="row.status" [severity]="statusSeverity(row.status)" />
                            </td>
                            <td>{{ row.createdAt | date: 'short' }}</td>
                            <td>{{ row.createdByName || '—' }}</td>
                            <td>{{ row.customerPhone || '—' }}</td>
                            <td>{{ row.totalAmount | number: '1.2-2' }}</td>
                            <td>{{ row.paidAmount | number: '1.2-2' }}</td>
                            <td>
                                <p-tag [value]="row.paymentStatus" [severity]="paymentSeverity(row.paymentStatus)" />
                                @if (row.paymentMethods?.length) {
                                    <div class="text-xs text-muted-color mt-1">{{ row.paymentMethods.join(', ') }}</div>
                                }
                            </td>
                            <td>
                                <p-button label="View" [text]="true" icon="pi pi-eye" (onClick)="openDetail(row)" />
                            </td>
                        </tr>
                    </ng-template>
                    <ng-template pTemplate="emptymessage">
                        <tr>
                            <td colspan="8" class="text-muted-color">No orders match these filters.</td>
                        </tr>
                    </ng-template>
                </p-table>
            }
        </div>

        <p-drawer [(visible)]="detailVisible" position="right" [style]="{ width: '28rem' }" header="Order detail">
            @if (detailLoading()) {
                <p class="text-muted-color">Loading…</p>
            } @else if (detail) {
                <div class="flex flex-col gap-3">
                    <div>
                        <div class="text-lg font-semibold">{{ detail.orderNumber }}</div>
                        <p-tag [value]="detail.status" [severity]="statusSeverity(detail.status)" />
                    </div>
                    <p class="m-0 text-sm"><strong>Customer:</strong> {{ detail.customerName || '—' }} · {{ detail.customerPhone || '—' }}</p>
                    <p class="m-0 text-sm"><strong>Total:</strong> {{ detail.totalAmount | number: '1.2-2' }} ETB</p>

                    <h4 class="m-0 mt-2">Lines</h4>
                    <ul class="m-0 p-0 list-none flex flex-col gap-2">
                        @for (line of detail.lines; track line.id) {
                            <li class="line-row">
                                <span>{{ line.name }} × {{ line.quantity }}</span>
                                <span>{{ line.lineTotal | number: '1.2-2' }}</span>
                            </li>
                        }
                    </ul>

                    <h4 class="m-0 mt-2">Payments</h4>
                    @if (!detail.payments.length) {
                        <p class="text-muted-color text-sm m-0">No payments yet.</p>
                    } @else {
                        <ul class="m-0 p-0 list-none flex flex-col gap-2">
                            @for (payment of detail.payments; track payment.id) {
                                <li class="line-row">
                                    <span>{{ payment.method }} · {{ payment.status }}</span>
                                    <span>{{ payment.amount | number: '1.2-2' }}</span>
                                </li>
                            }
                        </ul>
                    }
                </div>
            }
        </p-drawer>
    `,
    styles: [
        `
            .summary-tile {
                display: flex;
                flex-direction: column;
                gap: 0.35rem;
                padding: 0.9rem 1rem;
                border: 1px solid var(--surface-border);
                border-radius: 0.75rem;
                background: var(--surface-ground);
            }

            .summary-label {
                font-size: 0.75rem;
                color: var(--text-color-secondary);
                font-weight: 600;
                text-transform: uppercase;
                letter-spacing: 0.04em;
            }

            .summary-value {
                font-size: 1.25rem;
                font-weight: 700;
            }

            .line-row {
                display: flex;
                justify-content: space-between;
                gap: 1rem;
                padding: 0.55rem 0.65rem;
                border: 1px solid var(--surface-border);
                border-radius: 0.55rem;
                font-size: 0.85rem;
            }
        `,
    ],
})
export class OrdersPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly ordersApi = inject(MposOrdersService);
    private readonly orgApi = inject(MposOrgService);
    private readonly staffApi = inject(MposStaffService);
    private readonly messages = inject(MessageService);

    readonly loading = signal(false);
    readonly detailLoading = signal(false);

    branches: Branch[] = [];
    selectedBranchId = '';
    status = 'all';
    createdById: string | null = null;
    fromDate: Date | null = null;
    toDate: Date | null = null;
    page = 1;
    pageSize = 25;
    totalCount = 0;
    orders: OrderListItem[] = [];
    summary: OrderBranchSummary | null = null;
    waiterOptions: { label: string; value: string }[] = [];
    detailVisible = false;
    detail: OrderDetail | null = null;

    readonly statusOptions = [
        { label: 'All', value: 'all' },
        { label: 'Draft', value: 'Draft' },
        { label: 'Paid', value: 'Paid' },
        { label: 'Cancelled', value: 'Cancelled' },
    ];

    ngOnInit(): void {
        if (!this.auth.canManageBranch()) {
            return;
        }

        const session = this.auth.getSession();
        this.selectedBranchId = session?.branchId || '';

        if (this.auth.isOrgAdmin() && session?.organizationId) {
            this.orgApi.listBranches(session.organizationId).subscribe((response) => {
                this.branches = response.success ? response.data ?? [] : [];
                if (!this.selectedBranchId && this.branches[0]) {
                    this.selectedBranchId = this.branches[0].id;
                }
                this.onBranchChange();
            });
        } else if (this.selectedBranchId) {
            this.onBranchChange();
        }
    }

    onBranchChange(): void {
        if (!this.selectedBranchId) {
            return;
        }

        this.staffApi.listBranchMembers(this.selectedBranchId).subscribe((response) => {
            const members: BranchMember[] = response.success ? response.data ?? [] : [];
            this.waiterOptions = members.map((m) => ({
                label: `${m.fullName || m.phone} (${m.role})`,
                value: m.userId,
            }));
        });

        this.page = 1;
        this.loadOrders();
    }

    loadOrders(): void {
        if (!this.selectedBranchId) {
            return;
        }

        this.loading.set(true);
        this.ordersApi
            .list(this.selectedBranchId, {
                status: this.status,
                createdById: this.createdById || undefined,
                from: this.fromDate ? this.toIsoDate(this.fromDate) : undefined,
                to: this.toDate ? this.toIsoDate(this.toDate) : undefined,
                page: this.page,
                pageSize: this.pageSize,
                includeSummary: true,
            })
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success || !response.data) {
                        this.messages.add({ severity: 'error', summary: 'Orders', detail: response.message || 'Failed to load orders.' });
                        return;
                    }

                    this.orders = response.data.items;
                    this.totalCount = response.data.totalCount;
                    this.summary = response.data.summary ?? null;
                },
                error: () => this.messages.add({ severity: 'error', summary: 'Orders', detail: 'Failed to load orders.' }),
            });
    }

    onPage(event: { first?: number | null; rows?: number | null }): void {
        const rows = event.rows ?? this.pageSize;
        const first = event.first ?? 0;
        this.pageSize = rows;
        this.page = Math.floor(first / rows) + 1;
        this.loadOrders();
    }

    openDetail(row: OrderListItem): void {
        this.detailVisible = true;
        this.detail = null;
        this.detailLoading.set(true);
        this.ordersApi
            .getById(row.id)
            .pipe(finalize(() => this.detailLoading.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success || !response.data) {
                        this.messages.add({ severity: 'error', summary: 'Order', detail: response.message || 'Failed to load order.' });
                        return;
                    }
                    this.detail = response.data;
                },
                error: () => this.messages.add({ severity: 'error', summary: 'Order', detail: 'Failed to load order.' }),
            });
    }

    statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (status) {
            case 'Paid':
                return 'success';
            case 'Draft':
                return 'warn';
            case 'Cancelled':
                return 'danger';
            default:
                return 'secondary';
        }
    }

    paymentSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (status) {
            case 'Paid':
                return 'success';
            case 'Pending':
                return 'info';
            case 'Unpaid':
                return 'warn';
            default:
                return 'secondary';
        }
    }

    private toIsoDate(date: Date): string {
        const y = date.getFullYear();
        const m = String(date.getMonth() + 1).padStart(2, '0');
        const d = String(date.getDate()).padStart(2, '0');
        return `${y}-${m}-${d}`;
    }
}
