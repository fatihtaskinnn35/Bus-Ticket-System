SELECT ut.UserId, u.Email, ut.TripId, t.TripNo, t.Departure, t.OriginId, t.DestinationId
FROM UserTrips ut
JOIN AspNetUsers u ON u.Id = ut.UserId
JOIN Trips t       ON t.Id = ut.TripId
ORDER BY t.Departure;
