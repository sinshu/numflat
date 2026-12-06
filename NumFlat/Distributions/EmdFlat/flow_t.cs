using System;

namespace EmdFlat
{
    /// <summary>
    /// Represents a unit of optimal flow between two features in the Earth Mover's Distance computation.
    /// </summary>
    public struct flow_t
    {
        /// <summary>
        /// The index of the feature in the first signature.
        /// </summary>
        public int from;

        /// <summary>
        /// The index of the feature in the second signature.
        /// </summary>
        public int to;

        /// <summary>
        /// The amount of flow from <see cref="from"/> to <see cref="to"/>.
        /// </summary>
        public double amount;
    }
}
