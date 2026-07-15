# Menu images (Supabase Storage)

Product photos are uploaded from the **web admin** to a Supabase Storage bucket. Postgres only stores `MenuItem.ImageUrl` (the public URL). Mobile and web then load that URL directly — no image bytes through the MPOS API.

## One-time Supabase setup

1. Create a project at [supabase.com](https://supabase.com).
2. **Storage → New bucket**
   - Name: `menu-images`
   - **Public bucket**: ON
3. **Storage → Policies** for `menu-images` (SQL editor also works):

```sql
-- Public read
create policy "Public read menu images"
on storage.objects for select
using (bucket_id = 'menu-images');

-- Allow browser uploads with the anon key (dev / trusted admin network)
create policy "Anon upload menu images"
on storage.objects for insert
with check (bucket_id = 'menu-images');
```

4. **Project Settings → API** — copy **Project URL** and **anon public** key into:

`web/src/environments/environment.ts`

```ts
supabase: {
  url: 'https://YOUR_PROJECT.supabase.co',
  anonKey: 'YOUR_ANON_KEY',
  menuBucket: 'menu-images',
},
```

5. Restart `ng serve`, open **Menu → Edit/Add item**, pick a photo, save.

## Notes

- Upload path: `{organizationId}/{uuid}.ext`
- Only managers with menu edit access should use the admin UI (anon upload is open — tighten policies before production).
- Empty / missing URLs no longer spin forever on mobile — a placeholder icon is shown instead.
