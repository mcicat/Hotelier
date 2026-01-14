-- Clear existing data
TRUNCATE TABLE room_occupants, rooms, travellers, travel_groups CASCADE;

-- Insert travel groups
INSERT INTO travel_groups (group_id, arrival_date) VALUES
('A12345', CURRENT_DATE),
('C1D234', CURRENT_DATE),
('B98765', CURRENT_DATE + INTERVAL '1 day'),
('B98777', CURRENT_DATE + INTERVAL '1 day');

-- Insert travellers
INSERT INTO travellers (group_id, surname, first_name, date_of_birth) VALUES
-- Group A12345
('A12345', 'Miller', 'Anna', '1990-05-12'),
('A12345', 'Miller', 'Jon', '2012-03-01'),

-- Group C1D234
('C1D234', 'Turner', 'Maya', '1986-11-23'),
('C1D234', 'Turner', 'Leo', '1984-04-06'),
('C1D234', 'Turner', 'Noah', '2015-07-18'),

-- Group B98765
('B98765', 'Khan', 'Aisha', '1992-09-03'),
('B98765', 'Nguyen', 'Tuan', '1991-02-14'),

-- Group B98777
('B98777', 'Khan', 'Tuan', '1992-09-03'),
('B98777', 'Nguyen', 'Aisha', '1991-02-14');

-- Insert rooms
INSERT INTO rooms (room_code, bed_count, group_id) VALUES
('0101', 2, 'A12345'),
('0102', 3, 'C1D234'),
('0201', 2, 'B98765'),
('0202', 1, NULL);

-- Assign travellers to rooms
INSERT INTO room_occupants (room_code, traveller_id)
SELECT '0101', id FROM travellers WHERE group_id = 'A12345' LIMIT 2;

INSERT INTO room_occupants (room_code, traveller_id)
SELECT '0102', id FROM travellers WHERE group_id = 'C1D234' LIMIT 3;

INSERT INTO room_occupants (room_code, traveller_id)
SELECT '0201', id FROM travellers WHERE group_id = 'B98765' LIMIT 2;
