-- 03_rls.sql
alter table public.vendors              enable row level security;
alter table public.vendor_members       enable row level security;
alter table public.card_designs         enable row level security;
alter table public.booking_requests     enable row level security;
alter table public.blocked_dates        enable row level security;
alter table public.vendor_notifications enable row level security;
alter table public.site_settings        enable row level security;

-- Start from nothing, then grant the minimum
revoke all on public.vendors, public.vendor_members, public.card_designs,
  public.booking_requests, public.blocked_dates, public.vendor_notifications,
  public.site_settings from anon, authenticated;

grant select on public.card_designs, public.site_settings to anon, authenticated;
grant insert, update, delete on public.card_designs to authenticated;
grant update (christmas_mode, updated_at) on public.site_settings to authenticated;
grant select on public.booking_requests, public.blocked_dates,
  public.vendor_notifications, public.vendor_members to authenticated;

-- Public catalog and settings (not sensitive)
create policy card_designs_public_read on public.card_designs
  for select to anon, authenticated using (true);
create policy site_settings_public_read on public.site_settings
  for select to anon, authenticated using (true);

-- Vendor-only writes on the catalog and settings
create policy card_designs_vendor_insert on public.card_designs
  for insert to authenticated with check (public.is_vendor_member(vendor_id));
create policy card_designs_vendor_update on public.card_designs
  for update to authenticated
  using (public.is_vendor_member(vendor_id)) with check (public.is_vendor_member(vendor_id));
create policy card_designs_vendor_delete on public.card_designs
  for delete to authenticated using (public.is_vendor_member(vendor_id));
create policy site_settings_vendor_update on public.site_settings
  for update to authenticated
  using (public.is_vendor_member(vendor_id)) with check (public.is_vendor_member(vendor_id));

-- Vendor read-only access (changes happen through functions in Stage 2)
create policy booking_requests_vendor_read on public.booking_requests
  for select to authenticated using (public.is_vendor_member(vendor_id));
create policy blocked_dates_vendor_read on public.blocked_dates
  for select to authenticated using (public.is_vendor_member(vendor_id));
create policy vendor_notifications_vendor_read on public.vendor_notifications
  for select to authenticated using (public.is_vendor_member(vendor_id));
create policy vendor_members_read_own on public.vendor_members
  for select to authenticated using (user_id = (select auth.uid()));