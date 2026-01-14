namespace Hotelier.Core.Contracts;

public record AddRoomRequest(string RoomCode, int BedCount, string? GroupId);
