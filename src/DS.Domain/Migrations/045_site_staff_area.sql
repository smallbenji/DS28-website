CREATE TABLE ds28.site_staff_area (
    position_id INTEGER PRIMARY KEY REFERENCES ds28.org_position(id) ON DELETE CASCADE,
    public_name VARCHAR(200) NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0,
    logo_file_id INTEGER NULL REFERENCES ds28.stored_file(id) ON DELETE SET NULL,
    open_spots INTEGER NULL CONSTRAINT ck_site_staff_area_open_spots CHECK (open_spots IS NULL OR open_spots > 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX ix_site_staff_area_logo_file_id ON ds28.site_staff_area(logo_file_id);
