using Hotelier.Core.Models;

namespace Hotelier.Core.Contracts;

public record MoveTravellerResult(bool Success, string? Error, RoomOccupancy? FromRoom, RoomOccupancy? ToRoom);
