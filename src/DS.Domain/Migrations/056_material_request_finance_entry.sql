ALTER TABLE ds28.material_request
    ADD COLUMN finance_entry_id INTEGER REFERENCES ds28.finance_entry(id) ON DELETE RESTRICT;

CREATE INDEX idx_material_request_finance_entry_id ON ds28.material_request(finance_entry_id);
