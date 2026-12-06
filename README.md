# DS DataStructures

High-performance C# data structures for Unity 2022.3 LTS. The runtime has no Unity engine or third-party package dependencies.

## Data Structures

| Type | Namespace | Description |
|------|-----------|-------------|
| `ListDict<TKey, TValue>` | DS.Collections | Dictionary backed by a list for ordered iteration |
| `LListDict<TKey, TValue>` | DS.Collections | LinkedList-backed dictionary |
| `MinHeap<T>` | DS.Collections | Min-heap priority queue |
| `PooledLinkedList<T>` | DS.Collections | Object-pooled linked list |
| `TypeListDict` | DS.Collections | Type-keyed dictionary |
| `TimerContainer` | DS.Collections | Timer management container |
| `LRUCache<TKey, TValue>` | DS.Collections | Least Recently Used cache |
| `SlotMap<T>` | SlotMap | Slot map with generational indices |
| `BillBoard` | DS | Billboard data structure |
| `Graph` | DS | Graph data structure |
| `StructDictionary<TKey, TValue>` | DS | Struct-based dictionary |
| `BitUtils` | (global) | Bit manipulation utilities |

## Installation (Unity)

### Via Git URL (Package Manager)

Open **Window → Package Manager**, then choose **+ → Add package from git URL…**. Install the current default branch with `https://github.com/mice/ds-data-structures.git` or pin a release with this URL.

```text
https://github.com/mice/ds-data-structures.git#v1.0.1
```

### Via local path

Clone this repository and use **Add package from disk…** to select its root `package.json`.

## Basic Usage

```csharp
using DS.Collections;

var inventory = new ListDict<string, int>();
inventory.Add("potion", 3);
int potionCount = inventory["potion"];
```

The **Basic Usage** sample is available from the package's **Samples** tab in Package Manager.

## Known Limitations

- The supported Unity editor line is 2022.3 LTS.
- This release is available as a Unity UPM source package.

## License

MIT. [License text](LICENSE)
