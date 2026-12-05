-- 09_icon_hardening.sql
alter table public.card_designs
  add constraint card_designs_icon_data_url_format_ck
  check (icon_data_url is null
         or icon_data_url ~ '^data:image/(png|jpeg|webp|svg\+xml);base64,[A-Za-z0-9+/=]+$');