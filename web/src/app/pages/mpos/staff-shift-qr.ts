import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { environment } from '../../../environments/environment';
import { BranchMember, MposStaffService, ShiftQrResponse } from '../../core/services/mpos-staff.service';
import { MposAuthService } from '../../core/services/mpos-auth.service';

@Component({
    selector: 'app-staff-shift-qr',
    standalone: true,
    imports: [CommonModule, FormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, TagModule, ToastModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <div class="flex justify-between items-center mb-4">
                <div>
                    <h2 class="text-2xl font-semibold m-0">Staff shift QR</h2>
                    <p class="text-muted-color mt-2 mb-0">Generate daily QR badges for waiters and cashiers to scan on the POS terminal.</p>
                </div>
            </div>

            <div class="grid grid-cols-12 gap-4 mb-4">
                <div class="col-span-12 md:col-span-6">
                    <label class="block mb-2 font-medium">Branch ID</label>
                    <input pInputText class="w-full" [(ngModel)]="branchId" placeholder="Branch GUID" />
                </div>
                <div class="col-span-12 md:col-span-6 flex items-end">
                    <p-button label="Load staff" icon="pi pi-users" (onClick)="loadMembers()" [loading]="loading" />
                </div>
            </div>

            <p-table [value]="members" [loading]="loading" responsiveLayout="scroll">
                <ng-template #header>
                    <tr>
                        <th>Name</th>
                        <th>Phone</th>
                        <th>Role</th>
                        <th></th>
                    </tr>
                </ng-template>
                <ng-template #body let-member>
                    <tr>
                        <td>{{ member.fullName || '—' }}</td>
                        <td>{{ member.phone }}</td>
                        <td><p-tag [value]="member.role" /></td>
                        <td class="text-right">
                            <p-button
                                label="Generate QR"
                                icon="pi pi-qrcode"
                                size="small"
                                [disabled]="member.role !== 'Waiter' && member.role !== 'Cashier'"
                                (onClick)="openQr(member)"
                            />
                        </td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [(visible)]="qrVisible" [modal]="true" [style]="{ width: '28rem' }" header="Shift login QR">
            @if (activeQr) {
                <div class="text-center">
                    <p class="font-medium mb-3">{{ activeQr.memberName }} · {{ activeQr.role }}</p>
                    <img [src]="qrImageUrl" alt="Shift QR" class="mx-auto border border-surface rounded-lg" width="280" height="280" />
                    <p class="text-sm text-muted-color mt-3">Valid until {{ activeQr.expiresAt | date: 'medium' }}</p>
                    <p class="text-xs mt-2 break-all">{{ activeQr.qrPayload }}</p>
                </div>
            }
        </p-dialog>
    `,
})
export class StaffShiftQr implements OnInit {
    private readonly staffService = inject(MposStaffService);
    private readonly authService = inject(MposAuthService);
    private readonly messages = inject(MessageService);

    branchId = '';
    members: BranchMember[] = [];
    loading = false;
    qrVisible = false;
    activeQr: ShiftQrResponse | null = null;
    qrImageUrl = '';

    ngOnInit(): void {
        const session = this.authService.getSession();
        this.branchId = session?.branchId || environment.seed?.branchId || '';

        if (this.branchId) {
            this.loadMembers();
        }
    }

    loadMembers(): void {
        if (!this.branchId) {
            this.messages.add({ severity: 'warn', summary: 'Branch required' });

            return;
        }

        this.loading = true;
        this.staffService.listBranchMembers(this.branchId).subscribe({
            next: (response) => {
                this.loading = false;

                if (!response.success || !response.data) {
                    this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });

                    return;
                }

                this.members = response.data;
            },
            error: () => {
                this.loading = false;
                this.messages.add({ severity: 'error', summary: 'API error' });
            },
        });
    }

    openQr(member: BranchMember): void {
        this.staffService.generateShiftQr(this.branchId, member.userId).subscribe({
            next: (response) => {
                if (!response.success || !response.data) {
                    this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });

                    return;
                }

                this.activeQr = response.data;
                this.qrImageUrl = `https://api.qrserver.com/v1/create-qr-code/?size=280x280&data=${encodeURIComponent(response.data.qrPayload)}`;
                this.qrVisible = true;
            },
            error: () => this.messages.add({ severity: 'error', summary: 'API error' }),
        });
    }
}
