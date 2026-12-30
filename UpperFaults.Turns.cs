using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    // Stability, aftershocks and support durability span deposits, so the unit of
    // serialization is a chamber. The host grants through the same replicated
    // dictionary as the changes. A separate "done" message could overtake them.
    private const string TurnKey = Key + "MiningTurn";
    private const string RequestTurn = "RequestMiningTurn";
    private const string ProjectileBlast = "FaultProjectileBlast";
    private sealed record BlastTile(string Room, int Day, int X, int Y);
    private const string CancelTurn = "CancelMiningTurn";
    private sealed record Turn(string Id, string Room, int Day);
    private sealed record Grant(Turn Turn, GameLocation Cave, long Player)
    {
        public bool Issued;
        public int Age;
    }
    private sealed class MiningQueue
    {
        public readonly List<Grant> Requests = new();
        public readonly List<Action> Work = new();
        public readonly Dictionary<GameLocation, Dictionary<Vector2, Farmer>> Blasts = new();
        public GameLocation? Room;
        public Turn? Pending;
        public uint Age;
        public bool Applying;
    }
    private static readonly PerScreen<MiningQueue> Mining = new(() => new());
    private static IModHelper turnHelper = null!;

    private void RegisterTurns()
    {
        turnHelper = helper;
        helper.Events.Multiplayer.ModMessageReceived += ReceiveTurn;
        helper.Events.Multiplayer.PeerDisconnected += (_, e) => Cancel(e.Peer.PlayerID);
        helper.Events.GameLoop.UpdateTicked += (_, _) => UpdateTurns();
        helper.Events.GameLoop.DayEnding += (_, _) => Mining.Value = new();
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (!Context.IsMainPlayer) return;
            Utility.ForEachLocation(room =>
            {
                RecoverMiningTurn(room);
                return true;
            }, includeInteriors: true, includeGenerated: false);
        };
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Mining.Value = new();
    }

    // Active grants are process-local. No grant survives loading a saved farm,
    // even if the room itself still has today's data and Prepare keeps it.
    private static void RecoverMiningTurn(GameLocation room)
    {
        if (Context.IsMainPlayer && InFaults(room) && room.modData.ContainsKey(TurnKey))
            room.modData.Remove(TurnKey);
    }

    private static void Cancel(long player, string? id = null)
    {
        var requests = Mining.Value.Requests;
        foreach (var grant in requests.Where(r => r.Player == player && (id == null || r.Turn.Id == id)).ToArray())
        {
            if (Owns(grant.Cave, grant.Turn)) grant.Cave.modData.Remove(TurnKey);
            requests.Remove(grant);
        }
    }

    private static bool Owns(GameLocation cave, Turn turn) =>
        cave.modData.TryGetValue(TurnKey, out string id) && id == turn.Id;

    private static void ReceiveTurn(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || e.FromModID != ModId) return;
        if (e.Type == ProjectileBlast)
        {
            var hit = e.ReadAs<BlastTile>();
            var shooter = Game1.GetPlayer(e.FromPlayerID, onlyOnline: true);
            if (hit == null || hit.Day != Game1.Date.TotalDays || shooter?.currentLocation is not { } cave
                || !InFaults(cave) || cave.Name != hit.Room || !shooter.modData.ContainsKey(Opened)) return;
            var tile = new Vector2(hit.X, hit.Y);
            if (NeedsMiningTurn(cave, tile)) cave.destroyObject(tile, shooter);
            return;
        }
        if (e.Type is not (RequestTurn or CancelTurn)) return;
        var turn = e.ReadAs<Turn>();
        if (turn == null || !Guid.TryParseExact(turn.Id, "N", out _)) return;
        if (e.Type == CancelTurn) { Cancel(e.FromPlayerID, turn.Id); return; }
        var farmer = Game1.GetPlayer(e.FromPlayerID, onlyOnline: true);
        if (farmer?.currentLocation is not { } room || !InFaults(room) || room.Name != turn.Room
            || turn.Day != Game1.Date.TotalDays || !farmer.modData.ContainsKey(Opened)) return;
        var requests = Mining.Value.Requests;
        if (!requests.Any(g => g.Player == e.FromPlayerID && (!g.Issued || g.Turn.Id == turn.Id)))
            requests.Add(new(turn, room, e.FromPlayerID));
    }

    private static void SendTurn(Turn turn, string type) =>
        turnHelper.Multiplayer.SendMessage(turn, type, new[] { ModId }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });

    private static bool Busy(GameLocation cave) =>
        cave.modData.ContainsKey(TurnKey) || Mining.Value.Blasts.ContainsKey(cave);

    // Replay the native tool call on its owner's screen after the preceding change
    // arrives. This keeps inventory, XP, professions and discoveries farmer-local.
    private static bool Defer(GameLocation room, Action apply)
    {
        var queue = Mining.Value;
        if (queue.Applying || (Context.IsMainPlayer && !Busy(room))) return false;
        if (queue.Pending == null)
        {
            queue.Pending = new(Guid.NewGuid().ToString("N"), room.Name, Game1.Date.TotalDays);
            queue.Room = room;
            queue.Age = 0;
            if (!Context.IsMainPlayer) SendTurn(queue.Pending, RequestTurn);
        }
        if (queue.Room == room) queue.Work.Add(apply);
        return true;
    }

    private static void InteractWithDeposit(GameLocation cave, Vector2 tile, bool twin)
    {
        var farmer = Game1.player;
        var item = farmer.CurrentItem;
        var gear = HeldGear(farmer);
        var installed = Installed(cave, tile);
        void Apply()
        {
            if (!CanDepart(cave) || !Context.IsPlayerFree || farmer != Game1.player
                || farmer.CurrentItem != item || HeldGear(farmer) != gear || Installed(cave, tile) != installed) return;
            string? error = twin ? TakeTwin(cave, tile, farmer) : Brace(cave, tile, farmer);
            if (error != null) Game1.showRedMessage(error);
        }
        if (!Defer(cave, Apply)) Apply();
    }

    // A detonation is a world event, not a cancellable player input. Native bombs
    // detonate on the host. An explosive projectile can be simulated by its owner.
    private static bool DeferBlast(GameLocation room, Vector2 tile, Farmer who)
    {
        if (!Context.IsMainPlayer)
        {
            if (who == Game1.player)
                turnHelper.Multiplayer.SendMessage(new BlastTile(room.Name, Game1.Date.TotalDays, (int)tile.X, (int)tile.Y),
                    ProjectileBlast, new[] { ModId }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
            return true;
        }
        if (!Busy(room)) return false;
        var blasts = Mining.Value.Blasts;
        if (!blasts.TryGetValue(room, out var hits)) blasts.Add(room, hits = new());
        hits.TryAdd(tile, who);
        return true;
    }

    private static void DrainBlasts(MiningQueue queue)
    {
        if (queue.Blasts.Count == 0) return;
        foreach (var (room, hits) in queue.Blasts.ToArray())
        {
            if (room.modData.ContainsKey(TurnKey)) continue;
            queue.Blasts.Remove(room);
            if (!room.modData.TryGetValue(Key + "Day", out string day) || day != Game1.Date.TotalDays.ToString()
                || room.modData.ContainsKey(Closed)) continue;
            foreach (var (tile, owner) in hits)
            {
                if (Stability(room) == 0) break;
                if (NeedsMiningTurn(room, tile)) room.destroyObject(tile, owner);
            }
            SealIfCollapsed(room);
        }
    }

    private static void UpdateTurns()
    {
        if (!Context.IsWorldReady) return;
        var queue = Mining.Value;
        if (Context.IsMainPlayer)
        {
            foreach (var grant in queue.Requests.ToArray())
            {
                var cave = grant.Cave;
                if (Game1.GetPlayer(grant.Player, onlyOnline: true)?.currentLocation != cave
                    || grant.Turn.Day != Game1.Date.TotalDays || ++grant.Age > 900 || (grant.Issued && !Owns(cave, grant.Turn)))
                    Cancel(grant.Player, grant.Turn.Id);
            }
            DrainBlasts(queue);
            foreach (var grant in queue.Requests)
            {
                var cave = grant.Cave;
                if (!Busy(cave) && !cave.modData.ContainsKey(Closed))
                {
                    cave.modData[TurnKey] = grant.Turn.Id;
                    grant.Issued = true;
                }
            }
        }
        if (queue.Pending is not { } pending || queue.Room is not { } room) return;
        bool active = Game1.currentLocation == room && pending.Day == Game1.Date.TotalDays
            && ++queue.Age < 300 && !room.modData.ContainsKey(Closed) && Stability(room) > 0;
        bool granted = Context.IsMainPlayer ? !room.modData.ContainsKey(TurnKey) : Owns(room, pending);
        if (active && !granted) return;
        try
        {
            queue.Applying = true;
            if (active)
                foreach (var action in queue.Work)
                {
                    if (Stability(room) == 0) break;
                    action();
                }
        }
        finally
        {
            queue.Applying = false;
            queue.Work.Clear();
            queue.Pending = null;
            queue.Room = null;
            if (!Context.IsMainPlayer)
            {
                if (granted) room.modData.Remove(TurnKey);
                else SendTurn(pending, CancelTurn);
            }
        }
    }
}
