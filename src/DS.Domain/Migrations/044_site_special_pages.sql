ALTER TABLE ds28.activity ADD COLUMN is_catalog_published BOOLEAN NOT NULL DEFAULT FALSE;

CREATE TABLE ds28.participant_price (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    kind VARCHAR(16) NOT NULL CONSTRAINT ck_participant_price_kind CHECK (kind IN ('FullWeek', 'HalfWeek', 'Day')),
    amount_dkk INTEGER NOT NULL CONSTRAINT ck_participant_price_amount CHECK (amount_dkk >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_participant_price_kind UNIQUE (kind)
);
