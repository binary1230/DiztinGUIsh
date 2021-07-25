using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Xml.Serialization;
using Diz.Core.util;
using DynamicData;
using DynamicData.Binding;
using JetBrains.Annotations;
using EnumerableEx = System.Linq.EnumerableEx;

namespace Diz.Core.model.byteSources
{
    public class Storage2
    {
        SourceCache<ByteEntry, int> data = new SourceCache<ByteEntry, int>(t=>t)
    }
    
    /// <summary>
    /// Sparse version of Storage which only stores bytes as they are created.
    /// Slower for indexed access, but, much better when you have a huge and mostly empty list
    /// i.e. great for stuff like emulator address spaces which are huge and basically empty except
    /// for a few key areas.
    /// </summary>
    public class StorageSparse<T> : Storage<T> // , IDictionary<int, T>, IDictionary
        // where T : IParentReferenceTo<Storage<T>>
    {
        // keeps the keys sorted, which is important for us since we're
        // 1) (probably) iterating in order a lot
        // 2) need to compute the value of the largest key pretty often
        
        // private ConcurrentObservableSortedDictionary<int, T> items;
        // private SourceCache<T, int> items = new(x => x.ParentIndex);
        
        public override int Count => count;
        
        // private SortedDictionary<int, T> items;
        private ObservableCollection<KeyValuePair<int, T>> items;
        
        private ObservableCollection<KeyValuePair<int, T>> Items
        {
            get
            {
                if (items != null)
                    return items;
                
                items = new ObservableCollection<KeyValuePair<int, T>>();
                // items.CollectionChanged += BytesOnCollectionChanged;

                return items;
            }
            set => items = value;
        }
        //
        // private void BytesOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        // {
        //     static List<T> Convert([CanBeNull] IEnumerable items)
        //     {
        //         return (items as IList<KeyValuePair<int, T>>)?
        //             .Select(item => item.Value)
        //             .ToList();
        //     }
        //
        //     var newItems = Convert(e.NewItems);
        //     var oldItems = Convert(e.OldItems);
        //
        //     NotifyCollectionChangedEventArgs e1 = null;
        //     switch (e.Action)
        //     {
        //         case NotifyCollectionChangedAction.Add:
        //             e1 = new NotifyCollectionChangedEventArgs(e.Action, newItems, e.NewStartingIndex);
        //             break;
        //         case NotifyCollectionChangedAction.Remove:
        //             e1 = new NotifyCollectionChangedEventArgs(e.Action, newItems, e.NewStartingIndex);
        //             break;
        //         case NotifyCollectionChangedAction.Replace:
        //             break;
        //         case NotifyCollectionChangedAction.Move:
        //             break;
        //         case NotifyCollectionChangedAction.Reset:
        //             break;
        //         default:
        //             throw new ArgumentOutOfRangeException();
        //     }
        //
        //     var newNotification = new NotifyCollectionChangedEventArgs(e.Action);
        //     
        //     newNotification.
        //     
        //         e.Action, newItems, oldItems, 
        //         e.NewStartingIndex, e.OldStartingIndex
        //         );
        //
        //     OnCollectionChanged(newNotification);
        // }

        [XmlIgnore] public int ActualCount => Items.Count;
        
        // we need to maintain this. it's not the # of items we're actually storing,
        // it's the max size of the sparse container.this won't change even as we add/remove items.
        private int count;

        [UsedImplicitly] public StorageSparse() : this(0) { }

        public StorageSparse(IReadOnlyCollection<T> inData) : base(inData) { }

        // WARNING! parameterized constructor for ExtendedXmlSerializer.
        // number and naming of arguments here must match public get-only properties.
        // if they don't, things will go haywire. always run the unit tests when making changes
        // to any public properties/etc.
        // for more info, see .EnableParameterizedContent() from ExtendedXmlSerializer, see
        // // https://github.com/ExtendedXmlSerializer/home/wiki/Features#immutable-classes-and-content for the rules.
        [UsedImplicitly]
        public StorageSparse(int count) : base(count) { }

        private int GetLargestKey()
        {
            if (Items == null || Items.Count == 0)
                return -1;

            return Items
                .Select(item => item.Key)
                .Max();
        }

        // public bool ContainsKey(int key) => items.ContainsKey(key);
        // public bool TryGetValue(int key, out T value) => items.TryGetValue(key, out value);
        public override int IndexOf(T item)
        {
            for (var i = 0; i < Items.Count; ++i)
            {
                if (ReferenceEquals(item, Items[i].Value))
                    return i;
            }

            return -1;
        }
        
        public int IndexOfKey(int key)
        {
            for (var i = 0; i < Items.Count; ++i)
            {
                if (Items[i].Key == key)
                    return i;
            }

            return -1;
        }
        
        public override void Insert(int index, T item) => SetValue(index, item);
        public override void RemoveAt(int index)
        {
            _RemoveKey(index);
        }

        public override T this[int index]
        {
            get => GetValue(index);
            set => SetValue(index, value);
        }

        public object this[object key]
        {
            get => GetValue((int)key);
            set => SetValue((int)key, (T)value);
        }

        // public ICollection<int> Keys => items.Keys;
        // // ICollection IDictionary.Values => ((IDictionary) items).Values;
        // //
        // // ICollection IDictionary.Keys => ((IDictionary) items).Keys;
        //
        // public ICollection<T> Values => items.Values; 

        public override void Clear()
        {
            // OnPreClear();
            Items.Clear();
        }

        // public bool Contains(object key)
        // {
        //     return ((IDictionary) items).Contains(key);
        // }

        // IDictionaryEnumerator IDictionary.GetEnumerator()
        // {
        //     return (IDictionaryEnumerator) items.GetEnumerator();
        // }

        // public bool IsFixedSize => false;

        // public bool Contains(KeyValuePair<int, T> item) => 
        //     items.Contains(item);
        //
        // public void CopyTo(KeyValuePair<int, T>[] array, int arrayIndex) => 
        //     items.CopyTo(array, arrayIndex);

        public override bool Contains(T item) =>
            item != null &&
            Items.Any(x => Equals(x.Value, item));
        
                //.Select(x => x.Key)
                // .Contains(item.ParentIndex);
        // Keys.Contains(item.ParentIndex);

        public override void CopyTo(T[] array, int arrayIndex)
        {
            if (array.Length < Count)
                throw new ArgumentException(
                    "Destination array is not long enough to copy all the items in "+
                    "the collection. Check array index and length.");
            
            var x = CreateGapFillingEnumerator();
            while (x.MoveNext())
            {
                array[x.Position] = (T) x.Current;
            }
        }
        
        // TODO: write tests for these Remove()
        // public bool Remove(KeyValuePair<int, T> kvp) => _RemoveKvp(kvp);
        public override bool Remove(T val) => _RemoveValue(val);
        // public void Remove(object key) => _RemoveKey((int)key);
        // public bool Remove(int key) => _RemoveKey(key);
        
        // private bool _RemoveKvp(KeyValuePair<int, T> kvp)
        // {
        //     var (key, value) = kvp;
        //     
        //     Debug.Assert(value.Parent != null);
        //     Debug.Assert(key == value.ParentIndex);
        //     
        //     return _RemoveKey(key);
        // }
        
        private bool _RemoveKey(int key)
        {
            // we have to get the item so that we can adjust its parent data
            if (Items == null)// || !items.TryGetValue(key, out var item)) 
                return false;

            var item = GetValue(key);

            // ok to be null. if we're not, verify parent data
            if (item != null)
            {
                // Debug.Assert(item.ParentIndex == key);
                // Debug.Assert(ValidIndex(item.ParentIndex));
                // Debug.Assert(item.Parent != null);
            }

            // attempt to remove via item reference (works if item is non-null and in the dict)
            if (_RemoveValue(item))
                return true;
            
            // otherwise, remove via key. works OK if item is null
            return RemoveKey(key);
        }

        private bool RemoveKey(int key)
        {
            for (var i = 0; i < Items.Count;)
            {
                if (Items[i].Key != key)
                {
                    ++i;
                    continue;
                }

                Items.RemoveAt(i);
                return true;
            }

            return false;
        }

        private bool _RemoveValue(T item)
        {
            if (item == null || Items == null)
                return false;

            // Debug.Assert(item.Parent != null);
            // Debug.Assert(ValidIndex(item.ParentIndex));
            
            #if !DONT_CHECK_KEYS
            {
                // this isn't necessary, just an extra safety check. it could slow things down, disable if it matters.
                var (key, value) = Items.FirstOrDefault(x => ReferenceEquals(x.Value, item));
                Debug.Assert(value != null);
                // Debug.Assert(key == item.ParentIndex);
            }
            #endif

            if (!RemoveKey(item.ParentIndex))
                return false;

            OnRemoved(item);
            return true;
        }

        public override void CopyTo(Array array, int index) => 
            CopyTo((T[])array, index);

        private void SetValue(int index, T value)
        {
            ValidateIndex(index);
            // SetParentInfoFor(value, index);
            
            var updatedKvp = new KeyValuePair<int, T>(index, value);

            // this is NOT an index into the array, it's really one of our keys.
            var existingKvp = TryGetValueKvp(index);

            if (existingKvp != null)
            {
                var (existingKey, existingValue) = existingKvp.Value;
                var kvpIndex = IndexOfKey(existingKey);
                Items[kvpIndex] = updatedKvp;
                OnRemoved(existingValue);
            }
            else
            {
                Items.Add(updatedKvp);
            }
        }

        // NOTE: "valid index" means is it in range of [0....Count-1]
        // it does NOT mean there's anything stored in that entry.  access to a valid index
        // may still return a null ByteEntry.
        private bool ValidIndex(int index) => index >= 0 && index < Count;

        private void ValidateIndex(int index)
        {
            if (!ValidIndex(index))
                throw new ArgumentOutOfRangeException($"Index {index} out of range in SparseByteStorage");   
        }

        private T GetValue(int index)
        {
            ValidateIndex(index);
            var kvp = TryGetValueKvp(index);
            return kvp.HasValue ? kvp.Value.Value : default;
        }

        private KeyValuePair<int, T>? TryGetValueKvp(int keyToFind)
        {
            foreach (var candidateItem in Items)
            {
                if (candidateItem.Key == keyToFind)
                    return candidateItem;
            }

            return null;
        }

        protected override void InitEmptyContainer(int emptyCreateSize)
        {
            // items = new ConcurrentObservableSortedDictionary<int, T>();
            // items = new SortedDictionary<int, T>();
            Items = new ObservableCollection<KeyValuePair<int, T>>();
            count = emptyCreateSize;
        }
        
        // public void Add(int key, T value)
        // {
        //     this[key] = value;
        // }
        //
        // public void Add(KeyValuePair<int, T> item)
        // {
        //     var (key, value) = item;
        //     this[key] = value;
        // }
        //
        // public void Add(object key, object value)
        // {
        //     this[key] = value;
        // }

        protected override void FillEmptyContainerWithBytesFrom(IReadOnlyCollection<T> inBytes)
        {
            Debug.Assert(inBytes != null);
            if (inBytes.Count > count)
                throw new InvalidDataException("Asked to add a list bigger than our current capacity");
            
            Debug.Assert(Items?.Count == 0);
            
            foreach (var b in inBytes)
            {
                Add(b);
                
                // each byte added will tick up the count, when in reality we're filling in an existing container.
                // we correct for that here.
                count--;
            }
        }

        protected override void FillEmptyContainerWithBlankBytes(int numEntries)
        {
            // for sparse version, this is mostly a NOP.
            // we don't need to do anything here since the dictionary should have
            // already been created.  in our implementation there's no such thing as "blank"
            // bytes, we'll just return null if that address isn't in our dictionary.

            count = numEntries;
        }

        public override void Add(T val)
        {
            // going to be a little weird. this would normally be "append" however it's
            // arbitrary where to do that with a dictionary. we wil interpret this as taking the highest
            // index (key i.e. SNES or ROM offset) and adding one to that.

            var indexThisWillBeAddedTo = ComputeNewIndexForAdd();

            // can happen during serialization, gracefully handle
            if (val != null)
            {
                // SetParentInfoFor(val, indexThisWillBeAddedTo);
                Items.Add(new KeyValuePair<int, T>(indexThisWillBeAddedTo, val));
            }
            
            count++;
        }

        private int ComputeNewIndexForAdd()
        {
            // find the largest key already set, and add one to it. use that as the new key.
            var largestKey = GetLargestKey();
            var indexThisWillBeAddedTo = largestKey + 1;

            ValidateIndex(indexThisWillBeAddedTo);

            return indexThisWillBeAddedTo;
        }

        // for our normal enumerator facing client code, use our special enumerator
        // which will return sequential items but fill in the aps with Null. this makes this collection
        // iterate like it's a list.
        //
        // this is not the most efficient thing but makes the client code easier
        // to write. if performance becomes an issue, use GetTrueEnumerator() or GetNativeEnumerator()
        // which will just return the sections that have been populated.
        //
        // *** For performance, use GetNativeEnumerator() instead where possible. *** 
        public override IEnumerator<T> GetGaplessEnumerator()
        {
            return CreateGapFillingEnumerator();
        }

        private GapFillingEnumerator<T> CreateGapFillingEnumerator()
        {
            return new(this);
        }

        // return only elements that actually exist (no gaps, no null items will be returned).
        // *** USE THIS WHENEVER POSSIBLE instead of GetGaplessEnumerator() *** 
        public override IEnumerator<T> GetNativeEnumerator()
        {
            return Items.Select(pair => pair.Value).GetEnumerator();
        }

        // protected override void UpdateAllParentInfo(bool shouldUnsetAll = false)
        // {
        //     Items.ForEach(pair => this.UpdateParentInfoFor(pair.Value, shouldUnsetAll, pair.Key));
        // }

        public override IDisposable Subscribe(IObserver<T> observer)
        {
            // var disposable = mySource
            //     .Connect() // make the source an observable change set
            //     // .Sort(SortExpressionComparer<T>.Ascending(t => t.DateTime))
            //     // .ObserveOn(RxApp.MainThreadScheduler) 
            //     // Make sure this line^^ is only right before the Bind()
            //     // This may be important to avoid threading issues if
            //     // 'mySource' is updated on a different thread.
            //     .Bind(out items)
            //     .Subscribe(); 

            var observable = Items
                .ToObservableChangeSet()
                .Transform(x=>x.Value)
                .AsObservable().Subscribe();

            return observable;
            
            // return Observable.Select<KeyValuePair<int, T>, T>(items, Select);
            //
            // return items.Select<KeyValuePair<int, T>, T>(pair => pair.Value);
            
            // return items.Select(x=>x.)
            //
            // return items.Subscribe(observer);
        }

        // GARBAGE.
        // where I left off:
        // we need a way (and there may not be one) to get from  ObservableDictionary (WHICH ISNT, it's just  
        // public class ObservableDicktionary : ConcurrentObservableSortedDictionary<int, T>, IObservable<KeyValuePair<int, T>>
        // {
        //     public IDisposable Subscribe(IObserver<KeyValuePair<int, T>> observer)
        //     {
        //         var cache = new SourceCache<T, int>(t => t.ParentIndex);
        //
        //         return cache
        //             .Connect()
        //             .ToO
        //             .Subscribe();
        //     }
        // } 
        
        // public override ReadOnlyObservableCollection<T> ToObservable()
        // {
        //     // var x = items.ToObservableChangeSet(t=>t.);
        //
        //     // 1. THING WE ARE OBSERVING: we have KVP<int, T>
        //     // 2. 
        //     
        //     //   
        //     //
        //     // var observable = new ReadOnlyObservableCollection<KeyValuePair<int, T>(items);
        //     //
        //     // //  public static IObservable<IChangeSet<T>> ToObservableChangeSet<T>(this ObservableCollection<T> source)
        //     // var z = items.ToObservableChangeSet
        //     //
        //     // items.ToObservableChangeSet();
        //     //
        //     // var x = items.ToObservableChangeSet(t => t.Key).AsObservableCache();
        //
        //     // return new ReadOnlyObservableCollection<T>(items.Select(x=>x.Value));
        // }

        // note: indices are going to be ordered, BUT there can be gaps.
        // caller should be prepared to handle this. 
        public IEnumerator<KeyValuePair<int, T>> GetRealEnumerator()
        {
            return Items.GetEnumerator();
        }

        // public new IEnumerator<KeyValuePair<int, T>> GetEnumerator()
        // {
        //     return items.GetEnumerator();
        // }

        private bool Equals(StorageSparse<T> other)
        {
            if (count != other.count || Items.Count != other.Items.Count)
                return false;

            return Items.SequenceEqual(other.Items);
            
            // foreach(var (key, value) in other.items)
            // {
            //     
            //     //if(!items.TryGetValue(key, out var cmpValue) || !value.Equals(cmpValue))
            //     //    return false;
            // }

            return true;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((StorageSparse<T>) obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Items.GetHashCode() * 397) ^ count;
            }
        }

        public static bool operator ==(StorageSparse<T> left, StorageSparse<T> right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(StorageSparse<T> left, StorageSparse<T> right)
        {
            return !Equals(left, right);
        }
    }
}