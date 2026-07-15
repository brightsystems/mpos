import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { PwaInstallService } from '@/app/core/services/pwa-install.service';

@Component({
    selector: 'app-pwa-install-banner',
    standalone: true,
    imports: [CommonModule, ButtonModule],
    template: `
        @if (pwa.canInstall()) {
            <div class="pwa-banner" role="dialog" aria-label="Install MPOS Admin">
                <div class="pwa-banner-copy">
                    <strong>Install MPOS Admin</strong>
                    <span>Add to your home screen for a full-screen app experience.</span>
                </div>
                <div class="pwa-banner-actions">
                    <p-button label="Not now" [text]="true" size="small" (onClick)="pwa.dismiss()" />
                    <p-button label="Install" icon="pi pi-download" size="small" (onClick)="install()" />
                </div>
            </div>
        }
    `,
    styles: [
        `
            .pwa-banner {
                position: fixed;
                left: 0.75rem;
                right: 0.75rem;
                bottom: calc(0.75rem + env(safe-area-inset-bottom, 0px));
                z-index: 1100;
                display: flex;
                flex-wrap: wrap;
                gap: 0.75rem;
                align-items: center;
                justify-content: space-between;
                padding: 0.85rem 1rem;
                border-radius: 0.9rem;
                border: 1px solid var(--surface-border);
                background: var(--surface-overlay);
                box-shadow:
                    0 8px 24px color-mix(in srgb, #000 16%, transparent),
                    0 1px 2px color-mix(in srgb, #000 8%, transparent);
            }

            .pwa-banner-copy {
                display: flex;
                flex-direction: column;
                gap: 0.15rem;
                min-width: 0;
                flex: 1 1 12rem;
            }

            .pwa-banner-copy strong {
                font-size: 0.9rem;
            }

            .pwa-banner-copy span {
                font-size: 0.78rem;
                color: var(--text-color-secondary);
            }

            .pwa-banner-actions {
                display: flex;
                align-items: center;
                gap: 0.35rem;
                flex-shrink: 0;
            }

            @media (min-width: 992px) {
                .pwa-banner {
                    left: auto;
                    right: 1.25rem;
                    bottom: 1.25rem;
                    width: min(26rem, calc(100vw - 2.5rem));
                }
            }
        `,
    ],
})
export class PwaInstallBanner {
    readonly pwa = inject(PwaInstallService);

    async install(): Promise<void> {
        await this.pwa.promptInstall();
    }
}
