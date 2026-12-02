-- 04_functions.sql

-- ===== Visitor functions =====
create or replace function public.get_unavailable_dates(p_year int, p_month int)
returns setof date language sql stable security definer set search_path = public as $$
  select b.blocked_date from public.blocked_dates b
  where b.vendor_id = public.default_vendor_id()
    and b.blocked_date >= make_date(p_year, p_month, 1)
    and b.blocked_date <  (make_date(p_year, p_month, 1) + interval '1 month')::date;
$$;

create or replace function public.is_date_available(p_date date)
returns boolean language sql stable security definer set search_path = public as $$
  select p_date >= (now() at time zone 'Asia/Manila')::date
     and not exists (select 1 from public.blocked_dates b
                     where b.vendor_id = public.default_vendor_id() and b.blocked_date = p_date);
$$;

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
  -- Placeholder operating hours: keep in sync with BookingRules.cs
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
    where d.id = p_card_design_id
      and d.is_active
      and (d.category <> 'holiday_special' or s.christmas_mode)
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

-- Exact code only, one row, contact number masked
create or replace function public.lookup_booking(p_code text)
returns table (reference_code text, name text, organization text, contact_masked text,
               event_date date, start_time time, end_time time, venue text,
               card_design_id text, notes text, status text, created_at timestamptz)
language sql stable security definer set search_path = public as $$
  select r.reference_code, r.name, r.organization,
         left(r.contact_number, 4) || '****' || right(r.contact_number, 3),
         r.event_date, r.start_time, r.end_time, r.venue, r.card_design_id,
         r.notes, r.status, r.created_at
  from public.booking_requests r
  where r.reference_code = upper(btrim(p_code))
  limit 1;
$$;

-- ===== Vendor functions =====
create or replace function public.approve_booking_request(p_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare r public.booking_requests;
begin
  select * into r from public.booking_requests where id = p_id for update;
  if not found then raise exception 'Booking request was not found.'; end if;
  if not public.is_vendor_member(r.vendor_id) then raise exception 'Not authorized.'; end if;
  if r.status <> 'pending' then raise exception 'Only pending requests can be approved.'; end if;
  begin
    insert into public.blocked_dates (vendor_id, blocked_date, reason, source, booking_request_id)
    values (r.vendor_id, r.event_date, left('Approved: ' || r.organization, 160), 'approved_request', r.id);
  exception when unique_violation then
    raise exception 'This date is already blocked or approved for another booking.';
  end;
  update public.booking_requests set status = 'approved', decided_at = now() where id = p_id;
end $$;

create or replace function public.decline_booking_request(p_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare r public.booking_requests;
begin
  select * into r from public.booking_requests where id = p_id for update;
  if not found then raise exception 'Booking request was not found.'; end if;
  if not public.is_vendor_member(r.vendor_id) then raise exception 'Not authorized.'; end if;
  if r.status <> 'pending' then raise exception 'Only pending requests can be declined.'; end if;
  update public.booking_requests set status = 'declined', decided_at = now() where id = p_id;
end $$;

create or replace function public.cancel_approved_booking(p_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare r public.booking_requests;
begin
  select * into r from public.booking_requests where id = p_id for update;
  if not found then raise exception 'Booking request was not found.'; end if;
  if not public.is_vendor_member(r.vendor_id) then raise exception 'Not authorized.'; end if;
  if r.status <> 'approved' then raise exception 'Only approved requests can be cancelled.'; end if;
  update public.booking_requests set status = 'declined', decided_at = now() where id = p_id;
  delete from public.blocked_dates where booking_request_id = p_id and source = 'approved_request';
end $$;

create or replace function public.block_date(p_date date, p_reason text)
returns void language plpgsql security definer set search_path = public as $$
declare v uuid := public.current_vendor_id();
begin
  if v is null then raise exception 'Not authorized.'; end if;
  if p_date is null or p_date < (now() at time zone 'Asia/Manila')::date then
    raise exception 'Cannot block a date in the past.';
  end if;
  if btrim(coalesce(p_reason, '')) = '' then
    raise exception 'Please enter a reason for blocking this date.';
  end if;
  if char_length(btrim(p_reason)) > 120 then
    raise exception 'Reason cannot exceed 120 characters.';
  end if;
  begin
    insert into public.blocked_dates (vendor_id, blocked_date, reason, source)
    values (v, p_date, btrim(p_reason), 'manual');
  exception when unique_violation then
    raise exception 'This date is already blocked.';
  end;
end $$;

create or replace function public.unblock_manual_date(p_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare b public.blocked_dates;
begin
  select * into b from public.blocked_dates where id = p_id for update;
  if not found then raise exception 'Blocked date entry was not found.'; end if;
  if not public.is_vendor_member(b.vendor_id) then raise exception 'Not authorized.'; end if;
  if b.source <> 'manual' then
    raise exception 'Only manual blocks can be removed. Cancel the approved booking instead.';
  end if;
  delete from public.blocked_dates where id = p_id;
end $$;

create or replace function public.mark_notification_read(p_id uuid)
returns void language sql security definer set search_path = public as $$
  update public.vendor_notifications set read_at = now()
  where id = p_id and read_at is null and vendor_id = public.current_vendor_id();
$$;

create or replace function public.mark_all_notifications_read()
returns void language sql security definer set search_path = public as $$
  update public.vendor_notifications set read_at = now()
  where read_at is null and vendor_id = public.current_vendor_id();
$$;

-- ===== Permissions: nobody by default, then grant deliberately =====
revoke execute on function
  public.get_unavailable_dates(int, int), public.is_date_available(date),
  public.submit_booking_request(text, text, text, date, time, time, text, text, text),
  public.lookup_booking(text),
  public.approve_booking_request(uuid), public.decline_booking_request(uuid),
  public.cancel_approved_booking(uuid), public.block_date(date, text),
  public.unblock_manual_date(uuid), public.mark_notification_read(uuid),
  public.mark_all_notifications_read()
  from public, anon, authenticated;

grant execute on function
  public.get_unavailable_dates(int, int), public.is_date_available(date),
  public.submit_booking_request(text, text, text, date, time, time, text, text, text),
  public.lookup_booking(text)
  to anon, authenticated;

grant execute on function
  public.approve_booking_request(uuid), public.decline_booking_request(uuid),
  public.cancel_approved_booking(uuid), public.block_date(date, text),
  public.unblock_manual_date(uuid), public.mark_notification_read(uuid),
  public.mark_all_notifications_read()
  to authenticated;