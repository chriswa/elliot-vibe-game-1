using Game1.Defs;

namespace Game1.Entities;

/// <summary>
/// What you are carrying, as a count per <see cref="ItemKind"/>.
///
/// Counts rather than slots: every item here stacks and none of them have individual state, so
/// a slot list would only be a harder way to store the same numbers. <see cref="Slots"/> is the
/// ordered view the HUD and the selection keys work in.
/// </summary>
public sealed class Inventory
{
    private readonly int[] _counts = new int[Items.All.Length];

    /// <summary>Which slot the use and cook keys act on. Kept in range as things run out.</summary>
    public int Selected { get; private set; }

    public int Count(ItemKind kind) => _counts[(int)kind];

    public int Total => _counts.Sum();

    /// <summary>Every kind, in enum order, so a slot never moves under the player's fingers as
    /// they pick things up. Empty kinds still occupy their place.</summary>
    public static IReadOnlyList<ItemStats> Slots => Items.All;

    public ItemKind SelectedKind => Items.All[Selected].Kind;

    public bool HasSelected => _counts[Selected] > 0;

    public void Add(ItemKind kind, int count = 1) => _counts[(int)kind] += Math.Max(0, count);

    public bool Remove(ItemKind kind, int count = 1)
    {
        if (_counts[(int)kind] < count) return false;
        _counts[(int)kind] -= count;
        return true;
    }

    public void Select(int slot) => Selected = Math.Clamp(slot, 0, Items.All.Length - 1);

    /// <summary>Steps the selection, wrapping. Only ever lands on a slot that has something in
    /// it, unless the whole inventory is empty.</summary>
    public void Step(int direction)
    {
        if (Total == 0) { Selected = Math.Clamp(Selected, 0, Items.All.Length - 1); return; }

        for (int i = 1; i <= Items.All.Length; i++)
        {
            int next = ((Selected + direction * i) % Items.All.Length + Items.All.Length)
                % Items.All.Length;
            if (_counts[next] > 0) { Selected = next; return; }
        }
    }

    /// <summary>Moves the selection onto something you actually have — called after a use, so
    /// eating your last roast does not leave the cursor on an empty slot.</summary>
    public void SettleSelection()
    {
        if (Total == 0 || _counts[Selected] > 0) return;
        Step(1);
    }
}
