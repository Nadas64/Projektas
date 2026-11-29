using backend.Dtos;
using backend.Gateways.Interfaces;

namespace Backend.Tests.Integration;

public sealed class StubEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}
