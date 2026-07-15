import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { MposAuthService } from '../services/mpos-auth.service';

export const authGuard: CanActivateFn = () => {
    const auth = inject(MposAuthService);
    const router = inject(Router);

    if (auth.isLoggedIn()) {
        return true;
    }

    return router.createUrlTree(['/auth/login']);
};
