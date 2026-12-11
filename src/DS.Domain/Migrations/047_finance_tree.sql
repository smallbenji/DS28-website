CREATE TABLE ds28.finance_category (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    kind INTEGER NOT NULL CHECK (kind IN (1, 2)),
    parent_id INTEGER,
    name VARCHAR(160) NOT NULL CHECK (length(btrim(name)) > 0),
    version BIGINT NOT NULL DEFAULT 1 CHECK (version > 0),
    CONSTRAINT uq_finance_category_id_kind UNIQUE (id, kind),
    CONSTRAINT fk_finance_category_parent FOREIGN KEY (parent_id, kind)
        REFERENCES ds28.finance_category(id, kind) ON DELETE RESTRICT,
    CONSTRAINT ck_finance_category_not_own_parent CHECK (parent_id <> id)
);

CREATE INDEX idx_finance_category_parent ON ds28.finance_category(parent_id, kind);

CREATE TABLE ds28.finance_entry (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    category_id INTEGER NOT NULL REFERENCES ds28.finance_category(id) ON DELETE RESTRICT,
    activity_id INTEGER REFERENCES ds28.activity(id) ON DELETE SET NULL,
    name VARCHAR(160) NOT NULL CHECK (length(btrim(name)) > 0),
    budget_dkk NUMERIC(14, 2),
    actual_dkk NUMERIC(14, 2),
    version BIGINT NOT NULL DEFAULT 1 CHECK (version > 0)
);

CREATE INDEX idx_finance_entry_category ON ds28.finance_entry(category_id);
CREATE INDEX idx_finance_entry_activity ON ds28.finance_entry(activity_id);
