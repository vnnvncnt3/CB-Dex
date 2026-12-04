-- 08_operating_hours_and_custom_availability.sql
-- Sets default operating hours (10:00 AM - 10:00 PM Mon-Sat, 10:00 AM - 9:00 PM Sunday)
-- and adds admin-configurable weekly hours plus per-date custom availability windows.

alter table public.site_settings
  add column if not exists weekday_open_time time not null default time '10:00',
  add column if not exists weekday_close_time time not null default time '22:00',
  add column if not exists sunday_open_time time not null default time '10:00',
  add column if not exists sunday_close_time time not null default time '21:00';

alter table public.site_settings drop constraint if exists site_settings_weekday_hours_ck;
alter table public.site_settings
  add constraint site_settings_weekday_hours_ck check (weekday_close_time > weekday_open_time);

alter table public.site_settings drop constraint if exists site_settings_sunday_hours_ck;
alter table public.site_settings
  add constraint site_settings_sunday_hours_ck check (sunday_close_time > sunday_open_time);

grant update (
  christmas_mode,
  weekday_open_time,
  weekday_close_time,
  sunday_open_time,
  sunday_close_time,
  updated_at
) on public.site_settings to authenticated;

create table if not exists public.custom_date_hours (
  id uuid primary key default gen_random_uuid(),
  vendor_id uuid not null default public.current_vendor_id() references public.vendors(id),
  target_date date not null,
  open_time time not null,
  close_time time not null,
  note text check (char_length(note) <= 120),
  created_at timestamptz not null default now(),
  unique (vendor_id, target_date),
  check (close_time > open_time)
);

create index if not exists custom_date_hours_vendor_date_idx
  on public.custom_date_hours (vendor_id, target_date);

alter table public.custom_date_hours enable row level security;
revoke all on public.custom_date_hours from anon, authenticated;
grant select on public.custom_date_hours to anon, authenticated;
grant insert, update, delete on public.custom_date_hours to authenticated;

drop policy if exists custom_date_hours_public_read on public.custom_date_hours;
create policy custom_date_hours_public_read on public.custom_date_hours
  for select to anon, authenticated using (true);

drop policy if exists custom_date_hours_vendor_insert on public.custom_date_hours;
create policy custom_date_hours_vendor_insert on public.custom_date_hours
  for insert to authenticated with check (public.is_vendor_member(vendor_id));

drop policy if exists custom_date_hours_vendor_update on public.custom_date_hours;
create policy custom_date_hours_vendor_update on public.custom_date_hours
  for update to authenticated
  using (public.is_vendor_member(vendor_id)) with check (public.is_vendor_member(vendor_id));

drop policy if exists custom_date_hours_vendor_delete on public.custom_date_hours;
create policy custom_date_hours_vendor_delete on public.custom_date_hours
  for delete to authenticated using (public.is_vendor_member(vendor_id));

create or replace function public.submit_booking_request(
  p_name text, p_organization text, p_contact_number text, p_event_date date,
  p_start_time time, p_end_time time, p_venue text, p_card_design_id text,
  p_notes text default null)
returns jsonb language plpgsql security definer set search_path = public as $$
declare
  v_contact text := regexp_replace(coalesce(p_contact_number, ''), '[ -]', '', 'g');
  v_vendor_id uuid := public.default_vendor_id();
  v_open_time time;
  v_close_time time;
  v_row public.booking_requests;
begin
  if p_event_date is null or p_start_time is null or p_end_time is null then
    raise exception 'Please complete the date and time fields.';
  end if;
  if p_event_date < (now() at time zone 'Asia/Manila')::date then
    raise exception 'Selected date is in the past or does not meet minimum notice.';
  end if;

  select h.open_time, h.close_time
  into v_open_time, v_close_time
  from public.custom_date_hours h
  where h.vendor_id = v_vendor_id and h.target_date = p_event_date
  limit 1;

  if v_open_time is null then
    if extract(dow from p_event_date) = 0 then
      select coalesce(s.sunday_open_time, time '10:00'), coalesce(s.sunday_close_time, time '21:00')
      into v_open_time, v_close_time
      from public.site_settings s
      where s.vendor_id = v_vendor_id
      limit 1;

      v_open_time := coalesce(v_open_time, time '10:00');
      v_close_time := coalesce(v_close_time, time '21:00');
    else
      select coalesce(s.weekday_open_time, time '10:00'), coalesce(s.weekday_close_time, time '22:00')
      into v_open_time, v_close_time
      from public.site_settings s
      where s.vendor_id = v_vendor_id
      limit 1;

      v_open_time := coalesce(v_open_time, time '10:00');
      v_close_time := coalesce(v_close_time, time '22:00');
    end if;
  end if;

  if p_end_time <= p_start_time then
    raise exception 'End time must be after start time.';
  end if;
  if p_start_time < v_open_time or p_end_time > v_close_time then
    raise exception 'Event times must be within operating hours (% to %).',
      to_char(v_open_time, 'FMHH12:MI AM'),
      to_char(v_close_time, 'FMHH12:MI AM');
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
