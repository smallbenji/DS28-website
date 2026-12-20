ALTER TABLE ds28.group_pre_signup
    ADD COLUMN signed_up_by_user_id TEXT REFERENCES ds28.asp_net_users(id) ON DELETE SET NULL;

CREATE INDEX idx_group_pre_signup_signed_up_by_user_id ON ds28.group_pre_signup(signed_up_by_user_id);
