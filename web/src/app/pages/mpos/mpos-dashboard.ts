import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { ProgressBarModule } from 'primeng/progressbar';
import { finalize, switchMap, of, catchError } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { MposSetupService, SetupStatus } from '../../core/services/mpos-setup.service';
import { MposOrdersService, OrderBranchSummary } from '../../core/services/mpos-orders.service';
import { MposOrgService } from '../../core/services/mpos-org.service';
import { environment } from '../../../environments/environment';

@Component({
    selector: 'app-mpos-dashboard',
    standalone: true,
    imports: [CommonModule, RouterModule, CardModule, TagModule, ProgressBarModule],
    template: `
        <div class="grid grid-cols-12 gap-4">
            <div class="col-span-12">
                <h1 class="text-3xl font-semibold m-0">Dashboard</h1>
                <p class="text-muted-color mt-2 mb-0">
                    Welcome back{{ session?.userName ? ', ' + session?.userName : '' }}.
                    @if (auth.isOrgAdmin()) {
                        Complete organization setup to start accepting payments with fiscal invoices.
                    } @else {
                        Use the sidebar to manage branch staff, menu, and shift QR codes.
                    }
                </p>
            </div>

            @if (auth.canManageBranch() && orderSummary) {
                <div class="col-span-12">
                    <div class="grid grid-cols-12 gap-3">
                        <div class="col-span-12 md:col-span-4">
                            <a routerLink="/orders" class="dash-stat-card">
                                <span class="dash-stat-label">Open drafts</span>
                                <span class="dash-stat-value">{{ orderSummary.openDrafts }}</span>
                            </a>
                        </div>
                        <div class="col-span-12 md:col-span-4">
                            <a routerLink="/orders" class="dash-stat-card">
                                <span class="dash-stat-label">Paid today</span>
                                <span class="dash-stat-value">{{ orderSummary.paidTodayCount }}</span>
                            </a>
                        </div>
                        <div class="col-span-12 md:col-span-4">
                            <a routerLink="/orders" class="dash-stat-card">
                                <span class="dash-stat-label">Revenue today</span>
                                <span class="dash-stat-value">{{ orderSummary.paidTodayRevenue | number: '1.2-2' }} ETB</span>
                            </a>
                        </div>
                    </div>
                </div>
            }

            @if (auth.isOrgAdmin() && setup) {
                <div class="col-span-12">
                    <p-card header="Organization setup">
                        <div class="mb-4">
                            <div class="flex justify-between items-center mb-2">
                                <span class="text-sm font-medium">{{ setup.completedCount }} of {{ setup.totalCount }} complete</span>
                                @if (setup.complete) {
                                    <p-tag value="Ready" severity="success" />
                                }
                            </div>
                            <p-progressbar [value]="setupProgress()" [showValue]="false" styleClass="h-2" />
                        </div>
                        <ul class="m-0 p-0 list-none flex flex-col gap-2">
                            @for (step of setup.steps; track step.id) {
                                <li>
                                    <a [routerLink]="step.route" class="setup-step-link">
                                        <span class="setup-step-icon" [class.setup-step-icon-done]="step.complete">
                                            <i [class]="step.complete ? 'pi pi-check' : 'pi pi-circle'"></i>
                                        </span>
                                        <span class="setup-step-label">{{ step.label }}</span>
                                        @if (!step.complete) {
                                            <span class="setup-step-action">Set up →</span>
                                        }
                                    </a>
                                </li>
                            }
                        </ul>
                    </p-card>
                </div>
            }

            <div class="col-span-12 lg:col-span-6">
                <p-card header="Your session">
                    <p class="m-0 mb-2"><strong>Phone:</strong> {{ session?.userPhone || '—' }}</p>
                    <p class="m-0 mb-2">
                        <strong>Role:</strong>
                        <p-tag class="ml-2" [value]="auth.displayRole(session)" />
                    </p>
                    <p class="m-0 mb-2"><strong>Organization:</strong> {{ session?.organizationName || '—' }}</p>
                    <p class="m-0"><strong>Branch:</strong> {{ session?.branchName || '—' }}</p>
                </p-card>
            </div>

            <div class="col-span-12 lg:col-span-6">
                <p-card header="How it works">
                    <ol class="m-0 pl-4 leading-relaxed text-sm">
                        @if (auth.isOrgAdmin()) {
                            <li class="mb-2">Configure company profile, tax/MOR, and bank account.</li>
                            <li class="mb-2">Add branches and build the menu.</li>
                            <li class="mb-2">Assign branch managers and generate shift QR codes.</li>
                        } @else {
                            <li class="mb-2">Assign staff and generate shift QR codes under <strong>Branch staff</strong>.</li>
                            <li class="mb-2">Waiter scans QR on the mobile app to start a shift.</li>
                        }
                        <li>Orders sync to the API; payments trigger MOR e-invoice in Development.</li>
                    </ol>
                </p-card>
            </div>

            @if (!environment.production) {
                <div class="col-span-12">
                    <p-card header="Local dev (seed)">
                        <p class="m-0 mb-2 text-sm">
                            <strong>Owner</strong> (full org admin): <code>{{ seed.ownerPhone }}</code>
                        </p>
                        <p class="m-0 text-sm">
                            <strong>Branch manager</strong>: <code>{{ seed.managerPhone }}</code>
                        </p>
                    </p-card>
                </div>
            }
        </div>
    `,
    styles: [
        `
            .setup-step-link {
                display: flex;
                align-items: center;
                gap: 0.75rem;
                padding: 0.65rem 0.75rem;
                border-radius: 0.65rem;
                text-decoration: none;
                color: var(--text-color);
                border: 1px solid var(--surface-border);
                transition: background-color 0.15s ease;
            }

            .setup-step-link:hover {
                background: var(--surface-hover);
            }

            .setup-step-icon {
                display: flex;
                align-items: center;
                justify-content: center;
                width: 1.75rem;
                height: 1.75rem;
                border-radius: 999px;
                background: var(--surface-100);
                color: var(--text-color-secondary);
                font-size: 0.75rem;
                flex-shrink: 0;
            }

            .setup-step-icon-done {
                background: color-mix(in srgb, var(--green-500, #22c55e) 15%, transparent);
                color: var(--green-600, #16a34a);
            }

            .setup-step-label {
                flex: 1;
                font-size: 0.875rem;
                font-weight: 500;
            }

            .setup-step-action {
                font-size: 0.75rem;
                color: var(--primary-color);
                font-weight: 600;
            }

            .dash-stat-card {
                display: flex;
                flex-direction: column;
                gap: 0.35rem;
                padding: 1rem 1.1rem;
                border-radius: 0.85rem;
                border: 1px solid var(--surface-border);
                background: var(--surface-card);
                text-decoration: none;
                color: inherit;
                transition: border-color 0.15s ease, box-shadow 0.15s ease;
            }

            .dash-stat-card:hover {
                border-color: color-mix(in srgb, var(--primary-color) 40%, var(--surface-border));
                box-shadow: 0 1px 4px color-mix(in srgb, var(--primary-color) 12%, transparent);
            }

            .dash-stat-label {
                font-size: 0.75rem;
                font-weight: 600;
                text-transform: uppercase;
                letter-spacing: 0.04em;
                color: var(--text-color-secondary);
            }

            .dash-stat-value {
                font-size: 1.35rem;
                font-weight: 700;
            }
        `,
    ],
})
export class MposDashboard implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly setupService = inject(MposSetupService);
    private readonly ordersApi = inject(MposOrdersService);
    private readonly orgApi = inject(MposOrgService);

    readonly session = this.auth.getSession();
    readonly seed = environment.seed ?? { branchId: '', organizationId: '', managerPhone: '', ownerPhone: '' };
    readonly environment = environment;

    readonly loadingSetup = signal(false);
    setup: SetupStatus | null = null;
    orderSummary: OrderBranchSummary | null = null;

    ngOnInit(): void {
        if (this.auth.canManageBranch()) {
            this.loadOrderSummary();
        }

        if (!this.auth.isOrgAdmin()) {
            return;
        }

        this.loadingSetup.set(true);

        this.setupService
            .loadStatus()
            .pipe(finalize(() => this.loadingSetup.set(false)))
            .subscribe((status) => {
                this.setup = status;
            });
    }

    private loadOrderSummary(): void {
        const session = this.session;
        const branchId$ = session?.branchId
            ? of(session.branchId)
            : session?.organizationId
              ? this.orgApi.listBranches(session.organizationId).pipe(
                    switchMap((response) => of(response.success ? response.data?.[0]?.id ?? null : null)),
                    catchError(() => of(null))
                )
              : of(null);

        branchId$.subscribe((branchId) => {
            if (!branchId) {
                return;
            }

            this.ordersApi
                .list(branchId, { status: 'all', page: 1, pageSize: 1, includeSummary: true })
                .subscribe((response) => {
                    this.orderSummary = response.success ? response.data?.summary ?? null : null;
                });
        });
    }

    setupProgress(): number {
        if (!this.setup) {
            return 0;
        }

        return Math.round((this.setup.completedCount / this.setup.totalCount) * 100);
    }
}
