import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AppFloatingConfigurator } from '../../layout/component/app.floatingconfigurator';
import { MposAuthService } from '../../core/services/mpos-auth.service';

@Component({
    selector: 'app-login',
    standalone: true,
    imports: [ButtonModule, InputTextModule, FormsModule, RouterModule, ToastModule, AppFloatingConfigurator],
    providers: [MessageService],
    template: `
        <app-floating-configurator />
        <p-toast />
        <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-screen overflow-hidden">
            <div class="flex flex-col items-center justify-center">
                <div style="border-radius: 56px; padding: 0.3rem; background: linear-gradient(180deg, var(--primary-color) 10%, rgba(33, 150, 243, 0) 30%)">
                    <div class="w-full bg-surface-0 dark:bg-surface-900 py-20 px-8 sm:px-20" style="border-radius: 53px; min-width: 24rem">
                        <div class="text-center mb-8">
                            <div class="text-surface-900 dark:text-surface-0 text-3xl font-medium mb-2">MPOS Admin</div>
                            <span class="text-muted-color font-medium">Sign in with phone OTP</span>
                        </div>

                        @if (!otpRequested) {
                            <label class="block text-surface-900 dark:text-surface-0 text-xl font-medium mb-2">Phone</label>
                            <input pInputText class="w-full mb-6" [(ngModel)]="phone" placeholder="0912345678" />
                            <p-button label="Send OTP" styleClass="w-full" (onClick)="requestOtp()" [loading]="requestingOtp()" />
                        } @else {
                            <label class="block text-surface-900 dark:text-surface-0 text-xl font-medium mb-2">OTP code</label>
                            <input pInputText class="w-full mb-6" [(ngModel)]="otpCode" placeholder="6-digit code" />
                            @if (devOtp) {
                                <p class="text-sm text-primary mb-4">Dev OTP: {{ devOtp }}</p>
                            }
                            <p-button label="Verify & sign in" styleClass="w-full" (onClick)="verifyOtp()" [loading]="verifyingOtp()" />
                        }
                    </div>
                </div>
            </div>
        </div>
    `,
})
export class Login {
    private readonly auth = inject(MposAuthService);
    private readonly router = inject(Router);
    private readonly messages = inject(MessageService);

    phone = environment.seed?.managerPhone ?? '';
    otpCode = '';
    requestId = '';
    devOtp?: string;
    otpRequested = false;
    readonly requestingOtp = signal(false);
    readonly verifyingOtp = signal(false);
    deviceId = `web-${crypto.randomUUID()}`;

    requestOtp(): void {
        this.requestingOtp.set(true);

        this.auth
            .requestOtp(this.phone)
            .pipe(finalize(() => this.requestingOtp.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success || !response.data) {
                        this.messages.add({ severity: 'error', summary: 'OTP failed', detail: response.message });

                        return;
                    }

                    this.requestId = response.data.requestId;
                    this.devOtp = response.data.devOtp;
                    this.otpRequested = true;
                },
                error: () => {
                    this.messages.add({ severity: 'error', summary: 'API error' });
                },
            });
    }

    verifyOtp(): void {
        this.verifyingOtp.set(true);

        this.auth
            .verifyOtp(this.requestId, this.otpCode, this.deviceId)
            .pipe(finalize(() => this.verifyingOtp.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Login failed', detail: response.message });

                        return;
                    }

                    this.router.navigateByUrl('/');
                },
                error: () => {
                    this.messages.add({ severity: 'error', summary: 'API error' });
                },
            });
    }
}
