namespace Hotelier.Core.Contracts;

public record MoveTravellerRequest(string FromRoomCode, string ToRoomCode, string Surname, string FirstName, DateOnly DateOfBirth);
