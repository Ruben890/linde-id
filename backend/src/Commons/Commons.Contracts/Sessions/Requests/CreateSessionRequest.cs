using System.Text.Json.Serialization;

namespace Commons.Contracts.Sessions.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateSessionRequest(string ExternalReference);
