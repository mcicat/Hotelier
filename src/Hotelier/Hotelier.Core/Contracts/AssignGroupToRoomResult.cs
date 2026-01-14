using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Contracts;

public record AssignGroupToRoomResult(bool Success, string? Error, Option<RoomView> Room);
