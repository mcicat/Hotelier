using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Contracts;

public record AddRoomResult(bool Success, string? Error, Option<RoomOccupancy> Room);
