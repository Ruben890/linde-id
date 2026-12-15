namespace Commons.Application.DTOs.Messaging;

public sealed record EventPosition(string Topic, int Partition, long Offset, string Key);
