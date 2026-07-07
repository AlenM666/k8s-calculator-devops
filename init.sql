CREATE TABLE IF NOT EXISTS calculations (
    id SERIAL PRIMARY KEY,
    operand_a NUMERIC NOT NULL,
    operand_b NUMERIC NOT NULL,
    operator VARCHAR(1) NOT NULL,
    result NUMERIC NOT NULL,
    created_at TIMESTAMP DEFAULT NOW()
);
