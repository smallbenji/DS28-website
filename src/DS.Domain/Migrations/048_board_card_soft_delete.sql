ALTER TABLE ds28.board_card ADD COLUMN deleted_at TIMESTAMPTZ;

ALTER TABLE ds28.board_card DROP CONSTRAINT board_card_work_item_id_board_id_key;

CREATE UNIQUE INDEX uq_board_card_work_item_id_board_id ON ds28.board_card(work_item_id, board_id) WHERE deleted_at IS NULL;

ALTER TABLE ds28.board_column ADD COLUMN deleted_at TIMESTAMPTZ;

ALTER TABLE ds28.board_column DROP CONSTRAINT board_column_board_id_position_key;

CREATE UNIQUE INDEX uq_board_column_board_id_position ON ds28.board_column(board_id, position) WHERE deleted_at IS NULL;
