ALTER TABLE ds28.stored_file DROP CONSTRAINT stored_file_purpose_check;

ALTER TABLE ds28.stored_file ADD CONSTRAINT stored_file_purpose_check
    CHECK (purpose IN ('CatalogImage', 'ProfilePicture', 'SiteImage'));
