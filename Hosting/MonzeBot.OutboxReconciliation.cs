using System.Text.Json;
using System.Text.Json.Nodes;
using Mezon.Net.Models;
using Mezon.Net.Sdk;
using Microsoft.Extensions.Logging;
using Monze.Application;

namespace Monze;

public sealed partial class MonzeBot
{
    private const int ReconcileBatch = 20;
    private const int ReconcileLocalHistory = 500;

    /// <summary>
    /// Settles outbox rows whose delivery is uncertain using bot messages
    /// observed via gateway echo (<c>outbox_observed_message</c>) and local
    /// SQLite message store (fallback when PostgreSQL was unreachable at send
    /// or echo time), without calling the bot-restricted ListChannelMessages
    /// API (F-122). Found: the row is completed with that message id. Absent:
    /// the row is requeued for delivery.
    /// </summary>
    private async Task ReconcileUncertainOutboxAsync(MezonClient client, CancellationToken cancellationToken)
    {
        var rows = await _outbox.ClaimUncertainOutboxAsync(ReconcileBatch, cancellationToken);
        foreach (var row in rows)
        {
            var item = row.Item;
            var expected = Canonical(BuildOutboxContent(item).ToJson());
            var notBefore = item.DueAt.AddMinutes(-1).ToUnixTimeSeconds();
            var candidates = new HashSet<long>();
            try
            {
                var observed = await _outbox.FindObservedMessagesAsync(
                    row.ClanId,
                    item.ChannelId,
                    notBefore,
                    expected,
                    cancellationToken);
                for (var i = 0; i < observed.Count; i++)
                {
                    candidates.Add(observed[i]);
                }

                if (_messages is not null)
                {
                    var local = await _messages.ListRecentMessagesAsync(
                        item.ChannelId,
                        ReconcileLocalHistory,
                        cancellationToken: cancellationToken);
                    for (var i = 0; i < local.Count; i++)
                    {
                        var message = local[i];
                        if (message.SenderId == client.BotId
                            && (message.CreateTimeSeconds <= 0 || message.CreateTimeSeconds >= notBefore)
                            && Canonical(message.Content) == expected)
                        {
                            candidates.Add(message.MessageId);
                        }
                    }
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Outbox {OutboxId} reconciliation could not read observed messages; retrying later.", item.Id);
                continue;
            }

            var candidateList = candidates.ToList();
            var recorded = await _outbox.FindRecordedMessagesAsync(candidateList, cancellationToken);
            var found = candidateList.Where(id => !recorded.Contains(id)).Order().Cast<long?>().FirstOrDefault();
            if (found is { } messageId)
            {
                _logger.LogInformation("Outbox {OutboxId} was delivered before its ack was lost; recorded without resending.", item.Id);
                MonzeMetrics.OutboxDelivered.Add(1);
                await TryCompleteOutboxAsync(item.Id, item.LeaseToken, messageId, false, null);
            }
            else
            {
                _logger.LogInformation("Outbox {OutboxId} is not on its channel; it will be resent.", item.Id);
                await _outbox.RequeueUncertainOutboxAsync(item.Id, item.LeaseToken, cancellationToken);
            }
        }
    }

    /// <summary>
    /// The content in a comparable form: parsed and re-serialized the way the
    /// SDK does, without embed colours (informational cards pick a random
    /// colour each time they are built).
    /// </summary>
    private static string Canonical(string? contentJson)
    {
        if (string.IsNullOrWhiteSpace(contentJson))
        {
            return string.Empty;
        }

        try
        {
            var node = JsonNode.Parse(Mezon.Net.Client.MessageContent.Parse(contentJson).ToJson());
            RemoveColors(node);
            return node?.ToJsonString() ?? string.Empty;
        }
        catch (JsonException)
        {
            return contentJson;
        }
    }

    private static void RemoveColors(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject value:
                value.Remove("color");
                foreach (var (_, child) in value.ToList())
                {
                    RemoveColors(child);
                }

                break;
            case JsonArray items:
                foreach (var child in items)
                {
                    RemoveColors(child);
                }

                break;
        }
    }
}
