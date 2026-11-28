using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Enums;
using backend.Gateways.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class PriceAlertChecker(
    IUnitOfWork uow,
    IFinnhubGateway finnhub,
    IEmailSender emailSender,
    ILogger<PriceAlertChecker> logger)
{
    public async Task CheckAsync(CancellationToken cancellationToken = default)
    {
        var alerts = await uow.PriceAlerts.GetActiveAsync(cancellationToken);
        if (alerts.Count == 0)
        {
            return;
        }

        var triggered = new List<(PriceAlert Alert, decimal Price)>();

        foreach (var group in alerts.GroupBy(a => a.Symbol))
        {
            var price = await finnhub.GetCurrentPriceAsync(group.Key, cancellationToken);
            if (price is null)
            {
                logger.LogDebug("No current price for {Symbol}; skipped {Count} alert(s).", group.Key, group.Count());
                continue;
            }

            foreach (var alert in group)
            {
                if (!IsHit(alert, price.Value))
                {
                    continue;
                }

                alert.TriggeredAt = DateTime.UtcNow;
                alert.IsActive = false;
                triggered.Add((alert, price.Value));
            }
        }

        if (triggered.Count == 0)
        {
            logger.LogDebug("Checked {Count} active price alert(s); none triggered.", alerts.Count);
            return;
        }

        try
        {
            await uow.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Price alerts changed while they were being checked; skipped notifications.");
            return;
        }

        var sent = 0;
        var failed = 0;

        foreach (var (alert, price) in triggered)
        {
            var recipient = alert.User?.Email;
            if (string.IsNullOrWhiteSpace(recipient))
            {
                logger.LogInformation(
                    "Price alert {AlertId} triggered, but user {UserId} has no email address.",
                    alert.Id,
                    alert.UserId);
                continue;
            }

            try
            {
                await emailSender.SendAsync(BuildMessage(alert, price, recipient), cancellationToken);
                sent++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Failed to send the email for price alert {AlertId}.", alert.Id);
            }
        }

        logger.LogInformation(
            "Price alert check finished: {Checked} checked, {Triggered} triggered, {Sent} email(s) sent, {Failed} failed.",
            alerts.Count,
            triggered.Count,
            sent,
            failed);
    }

    private static bool IsHit(PriceAlert alert, decimal price) => alert.Condition switch
    {
        AlertCondition.Above => price >= alert.TargetPrice,
        AlertCondition.Below => price <= alert.TargetPrice,
        _ => false
    };

    private static EmailMessage BuildMessage(PriceAlert alert, decimal price, string recipient)
    {
        var comparison = alert.Condition == AlertCondition.Above ? "above" : "below";
        var subject = $"{alert.Symbol} is {comparison} {alert.TargetPrice:0.##}";

        var body = $"""
            Your price alert for {alert.Symbol} triggered.

            Target:        {comparison} {alert.TargetPrice:0.##}
            Current price: {price:0.##}
            Triggered at:  {alert.TriggeredAt:yyyy-MM-dd HH:mm} UTC

            This alert is now inactive. You can create a new one from the stock page.
            """;

        return new EmailMessage(recipient, subject, body);
    }
}
