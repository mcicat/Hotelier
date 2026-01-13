using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Contracts;

public record MoveGroupResult(bool Success, string? Error, Option<RoomOccupancy> FromRoom, Option<RoomOccupancy> ToRoom);
