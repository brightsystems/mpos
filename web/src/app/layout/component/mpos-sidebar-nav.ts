import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { MposAuthService } from '@/app/core/services/mpos-auth.service';
import { LayoutService } from '@/app/layout/service/layout.service';

interface NavItem {
    label: string;
    icon: string;
    route: string;
    description?: string;
    orgAdminOnly?: boolean;
    ordersViewOnly?: boolean;
}

interface NavSection {
    label: string;
    items: NavItem[];
    orgAdminOnly?: boolean;
}

@Component({
    selector: 'app-mpos-sidebar-nav',
    standalone: true,
    imports: [CommonModule, RouterModule],
    template: `
        <nav class="mpos-nav">
            <div class="mpos-nav-header">
                <a class="mpos-nav-brand" routerLink="/">
                    <span class="mpos-nav-brand-icon">
                        <i class="pi pi-shopping-cart"></i>
                    </span>
                    <div class="mpos-nav-brand-text">
                        <span class="mpos-nav-brand-title">MPOS Admin</span>
                        <span class="mpos-nav-brand-subtitle">{{ session?.organizationName || 'Organization' }}</span>
                    </div>
                </a>
                @if (session?.branchName) {
                    <span class="mpos-nav-branch-chip">
                        <i class="pi pi-map-marker"></i>
                        {{ session?.branchName }}
                    </span>
                } @else if (auth.isOrgAdmin()) {
                    <span class="mpos-nav-branch-chip">
                        <i class="pi pi-building"></i>
                        Organization admin
                    </span>
                }
            </div>

            <div class="mpos-nav-scroll">
                @for (section of visibleSections; track section.label) {
                    <div class="mpos-nav-section">
                        <span class="mpos-nav-section-label">{{ section.label }}</span>
                        <ul class="mpos-nav-list">
                            @for (item of section.items; track item.route) {
                                <li>
                                    <a
                                        [routerLink]="item.route"
                                        routerLinkActive="mpos-nav-link-active"
                                        [routerLinkActiveOptions]="{ exact: item.route === '/' }"
                                        class="mpos-nav-link"
                                    >
                                        <span class="mpos-nav-link-icon">
                                            <i [class]="item.icon"></i>
                                        </span>
                                        <span class="mpos-nav-link-body">
                                            <span class="mpos-nav-link-label">{{ item.label }}</span>
                                            @if (item.description) {
                                                <span class="mpos-nav-link-desc">{{ item.description }}</span>
                                            }
                                        </span>
                                    </a>
                                </li>
                            }
                        </ul>
                    </div>
                }
            </div>

            <div class="mpos-nav-footer">
                @if (session) {
                    <div class="mpos-nav-user">
                        <span class="mpos-nav-user-name">{{ session.userName || session.userPhone }}</span>
                        <span class="mpos-nav-user-role">{{ auth.displayRole(session) }}</span>
                    </div>
                }
                <div class="mpos-nav-footer-actions">
                    <button type="button" class="mpos-nav-action" (click)="toggleDarkMode()" [attr.title]="layoutService.isDarkTheme() ? 'Light mode' : 'Dark mode'">
                        <i [ngClass]="layoutService.isDarkTheme() ? 'pi pi-sun' : 'pi pi-moon'"></i>
                    </button>
                    <button type="button" class="mpos-nav-action mpos-nav-logout" (click)="logout()" title="Sign out">
                        <i class="pi pi-sign-out"></i>
                        <span>Logout</span>
                    </button>
                </div>
                @if (showIosInstallHint) {
                    <p class="mpos-nav-ios-hint">iPhone: Safari Share → Add to Home Screen to install MPOS Admin.</p>
                }
            </div>
        </nav>
    `,
    styles: [
        `
            .mpos-nav {
                display: flex;
                flex-direction: column;
                height: 100%;
                min-height: 0;
                gap: 1rem;
            }

            .mpos-nav-header {
                display: flex;
                flex-direction: column;
                gap: 0.75rem;
                padding-bottom: 1rem;
                border-bottom: 1px solid var(--surface-border);
                flex-shrink: 0;
            }

            .mpos-nav-brand {
                display: flex;
                align-items: center;
                gap: 0.75rem;
                text-decoration: none;
                color: inherit;
            }

            .mpos-nav-brand-icon {
                display: flex;
                align-items: center;
                justify-content: center;
                width: 2.5rem;
                height: 2.5rem;
                border-radius: 0.75rem;
                background: color-mix(in srgb, var(--primary-color) 14%, transparent);
                color: var(--primary-color);
                font-size: 1.1rem;
                flex-shrink: 0;
            }

            .mpos-nav-brand-text {
                display: flex;
                flex-direction: column;
                min-width: 0;
            }

            .mpos-nav-brand-title {
                font-size: 0.95rem;
                font-weight: 700;
                color: var(--text-color);
                line-height: 1.3;
            }

            .mpos-nav-brand-subtitle {
                font-size: 0.78rem;
                color: var(--text-color-secondary);
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }

            .mpos-nav-branch-chip {
                display: inline-flex;
                align-items: center;
                gap: 0.35rem;
                align-self: flex-start;
                padding: 0.25rem 0.65rem;
                border-radius: 999px;
                font-size: 0.75rem;
                font-weight: 500;
                color: var(--primary-color);
                background: color-mix(in srgb, var(--primary-color) 10%, transparent);
                border: 1px solid color-mix(in srgb, var(--primary-color) 22%, transparent);
            }

            .mpos-nav-branch-chip .pi {
                font-size: 0.65rem;
            }

            .mpos-nav-scroll {
                flex: 1 1 auto;
                min-height: 0;
                overflow-y: auto;
                display: flex;
                flex-direction: column;
                gap: 1.15rem;
                padding-right: 0.15rem;
            }

            .mpos-nav-section {
                display: flex;
                flex-direction: column;
                gap: 0.35rem;
            }

            .mpos-nav-section-label {
                padding: 0 0.5rem;
                font-size: 0.68rem;
                font-weight: 700;
                letter-spacing: 0.08em;
                text-transform: uppercase;
                color: var(--text-color-secondary);
            }

            .mpos-nav-list {
                list-style: none;
                margin: 0;
                padding: 0;
                display: flex;
                flex-direction: column;
                gap: 0.2rem;
            }

            .mpos-nav-link {
                display: flex;
                align-items: center;
                gap: 0.75rem;
                padding: 0.65rem 0.75rem;
                border-radius: 0.75rem;
                text-decoration: none;
                color: var(--text-color);
                transition:
                    background-color 0.15s ease,
                    color 0.15s ease,
                    box-shadow 0.15s ease;
                border: 1px solid transparent;
            }

            .mpos-nav-link:hover {
                background: var(--surface-hover);
            }

            .mpos-nav-link-active {
                background: color-mix(in srgb, var(--primary-color) 12%, var(--surface-card));
                border-color: color-mix(in srgb, var(--primary-color) 28%, transparent);
                color: var(--primary-color);
                box-shadow: 0 1px 2px color-mix(in srgb, var(--primary-color) 8%, transparent);
            }

            .mpos-nav-link-active .mpos-nav-link-icon {
                background: var(--primary-color);
                color: var(--primary-contrast-color, #fff);
            }

            .mpos-nav-link-active .mpos-nav-link-desc {
                color: color-mix(in srgb, var(--primary-color) 70%, var(--text-color-secondary));
            }

            .mpos-nav-link-icon {
                display: flex;
                align-items: center;
                justify-content: center;
                width: 2rem;
                height: 2rem;
                border-radius: 0.55rem;
                background: var(--surface-ground);
                color: var(--text-color-secondary);
                font-size: 0.9rem;
                flex-shrink: 0;
                transition:
                    background-color 0.15s ease,
                    color 0.15s ease;
            }

            .mpos-nav-link-body {
                display: flex;
                flex-direction: column;
                min-width: 0;
                gap: 0.1rem;
            }

            .mpos-nav-link-label {
                font-size: 0.875rem;
                font-weight: 600;
                line-height: 1.25;
            }

            .mpos-nav-link-desc {
                font-size: 0.72rem;
                color: var(--text-color-secondary);
                line-height: 1.2;
            }

            .mpos-nav-footer {
                flex-shrink: 0;
                display: flex;
                flex-direction: column;
                gap: 0.75rem;
                padding-top: 1rem;
                border-top: 1px solid var(--surface-border);
            }

            .mpos-nav-user {
                display: flex;
                flex-direction: column;
                gap: 0.15rem;
                min-width: 0;
                padding: 0 0.25rem;
            }

            .mpos-nav-user-name {
                font-size: 0.85rem;
                font-weight: 600;
                color: var(--text-color);
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }

            .mpos-nav-user-role {
                font-size: 0.72rem;
                color: var(--text-color-secondary);
            }

            .mpos-nav-footer-actions {
                display: flex;
                align-items: center;
                gap: 0.5rem;
            }

            .mpos-nav-ios-hint {
                font-size: 0.72rem;
                line-height: 1.35;
                color: var(--text-color-secondary);
                padding: 0 0.15rem;
            }

            .mpos-nav-action {
                display: inline-flex;
                align-items: center;
                justify-content: center;
                gap: 0.4rem;
                border: 1px solid var(--surface-border);
                background: var(--surface-ground);
                color: var(--text-color);
                border-radius: 0.65rem;
                padding: 0.55rem 0.75rem;
                cursor: pointer;
                font-size: 0.8rem;
                font-weight: 600;
                transition: background-color 0.15s ease;
            }

            .mpos-nav-action:hover {
                background: var(--surface-hover);
            }

            .mpos-nav-logout {
                flex: 1;
            }

            @media (max-width: 991px) {
                .mpos-nav-link-desc {
                    display: none;
                }

                .mpos-nav-link {
                    min-height: 2.75rem;
                }

                .mpos-nav-action {
                    min-height: 2.75rem;
                }
            }
        `,
    ],
})
export class MposSidebarNav {
    readonly auth = inject(MposAuthService);
    readonly layoutService = inject(LayoutService);
    private readonly router = inject(Router);

