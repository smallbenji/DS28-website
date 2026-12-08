CREATE TABLE ds28.site_page (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    slug VARCHAR(200) NOT NULL,
    type VARCHAR(16) NOT NULL CONSTRAINT ck_site_page_type CHECK (type IN ('Page', 'News')),
    title VARCHAR(200) NOT NULL,
    summary TEXT,
    body_html TEXT NOT NULL DEFAULT '',
    hero_image_file_id INTEGER NULL REFERENCES ds28.stored_file(id) ON DELETE SET NULL,
    status VARCHAR(16) NOT NULL DEFAULT 'Draft' CONSTRAINT ck_site_page_status CHECK (status IN ('Draft', 'Published')),
    published_at TIMESTAMPTZ NULL,
    menu_order INTEGER NULL,
    seo_description VARCHAR(300),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ NULL
);

CREATE UNIQUE INDEX uq_site_page_slug ON ds28.site_page(slug) WHERE deleted_at IS NULL;

CREATE INDEX ix_site_page_hero_image_file_id ON ds28.site_page(hero_image_file_id);

CREATE TABLE ds28.site_redirect (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    from_path VARCHAR(500) NOT NULL,
    to_path VARCHAR(500) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_site_redirect_from_path UNIQUE (from_path)
);
