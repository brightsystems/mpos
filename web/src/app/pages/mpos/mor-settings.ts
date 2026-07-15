import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { MorSettings, MposMorService } from '../../core/services/mpos-mor.service';

@Component({
    selector: 'app-mor-settings',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, CardModule, InputTextModule, TagModule, ToastModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex flex-wrap items-center justify-between gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">MOR e-invoice</h2>
                    <p class="text-muted-color mt-2 mb-0">Ethiopia Ministry of Revenue seller identity and API credentials. Manage tax rates on the Taxes page.</p>
                </div>
                @if (settings?.isConfigured) {
                    <p-tag value="Configured" severity="success" />
                } @else {
                    <p-tag value="Not configured" severity="warn" />
                }
            </div>

            @if (!auth.isOrgAdmin()) {
                <p-card>
                    <p class="m-0 text-muted-color">Only organization owners and admins can manage tax and MOR settings.</p>
                </p-card>
            } @else if (loading()) {
                <p class="text-muted-color">Loading…</p>
            } @else {
                <div class="grid grid-cols-12 gap-4">
                    <div class="col-span-12 lg:col-span-6">
                        <p-card header="Seller / tax identity">
                            <div class="flex flex-col gap-3">
                                <div>
                                    <label class="block mb-2 font-medium">Legal name</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerLegalName" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">VAT number</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerVatNumber" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Email</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerEmail" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Phone</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerPhone" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Region</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerRegion" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">Woreda</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.sellerWoreda" />
                                </div>
                            </div>
                        </p-card>
                    </div>

                    <div class="col-span-12 lg:col-span-6">
                        <p-card header="MOR system & API">
                            <div class="flex flex-col gap-3">
                                <div>
                                    <label class="block mb-2 font-medium">System number</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.systemNumber" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">System type</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.systemType" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">MOR client ID</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.morClientId" placeholder="Leave blank to keep existing" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">MOR client secret</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.morClientSecret" type="password" placeholder="Leave blank to keep existing" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">MOR API key</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.morApiKey" type="password" placeholder="Leave blank to keep existing" />
                                </div>
                                <div>
                                    <label class="block mb-2 font-medium">MOR base URL (optional)</label>
                                    <input pInputText class="w-full" [(ngModel)]="form.morBaseUrl" placeholder="https://core.mor.gov.et" />
                                </div>
                                <p class="text-xs text-muted-color m-0">
                                    In Development, mock MOR is used when configured in the API. Production requires real MOR credentials.
                                </p>
                            </div>
                        </p-card>
                    </div>

                    <div class="col-span-12">
                        <p-button label="Save tax & MOR settings" icon="pi pi-check" (onClick)="save()" [loading]="saving()" />
                    </div>
                </div>
            }
        </div>
    `,
})
export class MorSettingsPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly morService = inject(MposMorService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    settings: MorSettings | null = null;
    form = {
        sellerLegalName: '',
        sellerEmail: '',
        sellerPhone: '',
        sellerRegion: '',
        sellerWoreda: '',
        sellerVatNumber: '',
        systemNumber: '',
        systemType: 'POS',
        morClientId: '',
        morClientSecret: '',
        morApiKey: '',
        morBaseUrl: '',
    };

    ngOnInit(): void {
        this.load();
    }

    load(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId) {
            return;
        }

        this.loading.set(true);

        this.morService
            .getSettings(organizationId)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe((response) => {
                if (!response.success || !response.data) {
                    return;
                }

                this.settings = response.data;
                this.form = {
                    sellerLegalName: response.data.sellerLegalName,
                    sellerEmail: response.data.sellerEmail,
                    sellerPhone: response.data.sellerPhone,
                    sellerRegion: response.data.sellerRegion,
                    sellerWoreda: response.data.sellerWoreda,
                    sellerVatNumber: response.data.sellerVatNumber,
                    systemNumber: response.data.systemNumber,
                    systemType: response.data.systemType || 'POS',
                    morClientId: '',
                    morClientSecret: '',
                    morApiKey: '',
                    morBaseUrl: response.data.morBaseUrl ?? '',
                };
            });
    }

    save(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId) {
            return;
        }

        if (!this.form.sellerLegalName.trim() || !this.form.sellerVatNumber.trim() || !this.form.systemNumber.trim()) {
            this.messages.add({ severity: 'warn', summary: 'Legal name, VAT number, and system number are required' });

            return;
        }

        this.saving.set(true);

        this.morService
            .upsertSettings(organizationId, {
                sellerLegalName: this.form.sellerLegalName.trim(),
                sellerEmail: this.form.sellerEmail.trim(),
                sellerPhone: this.form.sellerPhone.trim(),
                sellerRegion: this.form.sellerRegion.trim(),
                sellerWoreda: this.form.sellerWoreda.trim(),
                sellerVatNumber: this.form.sellerVatNumber.trim(),
                systemNumber: this.form.systemNumber.trim(),
                systemType: this.form.systemType.trim() || 'POS',
                morClientId: this.form.morClientId.trim() || undefined,
                morClientSecret: this.form.morClientSecret.trim() || undefined,
                morApiKey: this.form.morApiKey.trim() || undefined,
                morBaseUrl: this.form.morBaseUrl.trim() || undefined,
            })
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Save failed', detail: response.message });

                        return;
                    }

                    this.messages.add({ severity: 'success', summary: 'Tax & MOR settings saved' });
                    this.form.morClientId = '';
                    this.form.morClientSecret = '';
                    this.form.morApiKey = '';
                    this.load();
                },
                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
            });
    }
}
