-- 07_categories_custom_colors_icons.sql
-- Adds vendor-managed card categories, custom hex color palettes, and importable SVG/PNG logo support.

create table if not exists public.card_categories (
  id text primary key check (id ~ '^[a-z0-9]+([_-][a-z0-9]+)*$'),
  vendor_id uuid not null default public.current_vendor_id() references public.vendors(id),
  name text not null check (char_length(btrim(name)) between 1 and 40),
  sort_order int not null default 1000,
  is_holiday_gated boolean not null default false,
  created_at timestamptz not null default now()
);
create unique index if not exists card_categories_vendor_name_uq
  on public.card_categories (vendor_id, lower(name));

insert into public.card_categories (id, vendor_id, name, sort_order, is_holiday_gated)
select c.id, v.id, c.name, c.sort_order, c.is_holiday_gated
from public.vendors v
cross join (
  values
    ('standard', 'Standard Themes', 10, false),
    ('holiday_special', 'Holiday Special (Christmas)', 20, true),
    ('pokemon_type', 'Pokémon Type Themes', 30, false)
) as c(id, name, sort_order, is_holiday_gated)
on conflict (id) do nothing;

alter table public.card_categories enable row level security;
revoke all on public.card_categories from anon, authenticated;
grant select on public.card_categories to anon, authenticated;
grant insert, update, delete on public.card_categories to authenticated;

drop policy if exists card_categories_public_read on public.card_categories;
create policy card_categories_public_read on public.card_categories
  for select to anon, authenticated using (true);

drop policy if exists card_categories_vendor_insert on public.card_categories;
create policy card_categories_vendor_insert on public.card_categories
  for insert to authenticated with check (public.is_vendor_member(vendor_id));

drop policy if exists card_categories_vendor_update on public.card_categories;
create policy card_categories_vendor_update on public.card_categories
  for update to authenticated
  using (public.is_vendor_member(vendor_id)) with check (public.is_vendor_member(vendor_id));

drop policy if exists card_categories_vendor_delete on public.card_categories;
create policy card_categories_vendor_delete on public.card_categories
  for delete to authenticated using (public.is_vendor_member(vendor_id));

alter table public.card_designs drop constraint if exists card_designs_category_check;
alter table public.card_designs drop constraint if exists card_designs_category_fkey;
alter table public.card_designs
  add constraint card_designs_category_fkey
  foreign key (category) references public.card_categories(id)
  on update cascade on delete restrict;

alter table public.card_designs
  add column if not exists custom_header_hex text check (custom_header_hex is null or custom_header_hex ~ '^#[0-9a-fA-F]{6}$'),
  add column if not exists custom_frame_hex text check (custom_frame_hex is null or custom_frame_hex ~ '^#[0-9a-fA-F]{6}$'),
  add column if not exists custom_surface_hex text check (custom_surface_hex is null or custom_surface_hex ~ '^#[0-9a-fA-F]{6}$'),
  add column if not exists icon_data_url text check (icon_data_url is null or char_length(icon_data_url) <= 250000);

create or replace function public.submit_booking_request(
  p_name text, p_organization text, p_contact_number text, p_event_date date,
  p_start_time time, p_end_time time, p_venue text, p_card_design_id text,
  p_notes text default null)
returns jsonb language plpgsql security definer set search_path = public as $$
declare
  v_contact text := regexp_replace(coalesce(p_contact_number, ''), '[ -]', '', 'g');
  v_row public.booking_requests;
begin
  if p_event_date is null or p_start_time is null or p_end_time is null then
    raise exception 'Please complete the date and time fields.';
  end if;
  if p_event_date < (now() at time zone 'Asia/Manila')::date then
    raise exception 'Selected date is in the past or does not meet minimum notice.';
  end if;
  if p_start_time < time '08:00' or p_end_time > time '22:00' or p_end_time <= p_start_time then
    raise exception 'Event times must be within operating hours and end after start time.';
  end if;
  if v_contact !~ '^(09|\+639)[0-9]{9}$' then
    raise exception 'Enter a valid Philippine mobile number (e.g., 09171234567 or +639171234567).';
  end if;
  if not public.is_date_available(p_event_date) then
    raise exception 'That date is no longer available. Please choose another open date.';
  end if;
  if not exists (
    select 1 from public.card_designs d
    join public.site_settings s on s.vendor_id = d.vendor_id
    left join public.card_categories c on c.id = d.category
    where d.id = p_card_design_id
      and d.is_active
      and (not coalesce(c.is_holiday_gated, d.category = 'holiday_special') or s.christmas_mode)
  ) then
    raise exception 'The selected card design is no longer available. Please choose another template.';
  end if;
  if (select count(*) from public.booking_requests r
      where r.contact_number = v_contact and r.status = 'pending') >= 3 then
    raise exception 'You already have several pending requests. Please wait for the vendor to respond.';
  end if;

  insert into public.booking_requests
    (name, organization, contact_number, event_date, start_time, end_time, venue, card_design_id, notes)
  values
    (btrim(p_name), btrim(p_organization), v_contact, p_event_date, p_start_time, p_end_time,
     btrim(p_venue), p_card_design_id, nullif(btrim(coalesce(p_notes, '')), ''))
  returning * into v_row;

  return jsonb_build_object('id', v_row.id, 'reference_code', v_row.reference_code,
                            'created_at', v_row.created_at);
end $$;
