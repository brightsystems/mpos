import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { AppMenuitem } from './app.menuitem';

@Component({
    selector: 'app-menu',
    standalone: true,
    imports: [CommonModule, AppMenuitem, RouterModule],
    template: `<ul class="layout-menu">
        @for (item of model; track item.label) {
            <li app-menuitem [item]="item" [root]="true"></li>
        }
    </ul> `,
})
export class AppMenu implements OnInit {
    model: MenuItem[] = [];

    ngOnInit() {
        this.model = [
            { label: 'Dashboard', icon: 'pi pi-fw pi-home', routerLink: ['/'] },
            { label: 'Organization', icon: 'pi pi-fw pi-building', routerLink: ['/organization'] },
            { label: 'Branches', icon: 'pi pi-fw pi-map-marker', routerLink: ['/branches'] },
            { label: 'Branch staff', icon: 'pi pi-fw pi-users', routerLink: ['/branch-staff'] },
            { label: 'Menu', icon: 'pi pi-fw pi-list', routerLink: ['/menu'] },
        ];
    }
}
