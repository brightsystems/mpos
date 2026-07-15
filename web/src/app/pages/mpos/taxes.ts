import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { MposTaxService, TaxDefinition } from '../../core/services/mpos-tax.service';

@Component({
    selector: 'app-taxes',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        TableModule,
        ButtonModule,
        DialogModule,
        InputTextModule,
        InputNumberModule,
        CheckboxModule,
        TagModule,
        ToastModule,
    ],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex flex-wrap items-center justify-between gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">Taxes</h2>
                    <p class="text-muted-color mt-2 mb-0">
                        Organization tax catalog. Assign these to products on the Menu page. At most one MoR tax code per product.
                    </p>
                </div>
                @if (auth.isOrgAdmin()) {
                    <p-button label="Add tax" icon="pi pi-plus" (onClick)="openCreate()" />
                }
            </div>

            @if (!auth.isOrgAdmin()) {
                <p class="text-muted-color">Only organization owners and admins can manage taxes.</p>
            } @else if (loading()) {
                <p class="text-muted-color">Loading…</p>
            } @else {
                <p-table [value]="taxes" responsiveLayout="scroll">
                    <ng-template #header>
                        <tr>
                            <th>Name</th>
                            <th>Code</th>
                            <th>Rate</th>
                            <th>MoR code</th>
                            <th>Status</th>
                            <th></th>
                        </tr>
                    </ng-template>
                    <ng-template #body let-tax>
                        <tr>
                            <td>{{ tax.name }}</td>
                            <td>{{ tax.code }}</td>
                            <td>{{ tax.ratePercent | number: '1.0-4' }}%</td>
                            <td>{{ tax.morTaxCode || '—' }}</td>
                            <td>
                                <p-tag
                                    [value]="tax.isActive ? 'Active' : 'Inactive'"
                                    [severity]="tax.isActive ? 'success' : 'warn'"
                                />
                            </td>
                            <td class="text-right">
                                <p-button label="Edit" icon="pi pi-pencil" [text]="true" (onClick)="openEdit(tax)" />
                                @if (tax.isActive) {
                                    <p-button
                                        label="Deactivate"
                                        icon="pi pi-ban"
                                        severity="danger"
                                        [text]="true"
                                        (onClick)="deactivate(tax)"
                                    />
                                }
                            </td>
                        </tr>
                    </ng-template>
                </p-table>
            }
        </div>

        <p-dialog
            [(visible)]="showDialog"
            [modal]="true"
            [style]="{ width: '28rem' }"
            [header]="editingId ? 'Edit tax' : 'New tax'"
        >
            <div class="flex flex-col gap-3">
                <div>
                    <label class="block mb-2 font-medium">Name</label>
                    <input pInputText class="w-full" [(ngModel)]="form.name" placeholder="VAT 15%" />
                </div>
                <div>
                    <label class="block mb-2 font-medium">Code</label>
                    <input pInputText class="w-full" [(ngModel)]="form.code" placeholder="VAT15" />
                </div>
                <div>
                    <label class="block mb-2 font-medium">Rate %</label>
                    <p-inputnumber
                        [(ngModel)]="form.ratePercent"
                        [min]="0"
                        [max]="100"
                        [minFractionDigits]="0"
                        [maxFractionDigits]="4"
                        styleClass="w-full"
                    />
                </div>
                <div>
                    <label class="block mb-2 font-medium">MoR tax code (optional)</label>
                    <input pInputText class="w-full" [(ngModel)]="form.morTaxCode" placeholder="VAT15 / VAT0 / EXEMPT" />
                    <p class="text-xs text-muted-color mt-1 mb-0">Leave blank for local-only taxes (e.g. service charge).</p>
                </div>
                <div>
                    <label class="block mb-2 font-medium">Sort order</label>
                    <p-inputnumber [(ngModel)]="form.sortOrder" [min]="0" styleClass="w-full" />
                </div>
                @if (editingId) {
                    <div class="flex items-center gap-2">
                        <p-checkbox [(ngModel)]="form.isActive" [binary]="true" inputId="taxActive" />
                        <label for="taxActive">Active</label>
                    </div>
                }
                <p-button
                    [label]="editingId ? 'Save' : 'Create'"
                    icon="pi pi-check"
                    (onClick)="save()"
                    [loading]="saving()"
                    styleClass="w-full"
                />
            </div>
        </p-dialog>
    `,
})
export class TaxesPage implements OnInit {
    readonly auth = inject(MposAuthService);
    private readonly taxService = inject(MposTaxService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    taxes: TaxDefinition[] = [];
    showDialog = false;
    editingId: string | null = null;
    form = {
        name: '',
        code: '',
        ratePercent: 15,
        morTaxCode: '',
        sortOrder: 0,
        isActive: true,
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
        this.taxService
            .list(organizationId)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (response) => {
                    if (response.success && response.data) {
                        this.taxes = response.data;
                    }
                },
                error: () => this.messages.add({ severity: 'error', summary: 'Failed to load taxes' }),
            });
    }

    openCreate(): void {
        this.editingId = null;
        this.form = { name: '', code: '', ratePercent: 15, morTaxCode: '', sortOrder: this.taxes.length + 1, isActive: true };
        this.showDialog = true;
    }

    openEdit(tax: TaxDefinition): void {
        this.editingId = tax.id;
        this.form = {
            name: tax.name,
            code: tax.code,
            ratePercent: tax.ratePercent,
            morTaxCode: tax.morTaxCode ?? '',
            sortOrder: tax.sortOrder,
            isActive: tax.isActive,
        };
        this.showDialog = true;
    }

    save(): void {
        const organizationId = this.session?.organizationId;
        if (!organizationId || !this.form.name.trim() || !this.form.code.trim()) {
            this.messages.add({ severity: 'warn', summary: 'Name and code are required' });
            return;
        }

        this.saving.set(true);
        const morTaxCode = this.form.morTaxCode.trim() || null;

        const request$ = this.editingId
            ? this.taxService.update(organizationId, this.editingId, {
                  name: this.form.name.trim(),
                  code: this.form.code.trim(),
                  ratePercent: this.form.ratePercent,
                  morTaxCode,
                  isActive: this.form.isActive,
                  sortOrder: this.form.sortOrder,
              })
            : this.taxService.create(organizationId, {
                  name: this.form.name.trim(),
                  code: this.form.code.trim(),
                  ratePercent: this.form.ratePercent,
                  morTaxCode,
                  sortOrder: this.form.sortOrder,
              });

        request$.pipe(finalize(() => this.saving.set(false))).subscribe({
            next: (response) => {
                if (!response.success) {
                    this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                    return;
                }
                this.messages.add({ severity: 'success', summary: this.editingId ? 'Tax updated' : 'Tax created' });
                this.showDialog = false;
                this.load();
            },
            error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
        });
    }

    deactivate(tax: TaxDefinition): void {
        const organizationId = this.session?.organizationId;
        if (!organizationId) {
            return;
        }

        this.taxService.deactivate(organizationId, tax.id).subscribe({
            next: (response) => {
                if (!response.success) {
                    this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                    return;
                }
                this.messages.add({ severity: 'success', summary: 'Tax deactivated' });
                this.load();
            },
            error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
        });
    }
}
