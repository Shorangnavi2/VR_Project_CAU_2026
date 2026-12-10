using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [SerializeField] int capacity = 8;
    [Tooltip("ClearAll 때 비우지 않고 남길 물건 종류 (예: Stage 2 인형 Doll1~5)")]
    [SerializeField] List<ItemDefinition> keepOnClear = new();
    readonly List<PuzzleItem> items = new();

    public IReadOnlyList<PuzzleItem> Items => items;
    public int ActiveIndex { get; private set; } = -1;
    public PuzzleItem Active =>
        ActiveIndex >= 0 && ActiveIndex < items.Count ? items[ActiveIndex] : null;
    public bool IsFull => items.Count >= capacity;
    public event Action Changed;

    public bool Add(PuzzleItem item)
    {
        if (item == null || IsFull || items.Contains(item)) return false;
        item.StoreInInventory();
        items.Add(item);
        ActiveIndex = items.Count - 1;          // 방금 주운 것을 활성으로
        Changed?.Invoke();
        return true;
    }

    public PuzzleItem TakeActive()
    {
        var item = Active;
        if (item == null) return null;
        items.RemoveAt(ActiveIndex);
        if (ActiveIndex >= items.Count) ActiveIndex = items.Count - 1;
        Changed?.Invoke();
        return item;
    }

    // 인벤토리를 비움 (Keep On Clear에 있는 종류는 남김)
    // 비운 물건은 삭제하지 않고, 원래 크기로 되돌려 숨긴 채 씬에 남김
    // 예: Stage 2 진입 시 RoomEntryTrigger의 On Player Entered에서 호출
    public void ClearAll()
    {
        var active = Active;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i];
            if (item != null && item.definition != null && keepOnClear.Contains(item.definition)) continue;
            if (item != null) item.HideInInventory();   // 손에 든 것도 내려놓고 숨김
            items.RemoveAt(i);
        }
        // 들고 있던 물건이 남았으면 계속 들고, 아니면 마지막 물건(없으면 빈손)
        int keptActive = active != null ? items.IndexOf(active) : -1;
        ActiveIndex = keptActive >= 0 ? keptActive : items.Count - 1;
        Changed?.Invoke();                              // 손 표시·왼손 목록 갱신
    }

    public void Cycle(int dir = 1)
    {
        if (items.Count == 0) return;
        ActiveIndex = (ActiveIndex + dir + items.Count) % items.Count;
        Changed?.Invoke();
    }
}
