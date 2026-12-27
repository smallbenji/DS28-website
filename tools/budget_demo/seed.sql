\set ON_ERROR_STOP on
\if :{?demo_email}
\else
    \echo 'Angiv den lokale demobruger: psql -v demo_email=demo@example.com ...'
    \quit
\endif

BEGIN;

SELECT set_config('demo.email', :'demo_email', TRUE);

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM ds28.scout_group)
        OR EXISTS (SELECT 1 FROM ds28.finance_category)
        OR EXISTS (SELECT 1 FROM ds28.material_request) THEN
        RAISE EXCEPTION 'Databasen er ikke tom. Demodata må kun lægges i en ny lokal database.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM ds28.asp_net_users WHERE normalized_email = upper(current_setting('demo.email'))) THEN
        RAISE EXCEPTION 'Opret først demobrugeren på /register.';
    END IF;
END $$;

INSERT INTO ds28.camp_day (date, half) VALUES
    ('2028-07-15', 'First'), ('2028-07-16', 'First'), ('2028-07-17', 'First'),
    ('2028-07-18', 'Both'),
    ('2028-07-19', 'Second'), ('2028-07-20', 'Second'), ('2028-07-21', 'Second')
ON CONFLICT (date) DO NOTHING;

INSERT INTO ds28.participant_price (kind, amount_dkk) VALUES ('FullWeek', 1400), ('HalfWeek', 800), ('Day', 225)
ON CONFLICT (kind) DO UPDATE SET amount_dkk = EXCLUDED.amount_dkk;

UPDATE ds28.registration_settings SET is_signup_open = TRUE;

INSERT INTO ds28.scout_group (id, name, district) VALUES (9999, 'Demogruppen', 'FIONIA');
INSERT INTO ds28.group_pre_signup (group_id, junior, trop) VALUES (9999, 14, 16);

WITH scouts AS (
    INSERT INTO ds28.scout (name, birthday, gender, group_id)
    SELECT 'Demospejder ' || lpad(number::TEXT, 2, '0'), DATE '2015-01-01' + number, CASE WHEN number % 2 = 0 THEN 'MALE' ELSE 'FEMALE' END, 9999
    FROM generate_series(1, 25) AS number
    RETURNING id
)
INSERT INTO ds28.scout_camp_day (scout_id, camp_day_id)
SELECT scouts.id, camp_day.id FROM scouts CROSS JOIN ds28.camp_day;

INSERT INTO ds28.patrol (name, group_id) VALUES ('Prærieulvene', 9999), ('Bisonerne', 9999), ('Ørnene', 9999), ('Vaskebjørnene', 9999);
WITH numbered_scouts AS (
    SELECT id, row_number() OVER (ORDER BY id) - 1 AS number FROM ds28.scout WHERE group_id = 9999
), numbered_patrols AS (
    SELECT id, row_number() OVER (ORDER BY id) - 1 AS number FROM ds28.patrol WHERE group_id = 9999
)
INSERT INTO ds28.patrol_membership (scout_id, patrol_id)
SELECT numbered_scouts.id, numbered_patrols.id
FROM numbered_scouts JOIN numbered_patrols ON numbered_patrols.number = numbered_scouts.number % 4;

WITH team AS (
    INSERT INTO ds28.activity_team (name) VALUES ('Demoteam') RETURNING id
), activity AS (
    INSERT INTO ds28.activity (name, activity_team_id) SELECT 'Pionerarbejde (demo)', id FROM team RETURNING id
), category AS (
    INSERT INTO ds28.finance_category (kind, name) VALUES (1, 'Deltagere'), (2, 'Aktiviteter') RETURNING id, kind
)
INSERT INTO ds28.finance_entry (category_id, activity_id, name, budget_dkk, is_participant_payment)
SELECT category.id, NULL, 'Deltagerbetaling', 42000, TRUE FROM category WHERE kind = 1
UNION ALL
SELECT category.id, activity.id, 'Materialer til pionerarbejde', 5000, FALSE FROM category CROSS JOIN activity WHERE kind = 2;

INSERT INTO ds28.material (name, unit, price) VALUES ('Rafte, 3 meter', 'stk.', 45), ('Besnøringsreb', 'rulle', 120);

UPDATE ds28.asp_net_users SET group_id = 9999 WHERE normalized_email = upper(:'demo_email');
INSERT INTO ds28.asp_net_user_roles (user_id, role_id)
SELECT users.id, roles.id
FROM ds28.asp_net_users AS users CROSS JOIN ds28.asp_net_roles AS roles
WHERE users.normalized_email = upper(:'demo_email') AND roles.name IN ('CampAdmin', 'MaterialAdmin')
ON CONFLICT DO NOTHING;

COMMIT;
