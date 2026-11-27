using System;
using System.Collections.Generic;

namespace Frigga
{
    /// <summary>
    /// Represents either a single item or a collection of items of type <typeparamref name="T"/>.
    /// Useful for cases where most usages involve a single item, avoiding unnecessary allocations for a list.
    /// </summary>
    /// <typeparam name="T">The type of item(s) stored.</typeparam>
    public struct OneOrMany<T>
    {
        /// <summary>
        /// Stores the single item when only one is present.
        /// </summary>
        private T _singleItem;
        
        /// <summary>
        /// Stores the list of items when multiple items are present.
        /// </summary>
        private List<T> _items;

        /// <summary>
        /// Indicates whether the structure has been initialized with either a single item
        /// or a collection of items.
        /// </summary>
        private bool _isInitialized;

        /// <summary>
        /// Initializes the struct with a single item.
        /// </summary>
        /// <param name="singleItem">The single item to store.</param>
        public OneOrMany(T singleItem)
        {
            _singleItem = singleItem;
            _items = null;
            _isInitialized = true;
        }
        
        /// <summary>
        /// Initializes the struct with a list of items.
        /// </summary>
        /// <param name="items">A non-null, non-empty list of items.</param>
        /// <exception cref="ArgumentException">Thrown if items is null or empty.</exception>
        public OneOrMany(List<T> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("Items cannot be null or empty.", nameof(items));
            }
            _singleItem = default;
            _items = items;
            _isInitialized = true;
        }

        /// <summary>
        /// Returns an enumerator that iterates through the items.
        /// </summary>
        public Enumerator GetEnumerator()
        {
            return new Enumerator(this);
        }

        /// <summary>
        /// Gets the item at the specified index.
        /// </summary>
        /// <param name="index">The zero-based index of the item to get.</param>
        /// <returns>The item at the specified index.</returns>
        /// <exception cref="IndexOutOfRangeException">Thrown if index is out of range.</exception>
        public T this[int index]
        {
            get
            {
                if (!_isInitialized)
                    throw new InvalidOperationException("OneOrMany is not initialized.");
                if (_items != null)
                {
                    return _items[index];
                }
                if (index == 0)
                {
                    return _singleItem;
                }
                throw new IndexOutOfRangeException();
            }
            set
            {
                if (!_isInitialized)
                    throw new InvalidOperationException("OneOrMany is not initialized.");
                if (_items != null)
                {
                    _items[index] = value;
                    return;
                }
                if (index == 0)
                {
                    _singleItem = value;
                    return;
                }
                throw new IndexOutOfRangeException();
            }
        }

        /// <summary>
        /// Gets the number of items represented, either 1 or the count of the item list.
        /// </summary>
        public int Count
        {
            get
            {
                if (!_isInitialized)
                {
                    return 0;
                }
                if (_items != null)
                {
                    return _items.Count;
                }
                return 1;
            }
        }

        /// <summary>
        /// Returns the underlying list of items, if available.
        /// </summary>
        public List<T> AsList()
        {
            return _items;
        }

        /// <summary>
        /// Creates a new list containing all items, regardless of whether the struct was initialized with a single item or a list of items.
        /// </summary>
        public List<T> ToList()
        {
            if (!_isInitialized)
            {
                return new List<T>();
            }
            if (_items != null)
            {
                return new List<T>(_items);
            }
            return new List<T> { _singleItem };
        }

        /// <summary>
        /// Adds an item to the collection. 
        /// If the struct was initialized with a single item, it will now represent two items.
        /// </summary>
        /// <param name="value">The item to add.</param>
        public void Add(T value)
        {
            if (!_isInitialized)
            {
                _singleItem = value;
                _items = null;
                _isInitialized = true;
                return;
            }
            if (_items != null)
            {
                _items.Add(value);
            }
            else
            {
                _items = new List<T> { _singleItem, value };
                _singleItem = default;
            }
        }
        
        /// <summary>
        /// Enumerates the items in the OneOrMany struct.
        /// </summary>
        public struct Enumerator
        {
            private readonly OneOrMany<T> _parent;
            private int _index;

            /// <summary>
            /// Initializes the enumerator.
            /// </summary>
            /// <param name="parent">The OneOrMany struct being enumerated.</param>
            public Enumerator(OneOrMany<T> parent)
            {
                _parent = parent;
                _index = -1;
            }

            /// <summary>
            /// Gets the current item in the enumeration.
            /// </summary>
            public T Current
            {
                get
                {
                    if (!_parent._isInitialized)
                        throw new InvalidOperationException("OneOrMany is not initialized.");
                    if (_parent._items != null)
                        return _parent._items[_index];
                    return _parent._singleItem;
                }
            }

            /// <summary>
            /// Advances the enumerator to the next item.
            /// </summary>
            /// <returns>True if the enumerator was successfully advanced to the next item; false if the enumerator has passed the end of the collection.</returns>
            public bool MoveNext()
            {
                if (!_parent._isInitialized)
                    return false;
                if (_parent._items != null)
                {
                    _index++;
                    return _index < _parent._items.Count;
                }
                if (_index == -1)
                {
                    _index = 0;
                    return true;
                }
                return false;
            }
        }
    }
}