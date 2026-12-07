-- Cash payments and manually recorded refunds.

USE sportclub_db;

CREATE TABLE IF NOT EXISTS payments (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7)',
    payment_no VARCHAR(20) NOT NULL COMMENT 'Payment number',
    booking_id CHAR(36) NOT NULL COMMENT 'Booking paid for',
    payer_id CHAR(36) NOT NULL COMMENT 'Customer who paid',
    method VARCHAR(30) NOT NULL DEFAULT 'CASH' COMMENT 'Cash received at the venue',
    provider VARCHAR(30) NOT NULL DEFAULT 'CASH' COMMENT 'Cash register',
    amount DECIMAL(10,2) NOT NULL COMMENT 'Amount (baht)',
    currency CHAR(3) NOT NULL DEFAULT 'THB' COMMENT 'Currency',
    status VARCHAR(30) NOT NULL DEFAULT 'SUCCEEDED' COMMENT 'Recorded status',
    paid_at DATETIME(6) NULL COMMENT 'Paid at (UTC)',
    received_by CHAR(36) NULL COMMENT 'Staff who took the cash',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_payments_payment_no (payment_no),
    KEY ix_payments_booking_id (booking_id),
    KEY ix_payments_payer_id (payer_id),
    KEY ix_payments_received_by (received_by),
    CONSTRAINT fk_payments_booking FOREIGN KEY (booking_id) REFERENCES bookings (id),
    CONSTRAINT fk_payments_payer FOREIGN KEY (payer_id) REFERENCES users (id),
    CONSTRAINT fk_payments_received_by FOREIGN KEY (received_by) REFERENCES users (id),
    CONSTRAINT ck_payments_method CHECK (method = 'CASH'),
    CONSTRAINT ck_payments_provider CHECK (provider = 'CASH'),
    CONSTRAINT ck_payments_status CHECK (status IN ('SUCCEEDED', 'REFUNDED', 'PARTIALLY_REFUNDED')),
    CONSTRAINT ck_payments_amount CHECK (amount > 0)
) ENGINE = InnoDB COMMENT = 'Cash payments | การชำระเงินสด';

CREATE TABLE IF NOT EXISTS refunds (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7)',
    payment_id CHAR(36) NOT NULL COMMENT 'Payment refunded',
    amount DECIMAL(10,2) NOT NULL COMMENT 'Amount (baht)',
    refund_percent DECIMAL(5,2) NOT NULL COMMENT 'Percent by the policy at the time',
    reason VARCHAR(30) NOT NULL COMMENT 'Why',
    status VARCHAR(30) NOT NULL COMMENT 'Status',
    requested_by CHAR(36) NULL COMMENT 'Staff or customer who requested it',
    processed_at DATETIME(6) NULL COMMENT 'Recorded at (UTC)',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC)',
    PRIMARY KEY (id),
    KEY ix_refunds_payment_id (payment_id),
    KEY ix_refunds_requested_by (requested_by),
    CONSTRAINT fk_refunds_payment FOREIGN KEY (payment_id) REFERENCES payments (id),
    CONSTRAINT fk_refunds_requested_by FOREIGN KEY (requested_by) REFERENCES users (id),
    CONSTRAINT ck_refunds_reason CHECK (reason IN ('CANCELLATION', 'WEATHER', 'ADMIN', 'RESCHEDULE')),
    CONSTRAINT ck_refunds_status CHECK (status IN ('PENDING', 'SUCCEEDED', 'FAILED')),
    CONSTRAINT ck_refunds_amount CHECK (amount > 0),
    CONSTRAINT ck_refunds_percent CHECK (refund_percent BETWEEN 0 AND 100)
) ENGINE = InnoDB COMMENT = 'Manually recorded cash refunds | การคืนเงินสด';
