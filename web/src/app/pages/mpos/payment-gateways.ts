import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { MposPaymentSettingsService, PaymentSettings } from '../../core/services/mpos-payment-settings.service';

@Component({
    selector: 'app-payment-gateways',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        ButtonModule,
        CardModule,
        CheckboxModule,
        InputTextModule,
        TextareaModule,
        TagModule,
        ToastModule,
    ],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex flex-wrap items-center justify-between gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">Payment gateways</h2>
                    <p class="text-muted-color mt-2 mb-0">Enable or disable Cash, Chapa, and Telebirr for this business.</p>
                </div>
                @if (settings) {
                    <p-tag
                        [value]="settings.enableTelebirr ? (settings.hasTelebirrCredentials ? 'Telebirr ready' : 'Telebirr needs credentials') : 'Telebirr off'"
                        [severity]="settings.enableTelebirr && settings.hasTelebirrCredentials ? 'success' : 'warn'"
                    />
                }
            </div>

            @if (!auth.isOrgAdmin()) {
                <p class="text-muted-color">Only organization owners and admins can manage payment gateways.</p>
            } @else if (loading()) {
                <p class="text-muted-color">Loading…</p>
            } @else {
                <div class="grid grid-cols-12 gap-4">
                    <div class="col-span-12 lg:col-span-5">
                        <p-card header="Enabled methods">
                            <div class="flex flex-col gap-3">
                                <div class="flex items-center gap-2">
                                    <p-checkbox [(ngModel)]="form.enableCash" [binary]="true" inputId="cash" />
                                    <label for="cash">Cash</label>
                                </div>
                                <div class="flex items-center gap-2">
                                    <p-checkbox [(ngModel)]="form.enableChapa" [binary]="true" inputId="chapa" />
                                    <label for="chapa">Chapa</label>
                                </div>
                                <div class="flex items-center gap-2">
                                    <p-checkbox [(ngModel)]="form.enableTelebirr" [binary]="true" inputId="telebirr" />
                                    <label for="telebirr">Telebirr</label>
                                </div>
                            </div>
                        </p-card>
                    </div>

                    <div class="col-span-12 lg:col-span-7">
                        <p-card header="Telebirr H5 C2B credentials">
                            <div class="flex flex-col gap-3">
                                <div>
                                    <label class="block mb-2 font-medium">Fabric app ID</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.telebirrFabricAppId" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Fabric app secret</label>
                                    <input
                                        pInputText
                                        class="w-full"
                                        type="password"
                                        [(ngModel)]="form.telebirrFabricAppSecret"
                                        placeholder="Leave blank to keep existing"
                                    />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Merchant app ID</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.telebirrMerchantAppId" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Merchant code</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.telebirrMerchantCode" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">RSA private key (PEM)</label>
                                    <textarea pTextarea class="w-full" rows="5" [(ngModel)]="form.telebirrPrivateKeyPem" placeholder="Leave blank to keep existing"></textarea>
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Base URL (optional)</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.telebirrBaseUrl" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Web paygate URL (optional)</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.telebirrWebBaseUrl" />
                                </div>
                            </div>
                        </p-card>
                    </div>

                    <div class="col-span-12">
                        <p-button label="Save payment settings" icon="pi pi-check" (onClick)="save()" [loading]="saving()" />
                    </div>
                </div>
            }
        </div>
    `,
})
export class PaymentGatewaysPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly paymentSettings = inject(MposPaymentSettingsService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    settings: PaymentSettings | null = null;
    form = {
        enableCash: true,
        enableChapa: true,
        enableTelebirr: false,
        telebirrFabricAppId: '',
        telebirrFabricAppSecret: '',
        telebirrMerchantAppId: '',
        telebirrMerchantCode: '',
        telebirrPrivateKeyPem: '',
        telebirrBaseUrl: '',
        telebirrWebBaseUrl: '',
    };

    ngOnInit(): void {
        this.load();
    }

    load(): void {
        const organizationId = this.session?.organizationId;
        if (!organizationId || !this.auth.isOrgAdmin()) {
            return;
        }

        this.loading.set(true);
        this.paymentSettings
            .get(organizationId)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (response) => {
                    if (response.success && response.data) {
                        this.settings = response.data;
                        this.form.enableCash = response.data.enableCash;
                        this.form.enableChapa = response.data.enableChapa;
                        this.form.enableTelebirr = response.data.enableTelebirr;
                        this.form.telebirrFabricAppId = response.data.telebirrFabricAppId ?? '';
                        this.form.telebirrMerchantAppId = response.data.telebirrMerchantAppId ?? '';
                        this.form.telebirrMerchantCode = response.data.telebirrMerchantCode ?? '';
                        this.form.telebirrBaseUrl = response.data.telebirrBaseUrl ?? '';
                        this.form.telebirrWebBaseUrl = response.data.telebirrWebBaseUrl ?? '';
                    }
                },
                error: () => this.messages.add({ severity: 'error', summary: 'Failed to load payment settings' }),
            });
    }

    save(): void {
        const organizationId = this.session?.organizationId;
        if (!organizationId) {
            return;
        }

        this.saving.set(true);
        this.paymentSettings
            .upsert(organizationId, {
                enableCash: this.form.enableCash,
                enableChapa: this.form.enableChapa,
                enableTelebirr: this.form.enableTelebirr,
                telebirrFabricAppId: this.form.telebirrFabricAppId.trim() || null,
                telebirrFabricAppSecret: this.form.telebirrFabricAppSecret.trim() || null,
                telebirrMerchantAppId: this.form.telebirrMerchantAppId.trim() || null,
                telebirrMerchantCode: this.form.telebirrMerchantCode.trim() || null,
                telebirrPrivateKeyPem: this.form.telebirrPrivateKeyPem.trim() || null,
                telebirrBaseUrl: this.form.telebirrBaseUrl.trim() || null,
                telebirrWebBaseUrl: this.form.telebirrWebBaseUrl.trim() || null,
            })
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                        return;
                    }
                    this.messages.add({ severity: 'success', summary: 'Payment settings saved' });
                    this.form.telebirrFabricAppSecret = '';
                    this.form.telebirrPrivateKeyPem = '';
                    this.load();
                },
                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
            });
    }
}
