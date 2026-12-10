using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ServiceCore.Hubs
{
    public class RemoteCommand {
        public string Type { get; set; }
        public string Data { get; set; }
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public class MonitoringHub : Hub
    {
        // Thread-safe command queue: AgentId -> Queue of pending commands
        public static readonly ConcurrentDictionary<string, ConcurrentQueue<RemoteCommand>> AgentCommands = 
            new ConcurrentDictionary<string, ConcurrentQueue<RemoteCommand>>();

        // Track active watchers: AgentId -> Number of people viewing
        public static readonly ConcurrentDictionary<string, int> WatcherCounts = 
            new ConcurrentDictionary<string, int>();

        public async Task JoinMonitoring(string agentId)
        {
            agentId = agentId?.Trim();
            System.Console.WriteLine($"[HUB] Client {Context.ConnectionId} joining Agent {agentId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Agent_{agentId}");
            WatcherCounts.AddOrUpdate(agentId, 1, (k, v) => v + 1);
            Context.Items["Watching"] = agentId;
        }

        public override async Task OnDisconnectedAsync(System.Exception? exception)
        {
            if (Context.Items.TryGetValue("Watching", out var agentIdObj) && agentIdObj is string agentId)
            {
                WatcherCounts.AddOrUpdate(agentId, 0, (k, v) => Math.Max(0, v - 1));
            }
            await base.OnDisconnectedAsync(exception);
        }

        public async Task LeaveMonitoring(string agentId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Agent_{agentId}");
            if (Context.Items.TryGetValue("Watching", out var agentIdObj) && agentIdObj is string aId && aId == agentId)
            {
                WatcherCounts.AddOrUpdate(agentId, 0, (k, v) => Math.Max(0, v - 1));
                Context.Items.Remove("Watching");
            }
        }

        public static bool IsWatched(string agentId)
        {
            return WatcherCounts.TryGetValue(agentId, out var count) && count > 0;
        }

        public async Task RegisterAgent(string agentId)
        {
            agentId = agentId?.Trim();
            System.Console.WriteLine($"[HUB] Agent {agentId} registered with connection {Context.ConnectionId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Agent_{agentId}_Stream");
        }

        public async Task PushFrame(string agentId, string base64Frame)
        {
            await Clients.Group($"Agent_{agentId}").SendAsync("ReceiveFrame", base64Frame);
        }

        public async Task SendCommand(string agentId, string type, string data)
        {
            // Legacy support for polling
            var queue = AgentCommands.GetOrAdd(agentId, _ => new ConcurrentQueue<RemoteCommand>());
            queue.Enqueue(new RemoteCommand { Type = type, Data = data });

            // Real-time Push
            if (type != "mouse_move") {
                System.Console.WriteLine($"[HUB] Pushing command {type} to Agent {agentId}");
            }
            await Clients.Group($"Agent_{agentId}_Stream").SendAsync("ReceiveCommand", type, data);
        }
    }
}
