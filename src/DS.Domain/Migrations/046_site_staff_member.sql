CREATE TABLE ds28.site_staff_member (
    user_id TEXT PRIMARY KEY REFERENCES ds28.asp_net_users(id) ON DELETE CASCADE,
    title VARCHAR(200) NULL,
    district VARCHAR(16) NULL CONSTRAINT ck_site_staff_member_district CHECK (district IN ('DANEHOF', 'FIONIA')),
    sort_order INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
