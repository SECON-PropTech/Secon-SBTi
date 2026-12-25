-- Session version
ALTER TABLE app_user ADD COLUMN session_version integer NOT NULL DEFAULT 0;

-- User sessions
CREATE TABLE user_session (
    id UUID PRIMARY KEY,
    user_id UUID NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,

    CONSTRAINT fk_user_session_user
        FOREIGN KEY (user_id)
        REFERENCES app_user(id)
        ON DELETE CASCADE
);

CREATE INDEX ix_user_session_user_id
    ON user_session(user_id);

CREATE INDEX ix_user_session_expires_at
    ON user_session(expires_at);