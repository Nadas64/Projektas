namespace backend.Dtos;

public sealed record EmailMessage(string To, string Subject, string Body);
