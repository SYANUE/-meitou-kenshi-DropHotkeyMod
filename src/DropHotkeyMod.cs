using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace DropHotkey;

/// <summary>
/// Drops the item under the cursor by lifting it and letting the game's own drop handle it, so every window a drag can drop from works the
/// same way: a character's inventory, bag and limbs, a body's loot, and a container, storage, bench or building. The trade window is left
/// alone. The binding is registered in Meitou's Controls screen; Shift drops the whole stack.
/// </summary>
public sealed class DropHotkeyMod : IMod
{
    /// <summary>
    /// The item windows the hotkey may drop from, by the id or kind a screen registers: every character window and every container window.
    /// The trader's screen is deliberately absent, and a trade is refused again in <see cref="OnKeyPressed"/>.
    /// </summary>
    internal static readonly string[] DropScreens =
    [
        "inventory", "bag", "limbs", "loot", "loot-bag",
        "storage", "storage-own", "bench", "bench-own", "building", "building-own",
    ];

    public void Initialize(ModContext context)
    {
        context.AddUi(new ItemCellCaptureUi());
        context.AddKeyAction("drop_hovered_item", "Drop hovered item", OnKeyPressed, Binding.Of(Key.G));
        context.Log("Drop Hotkey 0.2.0 loaded: drops from every item window a drag can drop from, shops excepted. "
                    + "Rebind 'Drop hovered item' in Settings > Controls.");
    }

    /// <summary>
    /// The press: lift the item the pointer is over and drop it. The lift is the game's own, so the access, reach, lock, prosthetic and
    /// looting rules of a drag apply; the drop is its own too, so a body's loot rolls pickpocket and marks the item stolen exactly as a
    /// drag does.
    /// </summary>
    static void OnKeyPressed(ModKeyContext key)
    {
        if (key.Snapshot.Trade is not null) return;
        if (key.Frame is not { } frame) return;

        if (ItemCellCaptureUi.Under(frame.Pointer, key.Tick) is not { } captured)
        {
            frame.Notify("Drop Hotkey: hover an item in an inventory or a container first.", true);
            return;
        }

        if (ActorFor(key, captured) is not { } actor)
        {
            frame.Notify("Drop Hotkey: select a character first.", true);
            return;
        }

        int count = key.Shift ? Math.Max(1, captured.View.Quantity) : 1;
        key.Enqueue(new LiftItem(actor, captured.Owner, captured.Token, count) { Tick = key.Tick });
        key.Enqueue(new DropHeld { Tick = key.Tick });
    }

    /// <summary>
    /// The character who does the dropping: a character window's own character for its inventory, bag or limbs; the player's first selected
    /// character for a body's loot (the game lifts loot as the opener) or a container, storage, bench or building window.
    /// </summary>
    static CharacterId? ActorFor(ModKeyContext key, CapturedItem captured)
    {
        bool ownWindow = captured.Owner.Holder == ItemHolder.Character && !captured.IsLoot;
        if (ownWindow) return captured.Owner.Character;

        if (key.Selected.Count > 0) return key.Selected[0];
        return captured.Owner.Holder == ItemHolder.Character ? captured.Owner.Character : null;
    }
}

/// <summary>
/// Remembers where each item cell was drawn and which item it showed, for every window in <see cref="DropHotkeyMod.DropScreens"/>: the
/// press then finds the cell under the pointer. It adds no controls of its own.
/// </summary>
internal sealed class ItemCellCaptureUi : IUiExtension
{
    /// <summary>
    /// The mod's extension id, stable so its contributions stay associated with it.
    /// </summary>
    public string Id => "drop-hotkey.item-cell-capture";

    /// <summary>
    /// How many ticks a captured cell stays usable, so a closed window's cells are not hit by a later press.
    /// </summary>
    const long FreshTicks = 10;

    /// <summary>
    /// The cells seen in the last frames, by screen, owner and cell index.
    /// </summary>
    static readonly Dictionary<string, CapturedItem> s_cells = new(StringComparer.Ordinal);

    public void Register(UiRegistration registration)
    {
        foreach (var screen in DropHotkeyMod.DropScreens)
            registration.AddScreenControls(screen, UiScreens.ItemCells, UiAnchorPlacement.Inside, Capture);
    }

    /// <summary>
    /// Records one item cell; adds nothing to the screen.
    /// </summary>
    static UiNode? Capture(UiScreenContext context)
    {
        if (context.Item is not { } item) return null;

        var owner = item.Owner;
        string id = $"{context.Screen}|{owner.Holder}|{owner.Character}|{owner.Site}|{item.Item.Index}";
        s_cells[id] = new CapturedItem(context.Screen, context.Kind, owner, item.Item, context.Anchor, context.Tick);

        if (s_cells.Count > 1024)
            Prune(context.Tick);

        return null;
    }

    /// <summary>
    /// The cell under <paramref name="pointer"/> captured within the last <see cref="FreshTicks"/> ticks, or null.
    /// </summary>
    internal static CapturedItem? Under(Vector2 pointer, long tick)
    {
        CapturedItem? found = null;
        foreach (var cell in s_cells.Values)
        {
            if (tick - cell.Tick > FreshTicks || !cell.Rect.Contains(pointer.X, pointer.Y)) continue;

            if (found is null || cell.Tick > found.Tick) found = cell;
        }

        if (s_cells.Count > 256) Prune(tick);
        return found;
    }

    /// <summary>
    /// Forgets the cells no window drew lately.
    /// </summary>
    static void Prune(long tick)
    {
        foreach (var (id, cell) in s_cells)
            if (tick - cell.Tick > FreshTicks)
                s_cells.Remove(id);
    }
}

/// <summary>
/// One item cell as last drawn: the window it belongs to, whose inventory it is, the item, its rectangle and the tick it was drawn.
/// </summary>
internal sealed record CapturedItem(string Screen, string Kind, ItemOwner Owner, InventoryItemView View, UiRect Rect, long Tick)
{
    /// <summary>
    /// The item a lift names (snapshot identity so a stale cell cannot move a different item).
    /// </summary>
    internal InventoryItemToken Token => InventoryItemToken.Of(View);

    /// <summary>
    /// Whether the window shows a body's loot (its items are taken as the opener, with the pickpocket roll), rather than a character's own
    /// inventory.
    /// </summary>
    internal bool IsLoot => Kind is "loot" or "loot-bag" || Screen is "loot" or "loot-bag";
}
