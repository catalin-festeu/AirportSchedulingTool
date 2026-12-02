-- Run against an empty local PostgreSQL 18 database after applying the EF migrations.
BEGIN;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM "Airlines") THEN
        RAISE EXCEPTION 'The seed requires an empty database. Reset the local database before running it.';
    END IF;
END;
$$;

CREATE TEMP TABLE seed_airlines (
    code text PRIMARY KEY,
    name text NOT NULL,
    hub text NOT NULL,
    first_destination text NOT NULL,
    second_destination text NOT NULL
) ON COMMIT DROP;

INSERT INTO seed_airlines (code, name, hub, first_destination, second_destination)
VALUES
    ('RO', 'TAROM', 'OTP', 'VIE', 'ATH'),
    ('LH', 'Lufthansa', 'FRA', 'CDG', 'AMS'),
    ('AF', 'Air France', 'CDG', 'FRA', 'MXP'),
    ('KL', 'KLM', 'AMS', 'CPH', 'DUB'),
    ('LO', 'LOT Polish Airlines', 'WAW', 'PRG', 'BUD');

INSERT INTO "Airlines" ("Id", "Code", "Name")
SELECT uuidv7(), code, name
FROM seed_airlines;

INSERT INTO "Aircraft" ("Id", "Model", "AircraftCode", "TailNumber", "AirlineCodeId", "SeatCapacity")
SELECT uuidv7(), fleet.model, fleet.aircraft_code,
       'DEMO-' || airline."Code" || fleet.aircraft_number, airline."Id", fleet.seat_capacity
FROM "Airlines" AS airline
JOIN seed_airlines AS seed ON seed.code = airline."Code"
CROSS JOIN (VALUES
    (1, 'Airbus A320', '320', 180),
    (2, 'Boeing 737-800', '738', 189),
    (3, 'Embraer 190', 'E90', 100)
) AS fleet(aircraft_number, model, aircraft_code, seat_capacity);

INSERT INTO "Flights" ("Id", "AirlineId", "FlightNumber", "OriginAirportCode", "DestinationAirportCode")
SELECT uuidv7(), airline."Id", seed.code || route.number, route.origin, route.destination
FROM seed_airlines AS seed
JOIN "Airlines" AS airline ON airline."Code" = seed.code
CROSS JOIN LATERAL (VALUES
    ('101', seed.hub, seed.first_destination),
    ('102', seed.first_destination, seed.hub),
    ('103', seed.hub, seed.second_destination),
    ('104', seed.second_destination, seed.hub)
) AS route(number, origin, destination);

-- Each airline's first aircraft gets four flights and the other two get three each.
-- Each aircraft alternates between the outbound and return flight on its route.
WITH numbered_aircraft AS (
    SELECT aircraft.*,
           row_number() OVER (PARTITION BY "AirlineCodeId" ORDER BY "TailNumber")::integer AS aircraft_number
    FROM "Aircraft" AS aircraft
),
assignments AS (
    SELECT flight."Id" AS flight_id, aircraft."Id" AS aircraft_id, aircraft."SeatCapacity" AS seats,
           ((CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::date + 1 + time '09:00') AT TIME ZONE 'UTC'
               + (aircraft.aircraft_number - 1) * interval '30 minutes'
               + leg.number * interval '2 hours 30 minutes' AS departure
    FROM numbered_aircraft AS aircraft
    JOIN "Airlines" AS airline ON airline."Id" = aircraft."AirlineCodeId"
    CROSS JOIN LATERAL generate_series(0, CASE WHEN aircraft.aircraft_number = 1 THEN 3 ELSE 2 END) AS leg(number)
    JOIN "Flights" AS flight ON flight."AirlineId" = airline."Id"
        AND flight."FlightNumber" = airline."Code" ||
            (101 + ((aircraft.aircraft_number - 1) % 2) * 2 + leg.number % 2)::text
)
INSERT INTO "FlightSchedules" (
    "Id", "FlightId", "AircraftId", "DepartureUtc", "ArrivalUtc", "TotalSeats", "RemainingSeats", "ScheduleStatus"
)
SELECT uuidv7(), flight_id, aircraft_id, departure, departure + interval '2 hours', seats, seats, 'OnTime'
FROM assignments;

WITH bookable_schedules AS (
    SELECT schedule."Id",
           row_number() OVER (
               PARTITION BY flight."AirlineId" ORDER BY schedule."DepartureUtc", schedule."Id"
           )::integer AS booking_number
    FROM "FlightSchedules" AS schedule
    JOIN "Flights" AS flight ON flight."Id" = schedule."FlightId"
)
INSERT INTO "Bookings" ("Id", "FlightScheduleId", "Quantity", "ConfirmationCode", "BookingStatus")
SELECT uuidv7(), "Id", booking_number, upper(left(replace(uuidv4()::text, '-', ''), 12)), 'Active'
FROM bookable_schedules
WHERE booking_number <= 2;

UPDATE "FlightSchedules" AS schedule
SET "RemainingSeats" = schedule."TotalSeats" - booked.seats
FROM (
    SELECT "FlightScheduleId", sum("Quantity")::integer AS seats
    FROM "Bookings"
    WHERE "BookingStatus" = 'Active'
    GROUP BY "FlightScheduleId"
) AS booked
WHERE schedule."Id" = booked."FlightScheduleId";

DO $$
BEGIN
    IF ROW(
        (SELECT count(*) FROM "Airlines"),
        (SELECT count(*) FROM "Aircraft"),
        (SELECT count(*) FROM "Flights"),
        (SELECT count(*) FROM "FlightSchedules"),
        (SELECT count(*) FROM "Bookings")
    ) <> ROW(5, 15, 20, 50, 10) THEN
        RAISE EXCEPTION 'The seed did not generate the expected record counts.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM "FlightSchedules"
        WHERE "DepartureUtc" <= CURRENT_TIMESTAMP OR "ArrivalUtc" <= "DepartureUtc"
    ) THEN
        RAISE EXCEPTION 'Seeded schedules must depart in the future and arrive after departure.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM (
            SELECT "DepartureUtc",
                   lag("ArrivalUtc") OVER (PARTITION BY "AircraftId" ORDER BY "DepartureUtc", "Id") AS previous_arrival
            FROM "FlightSchedules"
            WHERE "ScheduleStatus" <> 'Canceled'
        ) AS assignments
        WHERE "DepartureUtc" < previous_arrival + interval '30 minutes'
    ) THEN
        RAISE EXCEPTION 'Seeded aircraft assignments must have at least 30 minutes between flights.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM "FlightSchedules" AS schedule
        LEFT JOIN "Bookings" AS booking ON booking."FlightScheduleId" = schedule."Id"
            AND booking."BookingStatus" = 'Active'
        GROUP BY schedule."Id"
        HAVING schedule."RemainingSeats" < 0 OR
            schedule."RemainingSeats" <> schedule."TotalSeats" - coalesce(sum(booking."Quantity"), 0)
    ) THEN
        RAISE EXCEPTION 'Seeded booking quantities do not match remaining seat counts.';
    END IF;
END;
$$;

COMMIT;
