import { Routes } from '@angular/router';
import { AppLayout } from './app/layout/component/app.layout';
import { authGuard } from './app/core/guards/auth.guard';
import { guestGuard } from './app/core/guards/guest.guard';
import { MposDashboard } from './app/pages/mpos/mpos-dashboard';

export const appRoutes: Routes = [
    {
        path: '',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            { path: '', component: MposDashboard },
            {
                path: 'organization',
                loadComponent: () => import('./app/pages/mpos/organization').then((m) => m.OrganizationPage),
            },
            {
                path: 'mor-settings',
                loadComponent: () => import('./app/pages/mpos/mor-settings').then((m) => m.MorSettingsPage),
            },
            {
                path: 'taxes',
                loadComponent: () => import('./app/pages/mpos/taxes').then((m) => m.TaxesPage),
            },
            {
                path: 'payment-gateways',
                loadComponent: () => import('./app/pages/mpos/payment-gateways').then((m) => m.PaymentGatewaysPage),
            },
            {
                path: 'bank-account',
                loadComponent: () => import('./app/pages/mpos/bank-account').then((m) => m.BankAccountPage),
            },
            {
                path: 'branches',
                loadComponent: () => import('./app/pages/mpos/branches').then((m) => m.BranchesPage),
            },
            {
                path: 'orders',
                loadComponent: () => import('./app/pages/mpos/orders').then((m) => m.OrdersPage),
            },
            {
                path: 'branch-staff',
                loadComponent: () => import('./app/pages/mpos/branch-staff').then((m) => m.BranchStaffPage),
            },
            {
                path: 'menu',
                loadComponent: () => import('./app/pages/mpos/branch-menu').then((m) => m.BranchMenuPage),
            },
            {
                path: 'staff-shift-qr',
                redirectTo: 'branch-staff',
                pathMatch: 'full',
            },
        ],
    },
    {
        path: 'auth',
        canActivate: [guestGuard],
        loadChildren: () => import('./app/pages/auth/auth.routes'),
    },
    { path: '**', redirectTo: '/auth/login' },
];
