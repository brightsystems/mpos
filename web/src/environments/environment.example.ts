export const environment = {
    production: false,
    apiBaseUrl: 'http://localhost:5150/api/v1',
    appId: 'web-admin',
    appSecret: 'dev-web-admin-secret-change-me',
    /**
     * Copy this file to environment.ts and fill Supabase values.
     * environment.ts is gitignored so secrets are not pushed.
     */
    supabase: {
        url: 'https://YOUR_PROJECT.supabase.co',
        anonKey: 'YOUR_SUPABASE_ANON_KEY',
        menuBucket: 'menu-images',
    },
    seed: {
        branchId: '33333333-3333-3333-3333-333333333301',
        organizationId: '22222222-2222-2222-2222-222222222201',
        ownerPhone: '0911000001',
        managerPhone: '0911000002',
    },
};
