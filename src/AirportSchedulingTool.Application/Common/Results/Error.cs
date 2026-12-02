namespace AirportSchedulingTool.Application.Common.Results;

public sealed record Error(string Code, ErrorKind Kind, string Message);
