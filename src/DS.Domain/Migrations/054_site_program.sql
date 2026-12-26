CREATE TABLE ds28.site_program_day (
    camp_day_id INTEGER PRIMARY KEY REFERENCES ds28.camp_day(id) ON DELETE RESTRICT,
    title VARCHAR(100) NOT NULL DEFAULT '',
    description VARCHAR(300) NOT NULL DEFAULT '',
    is_published BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE ds28.site_program_item (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    camp_day_id INTEGER NOT NULL REFERENCES ds28.site_program_day(camp_day_id) ON DELETE CASCADE,
    start_time TIME NOT NULL,
    title VARCHAR(120) NOT NULL,
    description VARCHAR(500) NOT NULL DEFAULT '',
    icon VARCHAR(40),
    is_leaders_only BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE INDEX ix_site_program_item_camp_day_id ON ds28.site_program_item(camp_day_id);
