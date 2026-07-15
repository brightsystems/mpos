import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { MposOrgService, Organization } from '../../core/services/mpos-org.service';

@Component({
    selector: 'app-organization',
    standalone: true,
    imports: [CommonModule, FormsModule, RouterModule, ButtonModule, CardModule, InputTextModule, SelectModule, ToastModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <h2 class="text-2xl font-semibold m-0">Company profile</h2>
            <p class="text-muted-color mt-2 mb-4">Legal business identity and settlement configuration.</p>

            @if (!auth.isOrgAdmin()) {
                <p-card>
                    <p class="m-0 text-muted-color">
                        Only organization owners and admins can edit company settings. Contact your organization owner.
                    </p>
                </p-card>
            } @else if (loading()) {
                <p class="text-muted-color">Loading…</p>
            } @else {
                <p-card header="Organization details">
                    <div class="grid grid-cols-12 gap-4">
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Company name</label>
                            <input pInputText class="w-full" [(ngModel)]="form.name" />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">TIN</label>
                            <input pInputText class="w-full" [(ngModel)]="form.tin" placeholder="Tax identification number" />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Business type</label>
                            <p-select
                                [options]="typeOptions"
                                [(ngModel)]="form.type"
                                optionLabel="label"
                                optionValue="value"
                                styleClass="w-full"
                            />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Settlement level</label>
                            <p-select
                                [options]="settlementOptions"
                                [(ngModel)]="form.settlementLevel"
                                optionLabel="label"
                                optionValue="value"
                                styleClass="w-full"
                            />
                            <p class="text-xs text-muted-color mt-2 m-0">
                                Organization — one bank account for all branches. Branch — each branch has its own payout account.
                            </p>
                        </div>
                        <div class="col-span-12">
                            <p-button label="Save profile" icon="pi pi-check" (onClick)="save()" [loading]="saving()" />
                        </div>
                    </div>
                </p-card>
            }
        </div>
    `,
})
export class OrganizationPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly orgService = inject(MposOrgService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    organization: Organization | null = null;
    form = { name: '', type: 'Cafeteria', tin: '', settlementLevel: 'Organization' };

    readonly typeOptions = [
        { label: 'Cafeteria', value: 'Cafeteria' },
        { label: 'Shop', value: 'Shop' },
        { label: 'Store', value: 'Store' },
        { label: 'Hotel', value: 'Hotel' },
        { label: 'Other', value: 'Other' },
    ];

    readonly settlementOptions = [
        { label: 'Organization', value: 'Organization' },
        { label: 'Branch', value: 'Branch' },
    ];

    ngOnInit(): void {
        this.load();
    }

    load(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId) {
            return;
        }

        this.loading.set(true);

        this.orgService
            .getOrganization(organizationId)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe((response) => {
                if (!response.success || !response.data) {
                    return;
                }

                this.organization = response.data;
                this.form = {
                    name: response.data.name,
                    type: response.data.type,
                    tin: response.data.tin,
                    settlementLevel: response.data.settlementLevel,
                };
            });
    }

    save(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId || !this.form.name.trim() || !this.form.tin.trim()) {
            this.messages.add({ severity: 'warn', summary: 'Name and TIN are required' });

            return;
        }

        this.saving.set(true);

        this.orgService
            .updateOrganization(organizationId, {
                name: this.form.name.trim(),
                type: this.form.type,
                tin: this.form.tin.trim(),
                settlementLevel: this.form.settlementLevel,
            })
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Save failed', detail: response.message });

                        return;
                    }

                    this.messages.add({ severity: 'success', summary: 'Company profile saved' });
                    this.load();
                },
                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
            });
    }
}
