CREATE TABLE ds28.billing_basis (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    group_id INTEGER NOT NULL REFERENCES ds28.scout_group(id) ON DELETE RESTRICT,
    full_week_count INTEGER NOT NULL
        CONSTRAINT ck_billing_basis_full_week_count CHECK (full_week_count >= 0),
    half_week_count INTEGER NOT NULL
        CONSTRAINT ck_billing_basis_half_week_count CHECK (half_week_count >= 0),
    single_day_scout_count INTEGER NOT NULL
        CONSTRAINT ck_billing_basis_single_day_scout_count CHECK (single_day_scout_count >= 0),
    single_day_count INTEGER NOT NULL
        CONSTRAINT ck_billing_basis_single_day_count CHECK (single_day_count >= 0),
    full_week_price_dkk INTEGER,
    half_week_price_dkk INTEGER,
    day_price_dkk INTEGER,
    total_amount_dkk BIGINT NOT NULL,
    created_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_billing_basis_prices CHECK (
        (full_week_count = 0 OR full_week_price_dkk IS NOT NULL)
        AND (half_week_count = 0 OR half_week_price_dkk IS NOT NULL)
        AND (single_day_count = 0 OR day_price_dkk IS NOT NULL)
    ),
    CONSTRAINT ck_billing_basis_total CHECK (
        total_amount_dkk = full_week_count::BIGINT * COALESCE(full_week_price_dkk, 0)
            + half_week_count::BIGINT * COALESCE(half_week_price_dkk, 0)
            + single_day_count::BIGINT * COALESCE(day_price_dkk, 0)
    )
);

CREATE INDEX idx_billing_basis_group_id ON ds28.billing_basis(group_id, id);
CREATE INDEX idx_billing_basis_created_by_user_id ON ds28.billing_basis(created_by_user_id);
