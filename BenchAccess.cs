using Microsoft.Xna.Framework;
using System.Runtime.CompilerServices;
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
    private record Ticket(string Id,string Location,int X,int Y,string? Ring,string? Product);
    private record Lease(Ticket Ticket,long Player,Placed Bench);
    private readonly Dictionary<Placed,Lease> leases=new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Placed,int> hopperRetries=new(ReferenceEqualityComparer.Instance);
    private static readonly ConditionalWeakTable<Placed,object> watched=new();
    private Lease? waiting;
    private StardewValley.Menus.IClickableMenu? menu;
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
        mod.Events.GameLoop.SaveLoaded+=(_,_)=>RecoverReservations();
        mod.Events.GameLoop.ReturnedToTitle+=(_,_)=>Screens.Value=new();
    }

    // Reservation tokens live in synchronized object data; the owning lease is
    // process-local. A save taken before release must not lock a restarted farm.
    private static void RecoverReservations()
    {
        if (!Context.IsMainPlayer) return;
        Utility.ForEachLocation(location =>
        {
            foreach (var bench in location.objects.Values)
                RecoverReservation(bench);
            return true;
        }, includeInteriors: true, includeGenerated: false);
    }

    private static void RecoverReservation(Placed bench)
    {
        if (!Managed(bench) || !bench.modData.ContainsKey(Token) || Reserved(bench)) return;
        bench.modData.Remove(Token);
        if (bench.heldObject.Value != null && bench.MinutesUntilReady <= 0)
            bench.readyForHarvest.Value = true;
    }

    private static Ticket Describe(Placed bench)=>new(Guid.NewGuid().ToString("N"),bench.Location.NameOrUniqueName,
        (int)bench.TileLocation.X,(int)bench.TileLocation.Y,RingDesigns.Pending(bench)?bench.lastInputItem.Value.QualifiedItemId:null,
        bench.readyForHarvest.Value?bench.heldObject.Value?.QualifiedItemId:null);
    private static void Send(Ticket ticket,string type,long peer)=>
        helper.Multiplayer.SendMessage(ticket,type,new[]{modId},new[]{peer});

    internal static bool Managed(Placed bench)=>Stations.For(bench)!=null || PolishingWheel.IsWheel(bench);
    private static bool CanReload(Placed bench)=>PolishingWheel.IsWheel(bench) || Stations.Fixed(bench)!=null;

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
        if(lease.Ticket.Product is { } product)
            return bench.MinutesUntilReady<=0 && bench.heldObject.Value?.QualifiedItemId==product &&
                (bench.readyForHarvest.Value || Owns(lease));
        return lease.Ticket.Ring is { } id
            ? RingDesigns.Pending(bench) && bench.MinutesUntilReady<=0 && bench.lastInputItem.Value.QualifiedItemId==id
            : Stations.Idle(bench);
    }

    private bool Reserve(Lease lease)
    {
        if(!Matches(lease) || !leases.TryAdd(lease.Bench,lease)) return false;
        // Pipes only extract ready machines. Keep the item on the bench until
        // the requesting screen confirms it fits in the farmer's backpack.
        if(lease.Ticket.Product!=null) lease.Bench.readyForHarvest.Value=false;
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
           location.objects.TryGetValue(new Vector2(ticket.X,ticket.Y),out var bench) && Managed(bench))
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
            if(lease.Ticket.Product!=null)
            {
                var bench=lease.Bench;
                var product=bench.heldObject.Value;
                var copy=product.getOne();
                copy.Stack=product.Stack;
                if(!Game1.player.couldInventoryAcceptThisItem(copy) || !Game1.player.addItemToInventoryBool(copy))
                {
                    Game1.showRedMessage("Inventory full");
                    return;
                }
                bench.heldObject.Value=null;
                bench.readyForHarvest.Value=false;
                bench.showNextIndex.Value=false;
                bench.ResetParentSheetIndex();
                Game1.playSound("coin");
            }
            else if(lease.Ticket.Ring!=null)
            {
                if(RingDesigns.Collect(lease.Bench)) Game1.playSound("coin");
                else Game1.showRedMessage("Inventory full");
            }
            else
            {
                menu=PolishingWheel.IsWheel(lease.Bench) ? new PolishingMenu(lease.Bench)
                    : new StationMenu(lease.Bench,Stations.For(lease.Bench)!);
                Game1.activeClickableMenu=menu;
                editing=lease;
            }
        }
        finally { if(editing!=lease) Release(lease); }
    }

    internal static bool CanEdit(Placed bench)=>Screens.Value.editing is { } lease &&
        ReferenceEquals(lease.Bench,bench) && Owns(lease);

    internal static void Finish(StardewValley.Menus.IClickableMenu closed)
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
        {
            var bench=lease.Bench;
            if(!PlacedAtTile(bench) || Game1.GetPlayer(lease.Player,onlyOnline:true)?.currentLocation!=bench.Location)
            {
                Release(lease);
                continue;
            }
            // A modData removal can become visible before interpolated item
            // fields from the same delta. Keep pipes and clock ticks excluded
            // until both item slots reflect the completed transaction.
            if(!Owns(lease) && ReferenceEquals(bench.heldObject.Value,bench.heldObject.TargetValue) &&
               ReferenceEquals(bench.lastInputItem.Value,bench.lastInputItem.TargetValue)) Release(lease);
        }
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
        if(!Game1.IsMasterGame || !leases.Remove(lease.Bench)) return;
        if(lease.Ticket.Product!=null && lease.Bench.heldObject.TargetValue!=null)
            lease.Bench.readyForHarvest.Value=true;
        else ReloadHopper(lease.Bench);
    }

    // A zero-minute machine with an output normally becomes ready again on
    // every clock tick. Don't re-expose a reserved output to pipes.
    internal static bool CanAdvance(Placed __instance)=>!Managed(__instance) ||
        __instance.heldObject.Value==null || __instance.MinutesUntilReady>0 || !Reserved(__instance);

    // Held buttons and controller repeats can enter native collection without
    // another SMAPI ButtonPressed event. Route those through the same grant.
    internal static bool MachineAction(Placed __instance,Farmer __0,bool __1,ref bool __result)
    {
        if(__1 || !__instance.readyForHarvest.Value || !Managed(__instance)) return true;
        if(__0.IsLocalPlayer && Context.IsPlayerFree && RingDesigns.InReach(__instance)) Interact(__instance);
        __result=true;
        return false;
    }

    // Simple Logistics clears the output directly, bypassing the vanilla
    // hopper callback. Observe that transition once per machine and defer
    // reload until the transfer and any native restart have finished.
    internal static void WatchHarvest(Placed bench)
    {
        if(!Game1.IsMasterGame) return;
        watched.GetValue(bench,static machine=>{
            machine.readyForHarvest.fieldChangeVisibleEvent+=(_,wasReady,ready)=>{
                if(wasReady && !ready && Game1.IsMasterGame && machine.heldObject.Value==null &&
                   !Reserved(machine) && CanReload(machine))
                    Screens.Value.hopperRetries[machine]=180;
            };
            return new object();
        });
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
        if(waiting is { } pending && !Game1.IsMasterGame)
            Send(pending.Ticket,Cancel,Game1.MasterPlayer.UniqueMultiplayerID);
        waiting=null;
        foreach(var lease in leases.Values) Release(lease);
        hopperRetries.Clear();
    }

    private static void ReloadHopper(Placed bench)
    {
        if(!Reserved(bench) && Stations.Idle(bench) && CanReload(bench) && PlacedAtTile(bench))
            _=bench.AttemptAutoLoad(Game1.player);
    }

    // A farmhand closing a hopper or harvesting a machine must use the same
    // host-side admission check as pipe loading and manual operations.
    internal static bool AutoLoad(Placed __instance,ref Task<bool> __result)
    {
        if(!Managed(__instance) || (Game1.IsMasterGame && !Reserved(__instance))) return true;
        if(!Game1.IsMasterGame && __instance.Location!=null)
            Send(Describe(__instance),Reload,Game1.MasterPlayer.UniqueMultiplayerID);
        __result=Task.FromResult(false);
        return false;
    }
}
