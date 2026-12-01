-- 02_seed_core.sql
do $$
declare v uuid;
begin
  insert into public.vendors (name) values ('CB-Dex Cardbooth') returning id into v;
  insert into public.site_settings (vendor_id) values (v);

  insert into public.card_designs (id, vendor_id, name, category, palette_key, icon_key, description) values
    ('classic',       v, 'Classic CB-Dex',  'standard',        'classic',       'classic',       'Clean neutral frame with signature black header.'),
    ('colorless',     v, 'Colorless',       'standard',        'colorless',     'colorless',     'Minimal silver-white trading card styling.'),
    ('holiday-red',   v, 'Jolly Red',       'holiday_special', 'holiday-red',   'holiday-red',   'Festive Christmas crimson frame.'),
    ('holiday-green', v, 'Festive Green',   'holiday_special', 'holiday-green', 'holiday-green', 'Evergreen holiday card edition.'),
    ('holiday-gold',  v, 'Holiday Gold',    'holiday_special', 'holiday-gold',  'holiday-gold',  'Warm seasonal gold accent frame.'),
    ('holiday-ice',   v, 'Winter Frost',    'holiday_special', 'ice',           'holiday-ice',   'Crisp snow-inspired holiday edition.'),
    ('fire',          v, 'Fire',            'pokemon_type',    'fire',          'fire',          null),
    ('water',         v, 'Water',           'pokemon_type',    'water',         'water',         null),
    ('lightning',     v, 'Lightning',       'pokemon_type',    'lightning',     'lightning',     null),
    ('grass',         v, 'Grass',           'pokemon_type',    'grass',         'grass',         null),
    ('psychic',       v, 'Psychic',         'pokemon_type',    'psychic',       'psychic',       null),
    ('fairy',         v, 'Fairy',           'pokemon_type',    'fairy',         'fairy',         null),
    ('fighting',      v, 'Fighting',        'pokemon_type',    'fighting',      'fighting',      null),
    ('darkness',      v, 'Darkness',        'pokemon_type',    'darkness',      'darkness',      null),
    ('metal',         v, 'Metal',           'pokemon_type',    'metal',         'metal',         null),
    ('ice',           v, 'Ice',             'pokemon_type',    'ice',           'ice',           null);
end $$;

-- Make the vendor user a member (put the real email in)
insert into public.vendor_members (user_id, vendor_id)
select u.id, v.id from auth.users u cross join public.vendors v
where u.email = 'VENDOR_EMAIL_HERE';