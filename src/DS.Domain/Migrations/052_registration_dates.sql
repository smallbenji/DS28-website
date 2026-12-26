ALTER TABLE ds28.registration_settings
    ADD COLUMN pre_signup_opens_on DATE NULL,
    ADD COLUMN pre_signup_closes_on DATE NULL,
    ADD COLUMN signup_opens_on DATE NULL,
    ADD COLUMN signup_closes_on DATE NULL,
    ADD COLUMN activity_wish_round_opens_on DATE NULL,
    ADD COLUMN activity_wish_round_closes_on DATE NULL,
    ADD COLUMN activity_signup_opens_on DATE NULL,
    ADD COLUMN activity_signup_closes_on DATE NULL,
    ADD COLUMN payment_due_on DATE NULL,
    ADD CONSTRAINT ck_registration_settings_pre_signup_dates CHECK (pre_signup_closes_on >= pre_signup_opens_on),
    ADD CONSTRAINT ck_registration_settings_signup_dates CHECK (signup_closes_on >= signup_opens_on),
    ADD CONSTRAINT ck_registration_settings_activity_wish_round_dates CHECK (activity_wish_round_closes_on >= activity_wish_round_opens_on),
    ADD CONSTRAINT ck_registration_settings_activity_signup_dates CHECK (activity_signup_closes_on >= activity_signup_opens_on);
