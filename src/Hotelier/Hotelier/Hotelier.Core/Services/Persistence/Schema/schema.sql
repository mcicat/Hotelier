-- Create travel_groups table
CREATE TABLE IF NOT EXISTS travel_groups (
    group_id VARCHAR(6) PRIMARY KEY,
    arrival_date DATE NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Create travellers table
CREATE TABLE IF NOT EXISTS travellers (
    id SERIAL PRIMARY KEY,
    group_id VARCHAR(6) NOT NULL,
    surname VARCHAR(100) NOT NULL,
    first_name VARCHAR(100) NOT NULL,
    date_of_birth DATE NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (group_id) REFERENCES travel_groups(group_id) ON DELETE CASCADE
);

-- Create rooms table
CREATE TABLE IF NOT EXISTS rooms (
    room_code VARCHAR(4) PRIMARY KEY,
    bed_count INTEGER NOT NULL CHECK (bed_count > 0),
    group_id VARCHAR(6),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (group_id) REFERENCES travel_groups(group_id) ON DELETE SET NULL
);

-- Create room_occupants table (junction table for rooms and travellers)
CREATE TABLE IF NOT EXISTS room_occupants (
    room_code VARCHAR(4) NOT NULL,
    traveller_id INTEGER NOT NULL,
    assigned_at TIMESTAMP NOT NULL DEFAULT NOW(),
    PRIMARY KEY (room_code, traveller_id),
    FOREIGN KEY (room_code) REFERENCES rooms(room_code) ON DELETE CASCADE,
    FOREIGN KEY (traveller_id) REFERENCES travellers(id) ON DELETE CASCADE
);

-- Create indexes for performance
CREATE INDEX IF NOT EXISTS idx_travellers_group_id ON travellers(group_id);
CREATE INDEX IF NOT EXISTS idx_rooms_group_id ON rooms(group_id);
CREATE INDEX IF NOT EXISTS idx_room_occupants_room_code ON room_occupants(room_code);
CREATE INDEX IF NOT EXISTS idx_room_occupants_traveller_id ON room_occupants(traveller_id);
CREATE INDEX IF NOT EXISTS idx_travel_groups_arrival_date ON travel_groups(arrival_date);
