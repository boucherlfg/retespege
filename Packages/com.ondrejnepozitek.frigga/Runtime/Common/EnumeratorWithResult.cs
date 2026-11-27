using System;
using System.Collections;

namespace Frigga
{
    public class EnumeratorWithResult<T> : IEnumerator
    {
        private readonly IEnumerator _inner;
        private bool _hasResult;
        private T _result;

        public EnumeratorWithResult(IEnumerator e)
        {
            this._inner = e;
        }
        
        public T Result
        {
            get
            {
                if (!_hasResult)
                {
                    throw new Exception("Enumerator has not finished yet");
                }
                return _result;
            }
        }
        
        public bool TryGetResult(out T result)
        {
            if(_hasResult)
            {
                result = this._result;
                return true;
            }
            else
            {
                result = default;
                return false;
            }
        }

        public object Current => _inner.Current;

        public bool MoveNext()
        {
            var hasNext = _inner.MoveNext();
            if (hasNext && _inner.Current is T result)
            {
                _hasResult = true;
                this._result = result;
                return false;
            }
            if (!hasNext && !_hasResult)
            {
                throw new Exception($"Enumerator finished without yielding a value of type {typeof(T).Name}");
            }
            return hasNext;
        }

        public void Reset()
        {
            _inner.Reset();
            _hasResult = false;
        }
    }
}