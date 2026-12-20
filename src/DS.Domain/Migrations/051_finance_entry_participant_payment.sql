ALTER TABLE ds28.finance_entry
    ADD COLUMN is_participant_payment BOOLEAN NOT NULL DEFAULT FALSE,
    ADD CONSTRAINT ck_finance_entry_participant_payment_actual
        CHECK (NOT is_participant_payment OR actual_dkk IS NULL);

CREATE UNIQUE INDEX uq_finance_entry_participant_payment ON ds28.finance_entry(is_participant_payment) WHERE is_participant_payment;
