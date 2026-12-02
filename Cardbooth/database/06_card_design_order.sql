-- 06_card_design_order.sql
alter table public.card_designs add column if not exists sort_order int not null default 1000;

update public.card_designs set sort_order = case id
  when 'classic' then 10     when 'colorless' then 20
  when 'holiday-red' then 30 when 'holiday-green' then 40
  when 'holiday-gold' then 50 when 'holiday-ice' then 60
  when 'fire' then 70        when 'water' then 80
  when 'lightning' then 90   when 'grass' then 100
  when 'psychic' then 110    when 'fairy' then 120
  when 'fighting' then 130   when 'darkness' then 140
  when 'metal' then 150      when 'ice' then 160
  else sort_order end;

update public.card_designs set palette_key = 'holiday-ice' where id = 'holiday-ice';