    readonly session = this.auth.getSession();
    readonly showIosInstallHint = this.detectIosBrowser();

    private readonly allSections: NavSection[] = [
        {
            label: 'Overview',
            items: [{ label: 'Dashboard', icon: 'pi pi-home', route: '/', description: 'Setup progress & summary' }],
        },
        {
            label: 'Organization setup',
            orgAdminOnly: true,
            items: [
                { label: 'Company profile', icon: 'pi pi-building', route: '/organization', description: 'Name, TIN & settlement' },
                { label: 'Taxes', icon: 'pi pi-percentage', route: '/taxes', description: 'Tax rates & MoR codes' },
                { label: 'Payment gateways', icon: 'pi pi-credit-card', route: '/payment-gateways', description: 'Cash, Chapa, Telebirr' },
                { label: 'MOR e-invoice', icon: 'pi pi-file-check', route: '/mor-settings', description: 'Seller identity & MOR API' },
                { label: 'Bank account', icon: 'pi pi-wallet', route: '/bank-account', description: 'Chapa payout account' },
            ],
        },
        {
            label: 'Structure',
            items: [
                { label: 'Branches', icon: 'pi pi-map-marker', route: '/branches', description: 'Locations & outlets', orgAdminOnly: true },
            ],
        },
        {
            label: 'Operations',
            items: [
                { label: 'Orders', icon: 'pi pi-receipt', route: '/orders', description: 'Open & paid tickets', ordersViewOnly: true },
                { label: 'Branch staff', icon: 'pi pi-users', route: '/branch-staff', description: 'Members & shift QR' },
                { label: 'Menu', icon: 'pi pi-list', route: '/menu', description: 'Categories & items' },
            ],
        },
    ];

    get visibleSections(): NavSection[] {
        const isOrgAdmin = this.auth.isOrgAdmin();
        const canViewOrders = this.auth.canManageBranch();

        return this.allSections
            .filter((section) => !section.orgAdminOnly || isOrgAdmin)
            .map((section) => ({
                ...section,
                items: section.items.filter(
                    (item) =>
                        (!item.orgAdminOnly || isOrgAdmin) &&
                        (!item.ordersViewOnly || canViewOrders)
                ),
            }))
            .filter((section) => section.items.length > 0);
    }

    toggleDarkMode(): void {
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            darkTheme: !state.darkTheme,
        }));
    }

    logout(): void {
        this.auth.logout();
        this.router.navigateByUrl('/auth/login');
    }

    private detectIosBrowser(): boolean {
        if (typeof navigator === 'undefined' || typeof window === 'undefined') {
            return false;
        }

        const ua = navigator.userAgent;
        const ios = /iPad|iPhone|iPod/.test(ua) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
        const standalone =
            window.matchMedia('(display-mode: standalone)').matches ||
            (navigator as Navigator & { standalone?: boolean }).standalone === true;
        return ios && !standalone;
    }
}
