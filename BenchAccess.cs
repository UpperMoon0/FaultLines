using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using Placed = StardewValley.Object;

namespace FaultLines;

// The host grants a single reservation per bench. Grant and release travel in
// the bench's own replicated fields, alongside held items and recipe changes.
// Inventory and recipe debits stay on the screen which owns the farmer.
internal sealed class BenchAccess
{
    private const string Token="NsTut.FaultLines/Reservation";
    private const string Request="ReserveBench", Denied="BenchBusy", Cancel="CancelBench", Reload="ReloadBench";
    private static readonly PerScreen<BenchAccess> Screens=new(()=>new());
    private static IModHelper helper=null!;
    private static string modId=null!;
    private record Ticket(string Id,string Location,int X,int Y,string? Ring);
    private record Lease(Ticket Ticket,long Player,Placed Bench);
    private readonly Dictionary<Placed,Lease> leases=new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Placed,int> hopperRetries=new(ReferenceEqualityComparer.Instance);
    private Lease? waiting;
    private StationMenu? menu;
    private Lease? editing;
    private uint ticks;

    internal static void Register(IModHelper mod,string id)
    {
        helper=mod;
        modId=id;
        mod.Events.Multiplayer.ModMessageReceived+=(_,e)=>{
            if(e.FromModID==modId && Context.IsWorldReady) Screens.Value.Receive(e);
        };
        mod.Events.GameLoop.UpdateTicked+=(_,_)=>{
            if(Context.IsWorldReady) Screens.Value.Update();
        };
        mod.Events.Multiplayer.PeerDisconnected+=(_,e)=>Screens.Value.ReleasePlayer(e.Peer.PlayerID);
        mod.Events.GameLoop.DayEnding+=(_,_)=>Screens.Value.Close();
        mod.Events.GameLoop.ReturnedToTitle+=(_,_)=>Screens.Value=new();
    }

    private static Ticket Describe(Placed bench)=>new(Guid.NewGuid().ToString("N"),bench.Location.NameOrUniqueName,
        (int)bench.TileLocation.X,(int)bench.TileLocation.Y,RingDesigns.Pending(bench)?bench.lastInputItem.Value.QualifiedItemId:null);
    private static void Send(Ticket ticket,string type,long peer)=>
        helper.Multiplayer.SendMessage(ticket,type,new[]{modId},new[]{peer});

    internal static bool Reserved(Placed bench)=>Game1.IsMasterGame
        ? Screens.Value.leases.ContainsKey(bench) : bench.modData.ContainsKey(Token);

    internal static void Interact(Placed bench)
    {
        var screen=Screens.Value;
        if(screen.waiting!=null || screen.editing!=null) return;
        var lease=new Lease(Describe(bench),Game1.player.UniqueMultiplayerID,bench);
        if(Game1.IsMasterGame)
        {
            if(!screen.Reserve(lease)){Game1.showRedMessage("Bench in use");return;}
            screen.Enter(lease);
        }
        else
        {
            screen.waiting=lease;
            screen.ticks=0;
            Send(lease.Ticket,Request,Game1.MasterPlayer.UniqueMultiplayerID);
        }
    }

    private static bool Matches(Lease lease)
    {
        var bench=lease.Bench;
        return lease.Ticket.Ring is { } id
            ? RingDesigns.Pending(bench) && bench.MinutesUntilReady<=0 && bench.lastInputItem.Value.QualifiedItemId==id
            : Stations.Idle(bench);
    }

    private bool Reserve(Lease lease)
    {
        if(!Matches(lease) || !leases.TryAdd(lease.Bench,lease)) return false;
        lease.Bench.modData[Token]=lease.Ticket.Id;
        return true;
    }

    private void Receive(ModMessageReceivedEventArgs e)
    {
        if(e.Type is not (Request or Denied or Cancel or Reload)) return;
        var ticket=e.ReadAs<Ticket>();
        if(e.Type==Denied && e.FromPlayerID==Game1.MasterPlayer.UniqueMultiplayerID && waiting?.Ticket.Id==ticket.Id)
        {
            waiting=null;
            Game1.showRedMessage("Bench in use");
            return;
        }
        if(!Game1.IsMasterGame) return;
        if(e.Type==Cancel)
        {
            ReleasePlayer(e.FromPlayerID,ticket.Id);
            return;
        }
        var player=Game1.GetPlayer(e.FromPlayerID,onlyOnline:true);
        if(player?.currentLocation is { } location && location.NameOrUniqueName==ticket.Location &&
           location.objects.TryGetValue(new Vector2(ticket.X,ticket.Y),out var bench) && Stations.For(bench)!=null)
        {
            if(e.Type==Reload)
            {
                // The SMAPI message can beat the chest's network delta.
                hopperRetries[bench]=180;
                return;
            }
            if(e.Type==Request && Utility.tileWithinRadiusOfPlayer(ticket.X,ticket.Y,2,player) &&
               Reserve(new(ticket,e.FromPlayerID,bench))) return;
        }
        if(e.Type==Request) Send(ticket,Denied,e.FromPlayerID);
    }

