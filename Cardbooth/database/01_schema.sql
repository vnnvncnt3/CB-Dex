-- 01_schema.sql
create table public.vendors (
  id uuid primary key default gen_random_uuid(),
  name text not null,
  created_at timestamptz not null default now()
);

create table public.vendor_members (
  user_id uuid not null references auth.users(id) on delete cascade,
  vendor_id uuid not null references public.vendors(id) on delete cascade,
  primary key (user_id, vendor_id)
);

-- Helper functions (used by policies, defaults and later functions)
create or replace function public.is_vendor_member(p_vendor_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (
    select 1 from public.vendor_members m
    where m.user_id = (select auth.uid()) and m.vendor_id = p_vendor_id);
$$;

create or replace function public.current_vendor_id()
returns uuid language sql stable security definer set search_path = public as $$
  select vendor_id from public.vendor_members
  where user_id = (select auth.uid()) order by vendor_id limit 1;
$$;

create or replace function public.default_vendor_id()
returns uuid language sql stable security definer set search_path = public as $$
  select id from public.vendors order by created_at limit 1;
$$;

-- 8 random characters from an alphabet without I, L, O, 0, 1
create or replace function public.generate_reference_code()
returns text language plpgsql volatile set search_path = public, extensions as $$
declare
  alphabet constant text := 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
  code text; i int;
begin
  loop
    code := 'CB-';
    for i in 1..8 loop
      code := code || substr(alphabet, 1 + (get_byte(gen_random_bytes(1), 0) % 31), 1);
    end loop;
    exit when not exists (select 1 from public.booking_requests where reference_code = code);
  end loop;
  return code;
end $$;

-- Only the intended roles may run the helpers
revoke execute on function public.is_vendor_member(uuid), public.current_vendor_id(),
  public.default_vendor_id(), public.generate_reference_code()
  from public, anon, authenticated;
grant execute on function public.is_vendor_member(uuid), public.current_vendor_id()
  to authenticated;

create table public.card_designs (
  id text primary key check (id ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
  vendor_id uuid not null default public.current_vendor_id() references public.vendors(id),
  name text not null check (char_length(btrim(name)) between 1 and 40),
  category text not null check (category in ('standard','pokemon_type','holiday_special')),
  palette_key text not null,
  icon_key text not null,
  hp int not null default 240 check (hp between 60 and 999),
  description text check (char_length(description) <= 160),
  is_active boolean not null default true,
  created_at timestamptz not null default now()
);
create unique index card_designs_vendor_name_uq on public.card_designs (vendor_id, lower(name));

create table public.booking_requests (
  id uuid primary key default gen_random_uuid(),
  reference_code text not null unique default public.generate_reference_code(),
  vendor_id uuid not null default public.default_vendor_id() references public.vendors(id),
  name text not null check (char_length(btrim(name)) between 1 and 80),
  organization text not null check (char_length(btrim(organization)) between 1 and 120),
  contact_number text not null check (contact_number ~ '^(09|\+639)[0-9]{9}$'),
  event_date date not null,
  start_time time not null,
  end_time time not null,
  venue text not null check (char_length(btrim(venue)) between 1 and 160),
  card_design_id text not null references public.card_designs(id) on delete restrict,
  notes text check (char_length(notes) <= 500),
  status text not null default 'pending' check (status in ('pending','approved','declined')),
  created_at timestamptz not null default now(),
  decided_at timestamptz,
  checked_in_at timestamptz,
  constraint booking_times_ck check (end_time > start_time)
);
create index booking_requests_vendor_created_idx on public.booking_requests (vendor_id, created_at desc);
create index booking_requests_event_date_idx on public.booking_requests (event_date);

create table public.blocked_dates (
  id uuid primary key default gen_random_uuid(),
  vendor_id uuid not null default public.default_vendor_id() references public.vendors(id),
  blocked_date date not null,
  reason text not null check (char_length(btrim(reason)) between 1 and 160),
  source text not null check (source in ('approved_request','manual')),
  booking_request_id uuid references public.booking_requests(id) on delete cascade,
  created_at timestamptz not null default now(),
  unique (vendor_id, blocked_date),
  check ((source = 'approved_request') = (booking_request_id is not null))
);

create table public.vendor_notifications (
  id uuid primary key default gen_random_uuid(),
  vendor_id uuid not null references public.vendors(id),
  kind text not null check (kind in ('new_request','request_approved','request_declined',
                                     'date_blocked','date_unblocked','booking_cancelled')),
  title text not null,
  body text not null,
  request_id uuid references public.booking_requests(id) on delete set null,
  event_date date,
  created_at timestamptz not null default now(),
  read_at timestamptz
);
create index vendor_notifications_vendor_created_idx
  on public.vendor_notifications (vendor_id, created_at desc);

create table public.site_settings (
  vendor_id uuid primary key references public.vendors(id),
  christmas_mode boolean not null default true,
  updated_at timestamptz not null default now()
);