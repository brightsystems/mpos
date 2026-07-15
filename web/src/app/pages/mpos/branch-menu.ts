import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { MultiSelectModule } from 'primeng/multiselect';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { finalize, from, switchMap } from 'rxjs';
import { MposAuthService } from '../../core/services/mpos-auth.service';
import { BranchMenuItem, MenuCategory, MposMenuService } from '../../core/services/mpos-menu.service';
import { MposMediaService } from '../../core/services/mpos-media.service';
import { MposTaxService, TaxDefinition } from '../../core/services/mpos-tax.service';

@Component({
    selector: 'app-branch-menu',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        TableModule,
        ButtonModule,
        DialogModule,
        InputTextModule,
        InputNumberModule,
        SelectModule,
        MultiSelectModule,
        TagModule,
        ToastModule,
    ],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">Menu</h2>
                    <p class="text-muted-color mt-2 mb-0">Categories and items for {{ session?.branchName || 'this branch' }}.</p>
                </div>
                @if (auth.canManageBranch()) {
                    <div class="flex gap-2">
                        <p-button label="Add category" icon="pi pi-folder" severity="secondary" (onClick)="showCategoryDialog = true" />
                        <p-button label="Add item" icon="pi pi-plus" (onClick)="openItemDialog()" />
                    </div>
                }
            </div>

            <p-table [value]="items" [loading]="loading()" responsiveLayout="scroll">
                <ng-template #header>
                    <tr>
                        <th style="width: 4.5rem"></th>
                        <th>Category</th>
                        <th>Item</th>
                        <th>Price</th>
                        <th>Taxes</th>
                        <th>SKU</th>
                        <th>Available</th>
                        <th></th>
                    </tr>
                </ng-template>
                <ng-template #body let-item>
                    <tr>
                        <td>
                            @if (item.imageUrl) {
                                <img [src]="item.imageUrl" [alt]="item.name" class="menu-thumb" />
                            } @else {
                                <div class="menu-thumb menu-thumb--empty"><i class="pi pi-image"></i></div>
                            }
                        </td>
                        <td>{{ item.categoryName }}</td>
                        <td>{{ item.name }}</td>
                        <td>{{ item.price | number: '1.2-2' }} ETB</td>
                        <td>{{ formatTaxes(item) }}</td>
                        <td>{{ item.sku || '—' }}</td>
                        <td>
                            <p-tag [value]="item.isAvailable ? 'Yes' : 'No'" [severity]="item.isAvailable ? 'success' : 'warn'" />
                        </td>
                        <td class="text-right">
                            @if (auth.canManageBranch()) {
                                <p-button label="Edit" icon="pi pi-pencil" [text]="true" (onClick)="openEditItem(item)" />
                            }
                        </td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [(visible)]="showCategoryDialog" [modal]="true" [style]="{ width: '24rem' }" header="New category">
            <div class="flex flex-col gap-3">
                <input pInputText class="w-full" [(ngModel)]="newCategoryName" placeholder="Category name" />
                <p-button label="Create" (onClick)="createCategory()" [loading]="saving()" styleClass="w-full" />
            </div>
        </p-dialog>

        <p-dialog [(visible)]="showItemDialog" [modal]="true" [style]="{ width: '32rem' }" [header]="editingItemId ? 'Edit menu item' : 'New menu item'">
            <div class="flex flex-col gap-3">
                <p-select
                    [options]="categoryOptions"
                    [(ngModel)]="newItemCategoryId"
                    optionLabel="label"
                    optionValue="value"
                    placeholder="Category"
                    styleClass="w-full"
                />
                <input pInputText class="w-full" [(ngModel)]="newItemName" placeholder="Item name" />
                <p-inputnumber [(ngModel)]="newItemPrice" mode="decimal" [minFractionDigits]="2" styleClass="w-full" />
                <input pInputText class="w-full" [(ngModel)]="newItemSku" placeholder="SKU (optional)" />

                <div>
                    <label class="block mb-2 font-medium">Photo</label>
                    <div class="flex items-start gap-3">
                        @if (imagePreviewUrl) {
                            <img [src]="imagePreviewUrl" alt="Preview" class="menu-preview" />
                        } @else {
                            <div class="menu-preview menu-preview--empty"><i class="pi pi-image text-2xl"></i></div>
                        }
                        <div class="flex flex-col gap-2 flex-1 min-w-0">
                            <input
                                #photoInput
                                type="file"
                                accept="image/*"
                                class="menu-file-input"
                                (change)="onImageSelected($event)"
                            />
                            <p-button
                                type="button"
                                label="Choose photo"
                                icon="pi pi-upload"
                                severity="secondary"
                                [outlined]="true"
                                styleClass="w-full"
                                [disabled]="saving()"
                                (onClick)="pickPhoto(photoInput)"
                            />
                            @if (!media.isConfigured) {
                                <p class="text-xs text-orange-500 m-0">
                                    Supabase is not configured — restart <code>ng serve</code> after setting
                                    <code>environment.supabase</code>.
                                </p>
                            } @else {
                                <p class="text-xs text-muted-color m-0">Uploads to Supabase on Save; only the URL is stored in MPOS.</p>
                            }
                            @if (imagePreviewUrl) {
                                <p-button
                                    type="button"
                                    label="Remove photo"
                                    severity="danger"
                                    [text]="true"
                                    (onClick)="clearImage(photoInput)"
                                />
                            }
                        </div>
                    </div>
                </div>

                <div>
                    <label class="block mb-2 font-medium">Taxes</label>
                    <p-multiselect
                        [options]="taxOptions"
                        [(ngModel)]="newItemTaxIds"
                        optionLabel="label"
                        optionValue="value"
                        placeholder="Select taxes"
                        display="chip"
                        styleClass="w-full"
                    />
                    <p class="text-xs text-muted-color mt-1 mb-0">At most one tax may have a MoR code.</p>
                </div>
                <p-button
                    [label]="editingItemId ? 'Save' : 'Create'"
                    (onClick)="editingItemId ? saveEditItem() : createItem()"
                    [loading]="saving()"
                    styleClass="w-full"
                />
            </div>
        </p-dialog>
    `,
    styles: `
        .menu-thumb {
            width: 2.75rem;
            height: 2.75rem;
            object-fit: cover;
            border-radius: 0.4rem;
            display: block;
            background: var(--p-surface-100);
        }
        .menu-thumb--empty {
            display: grid;
            place-items: center;
            color: var(--p-text-muted-color);
        }
        .menu-preview {
            width: 5.5rem;
            height: 5.5rem;
            object-fit: cover;
            border-radius: 0.5rem;
            background: var(--p-surface-100);
            flex-shrink: 0;
        }
        .menu-preview--empty {
            display: grid;
            place-items: center;
            color: var(--p-text-muted-color);
        }
        .menu-file-input {
            position: absolute;
            width: 1px;
            height: 1px;
            padding: 0;
            margin: -1px;
            overflow: hidden;
            clip: rect(0, 0, 0, 0);
            white-space: nowrap;
            border: 0;
        }
    `,
})
export class BranchMenuPage implements OnInit {
    readonly auth = inject(MposAuthService);
    readonly media = inject(MposMediaService);
    private readonly menuService = inject(MposMenuService);
    private readonly taxService = inject(MposTaxService);
    private readonly messages = inject(MessageService);

    readonly session = this.auth.getSession();
    readonly loading = signal(false);
    readonly saving = signal(false);

    items: BranchMenuItem[] = [];
    categories: MenuCategory[] = [];
    taxes: TaxDefinition[] = [];
    categoryOptions: Array<{ label: string; value: string }> = [];
    taxOptions: Array<{ label: string; value: string; morTaxCode?: string | null }> = [];

    showCategoryDialog = false;
    showItemDialog = false;
    editingItemId: string | null = null;
    newCategoryName = '';
    newItemCategoryId = '';
    newItemName = '';
    newItemPrice = 0;
    newItemSku = '';
    newItemTaxIds: string[] = [];
    editingTrackInventory = false;

    /** Existing/public URL stored on the item (or after upload). */
    imageUrl: string | null = null;
    /** Object URL for local file preview before upload completes. */
    imagePreviewUrl: string | null = null;
    pendingImageFile: File | null = null;
    clearExistingImage = false;

    ngOnInit(): void {
        this.loadMenu();
        this.loadCategories();
        this.loadTaxes();
    }

    formatTaxes(item: BranchMenuItem): string {
        if (!item.taxes?.length) {
            return '—';
        }

        return item.taxes.map((t) => `${t.name} (${t.ratePercent}%)`).join(', ');
    }

    loadMenu(): void {
        const branchId = this.session?.branchId;

        if (!branchId) {
            return;
        }

        this.loading.set(true);

        this.menuService
            .listBranchMenu(branchId)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (response) => {
                    if (response.success && response.data) {
                        this.items = response.data.items;
                    }
                },
                error: () => this.messages.add({ severity: 'error', summary: 'Failed to load menu' }),
            });
    }

    loadCategories(): void {
        const organizationId = this.session?.organizationId;
        const branchId = this.session?.branchId;

        if (!organizationId || !branchId) {
            return;
        }

        const request = this.auth.isOrgAdmin()
            ? this.menuService.listOrgCategories(organizationId)
            : this.menuService.listBranchCategories(branchId);

        request.subscribe({
            next: (response) => {
                if (response.success && response.data) {
                    this.categories = response.data;
                    this.categoryOptions = response.data.map((c) => ({ label: c.name, value: c.id }));
                }
            },
        });
    }

    loadTaxes(): void {
        const organizationId = this.session?.organizationId;

        if (!organizationId) {
            return;
        }

        this.taxService.list(organizationId).subscribe({
            next: (response) => {
                if (response.success && response.data) {
                    this.taxes = response.data;
                    this.taxOptions = response.data.map((t) => ({
                        label: `${t.name} (${t.ratePercent}%)`,
                        value: t.id,
                        morTaxCode: t.morTaxCode,
                    }));
                }
            },
        });
    }

    createCategory(): void {
        const organizationId = this.session?.organizationId;
        const branchId = this.session?.branchId;
        const name = this.newCategoryName.trim();

        if (!name || !organizationId || !branchId) {
            return;
        }

        this.saving.set(true);
        const request = this.auth.isOrgAdmin()
            ? this.menuService.createOrgCategory(organizationId, name)
            : this.menuService.createBranchCategory(branchId, name);

        request.pipe(finalize(() => this.saving.set(false))).subscribe({
            next: (response) => {
                if (!response.success) {
                    this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                    return;
                }
                this.messages.add({ severity: 'success', summary: 'Category created' });
                this.showCategoryDialog = false;
                this.newCategoryName = '';
                this.loadCategories();
                this.loadMenu();
            },
            error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
        });
    }

    openItemDialog(): void {
        if (!this.categoryOptions.length) {
            this.messages.add({ severity: 'warn', summary: 'Create a category first' });
            return;
        }

        this.editingItemId = null;
        this.newItemCategoryId = this.categoryOptions[0].value;
        const defaultVat = this.taxes.find((t) => t.code === 'VAT15') ?? this.taxes[0];
        this.newItemTaxIds = defaultVat ? [defaultVat.id] : [];
        this.newItemName = '';
        this.newItemSku = '';
        this.newItemPrice = 0;
        this.resetImageState();
        this.showItemDialog = true;
    }

    openEditItem(item: BranchMenuItem): void {
        this.editingItemId = item.id;
        this.newItemCategoryId = item.categoryId;
        this.newItemName = item.name;
        this.newItemPrice = item.price;
        this.newItemSku = item.sku || '';
        this.newItemTaxIds = (item.taxes || []).map((t) => t.id);
        this.editingTrackInventory = item.trackInventory;
        this.resetImageState();
        this.imageUrl = item.imageUrl || null;
        this.imagePreviewUrl = item.imageUrl || null;
        this.showItemDialog = true;
    }

    pickPhoto(input: HTMLInputElement): void {
        input.value = '';
        input.click();
    }

    onImageSelected(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) {
            return;
        }

        if (!file.type.startsWith('image/')) {
            this.messages.add({ severity: 'warn', summary: 'Choose an image file' });
            return;
        }

        if (this.imagePreviewUrl?.startsWith('blob:')) {
            URL.revokeObjectURL(this.imagePreviewUrl);
        }

        this.pendingImageFile = file;
        this.clearExistingImage = false;
        this.imagePreviewUrl = URL.createObjectURL(file);
    }

    clearImage(input?: HTMLInputElement): void {
        if (this.imagePreviewUrl?.startsWith('blob:')) {
            URL.revokeObjectURL(this.imagePreviewUrl);
        }

        this.pendingImageFile = null;
        this.imagePreviewUrl = null;
        this.imageUrl = null;
        this.clearExistingImage = true;
        if (input) {
            input.value = '';
        }
    }

    saveEditItem(): void {
        if (!this.editingItemId || !this.newItemCategoryId || !this.newItemName.trim()) {
            return;
        }

        if (!this.validateTaxes()) {
            return;
        }

        const organizationId = this.session?.organizationId;
        if (!organizationId) {
            return;
        }

        this.saving.set(true);

        from(this.resolveImageUrl(organizationId))
            .pipe(
                switchMap((imageUrl) =>
                    this.menuService.updateItem(this.editingItemId!, {
                        categoryId: this.newItemCategoryId,
                        name: this.newItemName.trim(),
                        price: this.newItemPrice,
                        description: null,
                        sku: this.newItemSku.trim() || null,
                        imageUrl,
                        taxIds: this.newItemTaxIds,
                        trackInventory: this.editingTrackInventory,
                        isActive: true,
                    })
                ),
                finalize(() => this.saving.set(false))
            )
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                        return;
                    }
                    this.messages.add({ severity: 'success', summary: 'Item updated' });
                    this.showItemDialog = false;
                    this.editingItemId = null;
                    this.resetImageState();
                    this.loadMenu();
                },
                error: (err: Error) =>
                    this.messages.add({ severity: 'error', summary: 'Save failed', detail: err.message || 'API error' }),
            });
    }

    createItem(): void {
        const organizationId = this.session?.organizationId;
        const branchId = this.session?.branchId;

        if (!this.newItemCategoryId || !this.newItemName.trim() || !organizationId || !branchId) {
            return;
        }

        if (!this.validateTaxes()) {
            return;
        }

        this.saving.set(true);

        from(this.resolveImageUrl(organizationId))
            .pipe(
                switchMap((imageUrl) => {
                    const body = {
                        categoryId: this.newItemCategoryId,
                        name: this.newItemName.trim(),
                        price: this.newItemPrice,
                        sku: this.newItemSku.trim() || undefined,
                        imageUrl: imageUrl || undefined,
                        taxIds: this.newItemTaxIds,
                    };

                    return this.auth.isOrgAdmin()
                        ? this.menuService.createOrgItem(organizationId, body)
                        : this.menuService.createBranchItem(branchId, body);
                }),
                finalize(() => this.saving.set(false))
            )
            .subscribe({
                next: (response) => {
                    if (!response.success) {
                        this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });
                        return;
                    }

                    this.messages.add({ severity: 'success', summary: 'Item created' });
                    this.showItemDialog = false;
                    this.newItemName = '';
                    this.newItemSku = '';
                    this.newItemPrice = 0;
                    this.newItemTaxIds = [];
                    this.resetImageState();
                    this.loadMenu();
                },
                error: (err: Error) =>
                    this.messages.add({ severity: 'error', summary: 'Create failed', detail: err.message || 'API error' }),
            });
    }

    private validateTaxes(): boolean {
        const selected = this.taxes.filter((t) => this.newItemTaxIds.includes(t.id));
        const fiscalCount = selected.filter((t) => !!t.morTaxCode?.trim()).length;
        if (fiscalCount > 1) {
            this.messages.add({ severity: 'warn', summary: 'At most one MoR (fiscal) tax can be assigned' });
            return false;
        }
        return true;
    }

    private async resolveImageUrl(organizationId: string): Promise<string | null> {
        if (this.pendingImageFile) {
            if (!this.media.isConfigured) {
                throw new Error('Supabase is not configured. Restart ng serve after setting environment.supabase.');
            }
            const uploaded = await this.media.uploadMenuImage(this.pendingImageFile, organizationId);
            return uploaded.publicUrl;
        }

        if (this.clearExistingImage) {
            return null;
        }

        return this.imageUrl;
    }

    private resetImageState(): void {
        if (this.imagePreviewUrl?.startsWith('blob:')) {
            URL.revokeObjectURL(this.imagePreviewUrl);
        }
        this.imageUrl = null;
        this.imagePreviewUrl = null;
        this.pendingImageFile = null;
        this.clearExistingImage = false;
    }
}
