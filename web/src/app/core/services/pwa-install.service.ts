import { Injectable, signal } from '@angular/core';

interface BeforeInstallPromptEvent extends Event {
    prompt: () => Promise<void>;
    userChoice: Promise<{ outcome: 'accepted' | 'dismissed'; platform: string }>;
}

@Injectable({ providedIn: 'root' })
export class PwaInstallService {
    private deferredPrompt: BeforeInstallPromptEvent | null = null;
    private readonly dismissedKey = 'mpos.pwaInstallDismissed';

    readonly canInstall = signal(false);
    readonly isStandalone = signal(this.detectStandalone());

    constructor() {
        if (typeof window === 'undefined') {
            return;
        }

        window.addEventListener('beforeinstallprompt', (event) => {
            event.preventDefault();
            this.deferredPrompt = event as BeforeInstallPromptEvent;
            if (!localStorage.getItem(this.dismissedKey) && !this.detectStandalone()) {
                this.canInstall.set(true);
            }
        });

        window.addEventListener('appinstalled', () => {
            this.deferredPrompt = null;
            this.canInstall.set(false);
            this.isStandalone.set(true);
            localStorage.removeItem(this.dismissedKey);
        });
    }

    async promptInstall(): Promise<boolean> {
        if (!this.deferredPrompt) {
            return false;
        }

        await this.deferredPrompt.prompt();
        const choice = await this.deferredPrompt.userChoice;
        this.deferredPrompt = null;
        this.canInstall.set(false);
        return choice.outcome === 'accepted';
    }

    dismiss(): void {
        localStorage.setItem(this.dismissedKey, '1');
        this.canInstall.set(false);
    }

    private detectStandalone(): boolean {
        if (typeof window === 'undefined') {
            return false;
        }

        const media = window.matchMedia('(display-mode: standalone)').matches;
        const ios = (navigator as Navigator & { standalone?: boolean }).standalone === true;
        return media || ios;
    }
}
