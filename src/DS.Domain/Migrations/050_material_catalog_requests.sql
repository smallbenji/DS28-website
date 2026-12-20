ALTER TABLE ds28.material
    ADD COLUMN description TEXT,
    ADD COLUMN unit TEXT NOT NULL DEFAULT 'stk.'
        CONSTRAINT ck_material_unit CHECK (length(btrim(unit)) > 0),
    ADD COLUMN kind INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_material_kind CHECK (kind IN (1, 2)),
    ADD COLUMN supplier TEXT,
    ADD COLUMN fully_purchased_at TIMESTAMPTZ,
    ADD COLUMN fully_purchased_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    ADD COLUMN buyer_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    ADD CONSTRAINT ck_material_fully_purchased_by
        CHECK (fully_purchased_by_user_id IS NULL OR fully_purchased_at IS NOT NULL);

CREATE INDEX idx_material_fully_purchased_by_user_id ON ds28.material(fully_purchased_by_user_id);
CREATE INDEX idx_material_buyer_user_id ON ds28.material(buyer_user_id);

CREATE TABLE ds28.material_purchase (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    material_id INTEGER NOT NULL REFERENCES ds28.material(id) ON DELETE RESTRICT,
    quantity INTEGER NOT NULL
        CONSTRAINT ck_material_purchase_quantity CHECK (quantity > 0),
    total_price_dkk NUMERIC(12, 2) NOT NULL
        CONSTRAINT ck_material_purchase_total_price CHECK (total_price_dkk >= 0),
    purchased_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    purchased_on DATE NOT NULL,
    supplier TEXT,
    note TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ
);

CREATE INDEX idx_material_purchase_material_id ON ds28.material_purchase(material_id);
CREATE INDEX idx_material_purchase_purchased_by_user_id ON ds28.material_purchase(purchased_by_user_id);

CREATE TABLE ds28.material_request (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    activity_id INTEGER NOT NULL REFERENCES ds28.activity(id) ON DELETE RESTRICT,
    title TEXT NOT NULL
        CONSTRAINT ck_material_request_title CHECK (length(btrim(title)) > 0),
    url TEXT,
    quantity INTEGER NOT NULL
        CONSTRAINT ck_material_request_quantity CHECK (quantity > 0),
    note TEXT,
    suggested_price_dkk NUMERIC(10, 2)
        CONSTRAINT ck_material_request_suggested_price CHECK (suggested_price_dkk >= 0),
    status INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_material_request_status CHECK (status IN (1, 2, 3, 4)),
    rejection_reason TEXT,
    question TEXT,
    answer TEXT,
    material_id INTEGER REFERENCES ds28.material(id) ON DELETE RESTRICT,
    source INTEGER
        CONSTRAINT ck_material_request_source CHECK (source IN (1, 2, 3)),
    line_status INTEGER
        CONSTRAINT ck_material_request_line_status CHECK (line_status IN (1, 2, 3)),
    created_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    reviewed_at TIMESTAMPTZ,
    reviewed_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    question_asked_at TIMESTAMPTZ,
    question_asked_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    answered_at TIMESTAMPTZ,
    answered_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    status_changed_at TIMESTAMPTZ,
    status_changed_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ,
    CONSTRAINT ck_material_request_rejected
        CHECK (status <> 4 OR length(btrim(coalesce(rejection_reason, ''))) > 0),
    CONSTRAINT ck_material_request_question
        CHECK (status <> 2 OR length(btrim(coalesce(question, ''))) > 0),
    CONSTRAINT ck_material_request_approved
        CHECK (status <> 3 OR (material_id IS NOT NULL AND source IS NOT NULL AND line_status IS NOT NULL)),
    CONSTRAINT ck_material_request_line_status_approved
        CHECK (line_status IS NULL OR status = 3)
);

CREATE INDEX idx_material_request_activity_id ON ds28.material_request(activity_id);
CREATE INDEX idx_material_request_material_id ON ds28.material_request(material_id);
CREATE INDEX idx_material_request_status ON ds28.material_request(status);
CREATE INDEX idx_material_request_created_by_user_id ON ds28.material_request(created_by_user_id);
CREATE INDEX idx_material_request_reviewed_by_user_id ON ds28.material_request(reviewed_by_user_id);
CREATE INDEX idx_material_request_question_asked_by_user_id ON ds28.material_request(question_asked_by_user_id);
CREATE INDEX idx_material_request_answered_by_user_id ON ds28.material_request(answered_by_user_id);
CREATE INDEX idx_material_request_status_changed_by_user_id ON ds28.material_request(status_changed_by_user_id);

CREATE TABLE ds28.material_request_camp_day (
    material_request_id INTEGER NOT NULL REFERENCES ds28.material_request(id) ON DELETE CASCADE,
    camp_day_id INTEGER NOT NULL REFERENCES ds28.camp_day(id) ON DELETE RESTRICT,
    PRIMARY KEY (material_request_id, camp_day_id)
);

CREATE INDEX ix_material_request_camp_day_camp_day_id ON ds28.material_request_camp_day(camp_day_id);
