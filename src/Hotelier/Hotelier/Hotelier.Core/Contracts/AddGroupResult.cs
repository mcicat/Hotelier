using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Contracts;

public record AddGroupResult(bool Success, string? Error, Option<TravelGroup> Group);
