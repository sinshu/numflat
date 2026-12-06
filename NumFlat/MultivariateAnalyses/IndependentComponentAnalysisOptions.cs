using System;

namespace NumFlat.MultivariateAnalyses
{
    /// <summary>
    /// Specifies options for independent component analysis fitting.
    /// </summary>
    public sealed class IndependentComponentAnalysisOptions
    {
        private int maxIterations;
        private double tolerance;

        /// <summary>
        /// Initializes a new instance of the <see cref="IndependentComponentAnalysisOptions"/> class with default parameters.
        /// </summary>
        public IndependentComponentAnalysisOptions()
        {
            maxIterations = 200;
            tolerance = 1.0E-4;
        }

        /// <summary>
        /// Gets or sets the maximum number of iterations to perform.
        /// </summary>
        public int MaxIterations
        {
            get => maxIterations;

            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), $"The maximum number of iterations must be greater than zero, but was '{value}'.");
                }

                maxIterations = value;
            }
        }

        /// <summary>
        /// Gets or sets the convergence tolerance.
        /// </summary>
        public double Tolerance
        {
            get => tolerance;

            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), $"The tolerance value must be greater than zero, but was '{value}'.");
                }

                tolerance = value;
            }
        }
    }
}
