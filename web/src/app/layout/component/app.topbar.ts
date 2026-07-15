import { Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, CommonModule],
    template: `
        <div class="layout-topbar mpos-content-topbar">
            <button type="button" class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()" aria-label="Toggle menu">
                <i class="pi pi-bars"></i>
            </button>
            <span class="mpos-content-topbar-title">{{ pageTitle }}</span>
        </div>
    `,
    styles: [
        `
            .mpos-content-topbar-title {
                font-size: 0.95rem;
                font-weight: 600;
                color: var(--text-color-secondary);
            }
        `,
    ],
})
export class AppTopbar {
    layoutService = inject(LayoutService);
    private readonly router = inject(Router);

    get pageTitle(): string {
        const path = this.router.url.split('?')[0];
        if (path === '/' || path === '') {
            return 'Dashboard';
        }

        const segment = path.split('/').filter(Boolean)[0] ?? '';
        return segment
            .split('-')
            .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
            .join(' ');
    }
}
