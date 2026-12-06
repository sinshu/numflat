using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NumFlat
{
    /// <summary>
    /// Represents a pair of index and value.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the value.
    /// </typeparam>
    public struct IndexValuePair<T>
    {
        private int index;
        private T value;

        internal IndexValuePair(int index, T value)
        {
            this.index = index;
            this.value = value;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return "(" + index + ", " + value + ")";
        }

        /// <summary>
        /// Gets the index.
        /// </summary>
        public int Index => index;

        /// <summary>
        /// Gets the value.
        /// </summary>
        public T Value => value;
    }
}
