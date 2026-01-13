namespace Hotelier.Core.Contracts;

public record MoveGroupRequest(string FromRoomCode, string ToRoomCode, string GroupId);
