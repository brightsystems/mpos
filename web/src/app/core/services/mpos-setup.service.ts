import { Injectable, inject } from '@angular/core';
import { forkJoin, map, Observable, of, switchMap } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { MposAuthService } from './mpos-auth.service';
import { MposMenuService } from './mpos-menu.service';
import { MposMorService } from './mpos-mor.service';
import { MposOrgService } from './mpos-org.service';
import { MposTaxService } from './mpos-tax.service';
import { MposPaymentSettingsService } from './mpos-payment-settings.service';

export interface SetupStep {
    id: string;
    label: string;
    route: string;
    complete: boolean;
}

export interface SetupStatus {
    steps: SetupStep[];
    completedCount: number;
    totalCount: number;
    complete: boolean;
}

@Injectable({ providedIn: 'root' })
export class MposSetupService {
    private readonly auth = inject(MposAuthService);
    private readonly orgService = inject(MposOrgService);
    private readonly morService = inject(MposMorService);
    private readonly menuService = inject(MposMenuService);
    private readonly taxService = inject(MposTaxService);
    private readonly paymentSettings = inject(MposPaymentSettingsService);

    loadStatus(): Observable<SetupStatus | null> {
        const session = this.auth.getSession();
        const organizationId = session?.organizationId;

        if (!organizationId || !this.auth.isOrgAdmin()) {
            return of(null);
        }

        return this.orgService.listBranches(organizationId).pipe(
            switchMap((branchesResponse) => {
                const branchId = session?.branchId || branchesResponse.data?.[0]?.id;

                return forkJoin({
                    organization: this.orgService.getOrganization(organizationId),
                    mor: this.morService.getSettings(organizationId).pipe(catchError(() => of(null))),
                    bank: this.orgService.getBankAccount(organizationId).pipe(catchError(() => of(null))),
                    branches: of(branchesResponse),
                    menu: branchId
                        ? this.menuService.listBranchMenu(branchId).pipe(catchError(() => of(null)))
                        : of(null),
                    taxes: this.taxService.list(organizationId).pipe(catchError(() => of(null))),
                    payments: this.paymentSettings.get(organizationId).pipe(catchError(() => of(null))),
                });
            }),
            map(({ organization, mor, bank, branches, menu, taxes, payments }) => {
                const org = organization.success ? organization.data : null;
                const morData = mor?.success ? mor.data : null;
                const bankData = bank?.success ? bank.data : null;
                const branchList = branches?.success ? branches.data : [];
                const menuItems = menu?.success ? menu.data?.items : [];
                const taxList = taxes?.success ? taxes.data : [];
                const hasActiveTax = (taxList ?? []).some((t) => t.isActive);
                const pay = payments?.success ? payments.data : null;
                const paymentsOk =
                    !!pay &&
                    (pay.enableCash || pay.enableChapa || pay.enableTelebirr) &&
                    (!pay.enableTelebirr || pay.hasTelebirrCredentials);

                const steps: SetupStep[] = [
                    {
                        id: 'profile',
                        label: 'Company profile & TIN',
                        route: '/organization',
                        complete: !!org?.name?.trim() && !!org?.tin?.trim(),
                    },
                    {
                        id: 'taxes',
                        label: 'Taxes configured',
                        route: '/taxes',
                        complete: hasActiveTax,
                    },
                    {
                        id: 'payments',
                        label: 'Payment gateways',
                        route: '/payment-gateways',
                        complete: paymentsOk,
                    },
                    {
                        id: 'mor',
                        label: 'MOR e-invoice',
                        route: '/mor-settings',
                        complete: !!morData?.isConfigured && !!morData?.sellerVatNumber?.trim(),
                    },
                    {
                        id: 'bank',
                        label: 'Bank & settlement account',
                        route: '/bank-account',
                        complete: org?.settlementLevel === 'Branch' || !!bankData?.accountNumber?.trim(),
                    },
                    {
                        id: 'branches',
                        label: 'At least one branch',
                        route: '/branches',
                        complete: (branchList?.length ?? 0) > 0,
                    },
                    {
                        id: 'menu',
                        label: 'Menu with items',
                        route: '/menu',
                        complete: (menuItems?.length ?? 0) > 0,
                    },
                ];

                const completedCount = steps.filter((step) => step.complete).length;

                return {
                    steps,
                    completedCount,
                    totalCount: steps.length,
                    complete: completedCount === steps.length,
                };
            })
        );
    }
}
