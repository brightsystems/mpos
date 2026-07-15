import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { BankAccount, MposOrgService, Organization } from '../../core/services/mpos-org.service';

@Component({
    selector: 'app-bank-account',
    standalone: true,
    imports: [CommonModule, FormsModule, RouterModule, ButtonModule, CardModule, InputTextModule, MessageModule, ToastModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <h2 class="text-2xl font-semibold m-0">Bank & settlement</h2>
            <p class="text-muted-color mt-2 mb-4">Payout account for Chapa settlements.</p>

            @if (!auth.isOrgAdmin()) {
                <p-card>
                    <p class="m-0 text-muted-color">Only organization owners and admins can manage the settlement bank account.</p>
                </p-card>
            } @else if (loading()) {
                <p class="text-muted-color">Loading…</p>
            } @else if (organization?.settlementLevel === 'Branch') {
                <p-message severity="info" styleClass="w-full mb-4">
                    This organization uses <strong>branch-level</strong> settlement. Configure bank accounts per branch instead.
                </p-message>
                <p-button label="Go to branches" icon="pi pi-map-marker" routerLink="/branches" />
            } @else {
                <p-card header="Organization bank account">
                    <div class="grid grid-cols-12 gap-4">
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Bank name</label>
                            <input pInputText class="w-full" [(ngModel)]="form.bankName" placeholder="Commercial Bank of Ethiopia" />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Branch code (optional)</label>
                            <input pInputText class="w-full" [(ngModel)]="form.branchCode" />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Account number</label>
                            <input pInputText class="w-full" [(ngModel)]="form.accountNumber" />
                        </div>
                        <div class="col-span-12 md:col-span-6">
                            <label class="block mb-2 font-medium">Account holder name</label>
                            <input pInputText class="w-full" [(ngModel)]="form.accountHolderName" />
                        </div>
                        <div class="col-span-12">
                            <p-button label="Save bank account" icon="pi pi-check" (onClick)="save()" [loading]="saving()" />
                        </div>
                    </div>
                </p-card>
            }
        </div>
    `,
})
export class BankAccountPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly orgService = inject(MposOrgService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    organization: Organization | null = null;
    bankAccount: BankAccount | null = null;
    form = { bankName: '', accountNumber: '', accountHolderName: '', branchCode: '' };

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
            .subscribe((orgResponse) => {
                if (orgResponse.success && orgResponse.data) {
                    this.organization = orgResponse.data;
                }

                if (this.auth.isOrgAdmin() && orgResponse.data?.settlementLevel === 'Organization') {
                    this.loadBankAccount(organizationId);
                }
            });
    }

    private loadBankAccount(organizationId: string): void {
        this.orgService.getBankAccount(organizationId).subscribe((response) => {
            if (!response.success) {
                return;
            }

            this.bankAccount = response.data ?? null;

            if (this.bankAccount) {
                this.form = {
                    bankName: this.bankAccount.bankName,
                    accountNumber: this.bankAccount.accountNumber,
                    accountHolderName: this.bankAccount.accountHolderName,
                    branchCode: this.bankAccount.branchCode ?? '',
                };
            }
        });
    }

    save(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId) {
            return;
        }

        if (!this.form.bankName.trim() || !this.form.accountNumber.trim() || !this.form.accountHolderName.trim()) {
            this.messages.add({ severity: 'warn', summary: 'All bank fields are required' });

            return;
        }

        this.saving.set(true);

        this.orgService
            .upsertBankAccount(organizationId, {
                bankName: this.form.bankName.trim(),
                accountNumber: this.form.accountNumber.trim(),
                accountHolderName: this.form.accountHolderName.trim(),
                branchCode: this.form.branchCode.trim() || undefined,
            })
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Save failed', detail: response.message });

                        return;
                    }

                    this.messages.add({ severity: 'success', summary: 'Bank account saved' });
                    this.loadBankAccount(organizationId);
                },
                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
            });
    }
}
