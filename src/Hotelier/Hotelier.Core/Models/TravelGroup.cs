namespace Hotelier.Core.Models;

public record TravelGroup(string GroupId, DateOnly ArrivalDate, IReadOnlyCollection<Traveller> Travellers);
