import { Component, OnInit, inject, signal } from '@angular/core';

import { CommonModule } from '@angular/common';

import { FormsModule } from '@angular/forms';

import { TableModule } from 'primeng/table';

import { ButtonModule } from 'primeng/button';

import { DialogModule } from 'primeng/dialog';

import { InputTextModule } from 'primeng/inputtext';

import { TagModule } from 'primeng/tag';

import { MessageService } from 'primeng/api';

import { ToastModule } from 'primeng/toast';

import { finalize } from 'rxjs';

import { MposAuthService } from '../../core/services/mpos-auth.service';

import { Branch, MposOrgService } from '../../core/services/mpos-org.service';



@Component({

    selector: 'app-branches',

    standalone: true,

    imports: [CommonModule, FormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, TagModule, ToastModule],

    providers: [MessageService],

    template: `

        <p-toast />

        <div class="card">

            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">

                <div>

                    <h2 class="text-2xl font-semibold m-0">Branches</h2>

                    <p class="text-muted-color mt-2 mb-0">Locations under {{ session?.organizationName || 'your organization' }}.</p>

                </div>

                @if (auth.isOrgAdmin()) {

                    <p-button label="Add branch" icon="pi pi-plus" (onClick)="showCreate = true" />

                }

            </div>



            <p-table [value]="branches" [loading]="loading()" responsiveLayout="scroll">

                <ng-template #header>

                    <tr>

                        <th>Name</th>

                        <th>City</th>

                        <th>Phone</th>

                        <th>Status</th>

                    </tr>

                </ng-template>

                <ng-template #body let-branch>

                    <tr>

                        <td>{{ branch.name }}</td>

                        <td>{{ branch.city || '—' }}</td>

                        <td>{{ branch.phone || '—' }}</td>

                        <td>

                            <p-tag [value]="branch.isActive ? 'Active' : 'Inactive'" [severity]="branch.isActive ? 'success' : 'danger'" />

                        </td>

                    </tr>

                </ng-template>

            </p-table>

        </div>



        <p-dialog [(visible)]="showCreate" [modal]="true" [style]="{ width: '28rem' }" header="New branch" (onHide)="resetCreateForm()">

            <div class="flex flex-col gap-3">

                <div>

                    <label class="block mb-2 font-medium">Name</label>

                    <input pInputText class="w-full" [(ngModel)]="newBranchName" />

                </div>

                <div>

                    <label class="block mb-2 font-medium">City</label>

                    <input pInputText class="w-full" [(ngModel)]="newBranchCity" />

                </div>

                <div>

                    <label class="block mb-2 font-medium">Address</label>

                    <input pInputText class="w-full" [(ngModel)]="newBranchAddress" />

                </div>

                <p-button label="Create" icon="pi pi-check" (onClick)="createBranch()" [loading]="creating()" styleClass="w-full" />

            </div>

        </p-dialog>

    `,

})

export class BranchesPage implements OnInit {

    readonly auth = inject(MposAuthService);

    private readonly orgService = inject(MposOrgService);

    private readonly messages = inject(MessageService);



    readonly session = this.auth.getSession();

    readonly loading = signal(false);

    readonly creating = signal(false);



    branches: Branch[] = [];

    showCreate = false;

    newBranchName = '';

    newBranchCity = '';

    newBranchAddress = '';



    ngOnInit(): void {

        this.loadBranches();

    }



    loadBranches(): void {

        const organizationId = this.session?.organizationId;



        if (!organizationId) {

            return;

        }



        this.loading.set(true);



        this.orgService

            .listBranches(organizationId)

            .pipe(finalize(() => this.loading.set(false)))

            .subscribe({

                next: (response) => {

                    if (response.success && response.data) {

                        this.branches = response.data;

                    }

                },

                error: () => this.messages.add({ severity: 'error', summary: 'Failed to load branches' }),

            });

    }



    createBranch(): void {

        const organizationId = this.session?.organizationId;



        if (!organizationId || !this.newBranchName.trim()) {

            this.messages.add({ severity: 'warn', summary: 'Branch name is required' });



            return;

        }



        this.creating.set(true);



        this.orgService

            .createBranch(organizationId, {

                name: this.newBranchName.trim(),

                city: this.newBranchCity.trim() || undefined,

                address: this.newBranchAddress.trim() || undefined,

            })

            .pipe(finalize(() => this.creating.set(false)))

            .subscribe({

                next: (response) => {

                    if (!response.success) {

                        this.messages.add({ severity: 'error', summary: 'Create failed', detail: response.message });



                        return;

                    }



                    this.messages.add({ severity: 'success', summary: 'Branch created' });

                    this.showCreate = false;

                    this.resetCreateForm();

                    this.loadBranches();

                },

                error: () => this.messages.add({ severity: 'error', summary: 'API error' }),

            });

    }



    resetCreateForm(): void {

        this.newBranchName = '';

        this.newBranchCity = '';

        this.newBranchAddress = '';

    }

}

