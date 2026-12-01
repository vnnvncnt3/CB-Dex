-- 05_notifications_realtime.sql
create or replace function public.notify_new_request()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  insert into public.vendor_notifications (vendor_id, kind, title, body, request_id, event_date)
  values (new.vendor_id, 'new_request', 'New Request: ' || new.organization,
          new.name || ' requested ' || to_char(new.event_date, 'Mon FMDD, YYYY') || ' at ' || new.venue || '.',
          new.id, new.event_date);
  return new;
end $$;

create or replace function public.notify_request_status()
returns trigger language plpgsql security definer set search_path = public as $$
declare d text := to_char(new.event_date, 'Mon FMDD, YYYY');
begin
  if old.status = 'pending' and new.status = 'approved' then
    insert into public.vendor_notifications (vendor_id, kind, title, body, request_id, event_date)
    values (new.vendor_id, 'request_approved', 'Approved: ' || new.organization,
            d || ' is now blocked on the customer calendar.', new.id, new.event_date);
  elsif old.status = 'pending' and new.status = 'declined' then
    insert into public.vendor_notifications (vendor_id, kind, title, body, request_id, event_date)
    values (new.vendor_id, 'request_declined', 'Declined: ' || new.organization,
            d || ' remains open on the calendar.', new.id, new.event_date);
  elsif old.status = 'approved' and new.status = 'declined' then
    insert into public.vendor_notifications (vendor_id, kind, title, body, request_id, event_date)
    values (new.vendor_id, 'booking_cancelled', 'Cancelled: ' || new.organization,
            d || ' has been released back to open.', new.id, new.event_date);
  end if;
  return new;
end $$;

create or replace function public.notify_manual_block()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  insert into public.vendor_notifications (vendor_id, kind, title, body, event_date)
  values (new.vendor_id, 'date_blocked',
          'Date Blocked: ' || to_char(new.blocked_date, 'Mon FMDD, YYYY'), new.reason, new.blocked_date);
  return new;
end $$;

create or replace function public.notify_manual_unblock()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  insert into public.vendor_notifications (vendor_id, kind, title, body, event_date)
  values (old.vendor_id, 'date_unblocked',
          'Date Unblocked: ' || to_char(old.blocked_date, 'Mon FMDD, YYYY'),
          'Removed manual block (' || old.reason || ').', old.blocked_date);
  return old;
end $$;

revoke execute on function public.notify_new_request(), public.notify_request_status(),
  public.notify_manual_block(), public.notify_manual_unblock()
  from public, anon, authenticated;

create trigger trg_notify_new_request
  after insert on public.booking_requests
  for each row execute function public.notify_new_request();

create trigger trg_notify_request_status
  after update of status on public.booking_requests
  for each row when (old.status is distinct from new.status)
  execute function public.notify_request_status();

create trigger trg_notify_manual_block
  after insert on public.blocked_dates
  for each row when (new.source = 'manual')
  execute function public.notify_manual_block();

create trigger trg_notify_manual_unblock
  after delete on public.blocked_dates
  for each row when (old.source = 'manual')
  execute function public.notify_manual_unblock();

-- Realtime: push new notification rows to the vendor's open tab
alter publication supabase_realtime add table public.vendor_notifications;