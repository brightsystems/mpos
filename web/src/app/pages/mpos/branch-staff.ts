import { Component, OnInit, inject, signal } from '@angular/core';

import { CommonModule } from '@angular/common';

import { FormsModule } from '@angular/forms';

import { TableModule } from 'primeng/table';

import { ButtonModule } from 'primeng/button';

import { DialogModule } from 'primeng/dialog';

import { InputTextModule } from 'primeng/inputtext';

import { SelectModule } from 'primeng/select';

import { TagModule } from 'primeng/tag';

import { MessageService } from 'primeng/api';

import { ToastModule } from 'primeng/toast';

import { finalize } from 'rxjs';

import { environment } from '../../../environments/environment';

import { MposAuthService } from '../../core/services/mpos-auth.service';

import { BranchMember, MposStaffService, ShiftQrResponse } from '../../core/services/mpos-staff.service';



@Component({

    selector: 'app-branch-staff',

    standalone: true,

    imports: [CommonModule, FormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, SelectModule, TagModule, ToastModule],

    providers: [MessageService],

    template: `

        <p-toast />

        <div class="card">

            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">

                <div>

                    <h2 class="text-2xl font-semibold m-0">Branch staff</h2>

                    <p class="text-muted-color mt-2 mb-0">Manage waiters, cashiers, and shift QR codes for {{ session?.branchName || 'your branch' }}.</p>

                </div>

                @if (auth.canManageBranch()) {

                    <p-button label="Add member" icon="pi pi-user-plus" (onClick)="showAssignDialog = true" />

                }

            </div>



            <p-table [value]="members" [loading]="loading()" responsiveLayout="scroll">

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

                                label="Shift QR"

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



        <p-dialog [(visible)]="showAssignDialog" [modal]="true" [style]="{ width: '24rem' }" header="Add branch member">

            <div class="flex flex-col gap-3">

                <input pInputText class="w-full" [(ngModel)]="assignPhone" placeholder="Phone (e.g. 0912345678)" />

                <p-select [options]="roleOptions" [(ngModel)]="assignRole" optionLabel="label" optionValue="value" styleClass="w-full" />

                <p-button label="Assign" (onClick)="assignMember()" [loading]="assigning()" styleClass="w-full" />

            </div>

        </p-dialog>



        <p-dialog [(visible)]="qrVisible" [modal]="true" [style]="{ width: '28rem' }" header="Shift login QR">

            @if (activeQr) {

                <div class="text-center">

                    <p class="font-medium mb-3">{{ activeQr.memberName }} · {{ activeQr.role }}</p>

                    <img [src]="qrImageUrl" alt="Shift QR" class="mx-auto border border-surface rounded-lg" width="280" height="280" />

                    <p class="text-sm text-muted-color mt-3">Valid until {{ activeQr.expiresAt | date: 'medium' }}</p>

                </div>

            }

        </p-dialog>

    `,

})

export class BranchStaffPage implements OnInit {

    readonly auth = inject(MposAuthService);

    private readonly staffService = inject(MposStaffService);

    private readonly messages = inject(MessageService);



    readonly session = this.auth.getSession();

    readonly loading = signal(false);

    readonly assigning = signal(false);



    branchId = '';

    members: BranchMember[] = [];

    showAssignDialog = false;

    assignPhone = '';

    assignRole = 'Waiter';

    qrVisible = false;

    activeQr: ShiftQrResponse | null = null;

    qrImageUrl = '';



    readonly roleOptions = [

        { label: 'Waiter', value: 'Waiter' },

        { label: 'Cashier', value: 'Cashier' },

        { label: 'Branch manager', value: 'BranchManager' },

    ];



    ngOnInit(): void {

        this.branchId = this.session?.branchId || environment.seed?.branchId || '';



        if (this.branchId) {

            this.loadMembers();

        }

    }



    loadMembers(): void {

        if (!this.branchId) {

            return;

        }



        this.loading.set(true);



        this.staffService

            .listBranchMembers(this.branchId)

            .pipe(finalize(() => this.loading.set(false)))

            .subscribe({

                next: (response) => {

                    if (!response.success || !response.data) {

                        this.messages.add({ severity: 'error', summary: 'Failed', detail: response.message });



                        return;

                    }



                    this.members = response.data;

                },

                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),

            });

    }



    assignMember(): void {

        if (!this.branchId || !this.assignPhone.trim()) {

            return;

        }



        this.assigning.set(true);



        this.staffService

            .assignBranchMember(this.branchId, this.assignPhone.trim(), this.assignRole)

            .pipe(finalize(() => this.assigning.set(false)))

            .subscribe({

                next: (response) => {

                    if (!response.success) {

                        this.messages.add({ severity: 'error', summary: 'Assign failed', detail: response.message });



                        return;

                    }



                    this.messages.add({ severity: 'success', summary: 'Member assigned' });

                    this.showAssignDialog = false;

                    this.assignPhone = '';

                    this.loadMembers();

                },

                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),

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