    private static bool Owns(Lease lease)=>lease.Bench.modData.TryGetValue(Token,out var id) && id==lease.Ticket.Id;

    private void Enter(Lease lease)
    {
        waiting=null;
        try
        {
            if(!Context.IsPlayerFree || !RingDesigns.InReach(lease.Bench) || !Matches(lease)) return;
            if(lease.Ticket.Ring!=null)
            {
                if(RingDesigns.Collect(lease.Bench)) Game1.playSound("coin");
                else Game1.showRedMessage("Inventory full");
            }
            else
            {
                menu=new StationMenu(lease.Bench,Stations.Jeweler);
                Game1.activeClickableMenu=menu;
                editing=lease;
            }
        }
        finally { if(editing!=lease) Release(lease); }
    }

    internal static bool CanEdit(Placed bench)=>Screens.Value.editing is { } lease &&
        ReferenceEquals(lease.Bench,bench) && Owns(lease);

    internal static void Finish(StationMenu closed)
    {
        var screen=Screens.Value;
        if(screen.menu!=closed || screen.editing is not { } active) return;
        screen.editing=null;
        screen.menu=null;
        screen.Release(active);
    }

    private static bool PlacedAtTile(Placed bench)=>bench.Location?.objects.TryGetValue(bench.TileLocation,out var current)==true &&
        ReferenceEquals(current,bench);

    private void Update()
    {
        if(waiting is { } pending)
        {
            if(!Context.IsPlayerFree || !RingDesigns.InReach(pending.Bench) || ++ticks>600)
            {
                waiting=null;
                Send(pending.Ticket,Cancel,Game1.MasterPlayer.UniqueMultiplayerID);
            }
            else if(Owns(pending)) Enter(pending);
        }
        if(editing is { } active && (Game1.activeClickableMenu!=menu || !RingDesigns.InReach(active.Bench) || !Owns(active)))
        {
            if(Game1.activeClickableMenu==menu) menu!.exitThisMenu();
            else Finish(menu!);
        }
        if(!Game1.IsMasterGame) return;
        foreach(var lease in leases.Values)
            if(!Owns(lease) || !PlacedAtTile(lease.Bench) ||
               Game1.GetPlayer(lease.Player,onlyOnline:true)?.currentLocation!=lease.Bench.Location) Release(lease);
        foreach(var (bench,left) in hopperRetries)
        {
            if(left<=0 || !PlacedAtTile(bench) || bench.MinutesUntilReady>0) { hopperRetries.Remove(bench); continue; }
            hopperRetries[bench]=left-1;
            if(left%30==0) ReloadHopper(bench);
        }
    }

    private void Release(Lease lease)
    {
        if(Owns(lease)) lease.Bench.modData.Remove(Token);
        if(Game1.IsMasterGame && leases.Remove(lease.Bench)) ReloadHopper(lease.Bench);
    }

    private void ReleasePlayer(long player,string? ticket=null)
    {
        foreach(var lease in leases.Values)
            if(lease.Player==player && (ticket==null || lease.Ticket.Id==ticket)) Release(lease);
    }

    private void Close()
    {
        if(editing!=null) Release(editing);
        editing=null;
        menu=null;
        waiting=null;
        foreach(var lease in leases.Values) Release(lease);
        hopperRetries.Clear();
    }

    private static void ReloadHopper(Placed bench)
    {
        if(!Reserved(bench) && Stations.Idle(bench) && Stations.Fixed(bench)!=null && PlacedAtTile(bench))
            _=bench.AttemptAutoLoad(Game1.player);
    }

    // A farmhand closing a hopper or harvesting a machine must use the same
    // host-side admission check as pipe loading and manual operations.
    internal static bool AutoLoad(Placed __instance,ref Task<bool> __result)
    {
        if(Stations.For(__instance)==null || (Game1.IsMasterGame && !Reserved(__instance))) return true;
        if(!Game1.IsMasterGame && __instance.Location!=null)
            Send(Describe(__instance),Reload,Game1.MasterPlayer.UniqueMultiplayerID);
        __result=Task.FromResult(false);
        return false;
    }
}
