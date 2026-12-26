CREATE TABLE ds28.site_faq_item (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    question VARCHAR(300) NOT NULL,
    answer_html TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0,
    is_published BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX ix_site_faq_item_sort_order ON ds28.site_faq_item(sort_order);
