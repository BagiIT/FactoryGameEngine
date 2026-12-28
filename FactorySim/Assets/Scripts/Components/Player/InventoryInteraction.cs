using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim;

public struct InventoryInteraction : IComponentData
{
    public int SelectedSlot;

    public int DragSourceSlot;
    public int DragAmount;

    public uint DragItemId;

    public bool IsDragging;
    public bool IsSplitting;
    public bool IsOpen;

    public bool IsDragPending;

    public float DragTimer;
    public float2 DragStartPosition;

    public void CancelDrag()
    {
        DragSourceSlot = -1;
        DragAmount = 0;
        DragItemId = 0;

        IsDragging = false;
        IsSplitting = false;
        IsDragPending = false;

        DragTimer = 0f;
        DragStartPosition = float2.Zero;
    }

    public void ClearSelection()
    {
        SelectedSlot = -1;

        CancelDrag();
    }
}