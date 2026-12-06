using System;
using System.Collections.Generic;
using System.Linq;

namespace NumFlat.MultivariateAnalyses
{
    /// <summary>
    /// Provides independent component analysis (ICA).
    /// </summary>
    public sealed class IndependentComponentAnalysis : IVectorToVectorInverseTransform<double>
    {
        private int sourceDimension;
        private int componentCount;
        private Vec<double> mean;
        private Mat<double> demixingMatrix;
        private Mat<double> mixingMatrix;

        /// <summary>
        /// Initializes a new instance of the <see cref="IndependentComponentAnalysis"/> class by performing independent component analysis (ICA).
        /// </summary>
        /// <param name="xs">
        /// The source vectors.
        /// </param>
        /// <param name="componentCount">
        /// The number of independent components to be extracted.
        /// </param>
        /// <param name="options">
        /// The independent component analysis options.
        /// </param>
        /// <param name="random">
        /// A random number generator for initialization.
        /// If <see langword="null"/>, <see cref="Random.Shared"/> is used.
        /// </param>
        /// <exception cref="FittingFailureException">
        /// Failed to fit the model.
        /// </exception>
        public IndependentComponentAnalysis(IReadOnlyList<Vec<double>> xs, int componentCount, IndependentComponentAnalysisOptions? options = null, Random? random = null)
        {
            //
            // This is based on the following parallel algorithm implementations.
            //
            // Accord.NET
            // https://github.com/accord-net/framework
            //
            // Independent Component Analysis (ICA) implementation from scratch in Python
            // https://github.com/akcarsten/Independent_Component_Analysis
            //
            // scikit-learn
            // https://github.com/scikit-learn/scikit-learn
            //

            ThrowHelper.ThrowIfNull(xs, nameof(xs));

            // Do PCA for the whitening preprocess.
            var pca = xs.Pca();

            if (!(1 <= componentCount && componentCount <= pca.SourceDimension))
            {
                throw new ArgumentOutOfRangeException(nameof(componentCount), $"The number of components must be in the range from one through '{pca.SourceDimension}', but was '{componentCount}'.");
            }

            if (options == null)
            {
                options = new IndependentComponentAnalysisOptions();
            }

            using var ux = new TemporalMatrix2<double>(componentCount, xs.Count);
            ref readonly var whiten = ref ux.Item1;
            ref readonly var transformed = ref ux.Item2;

            using var uw = new TemporalMatrix2<double>(componentCount, componentCount);
            ref readonly var w = ref uw.Item1;
            ref readonly var prev = ref uw.Item2;

            using var uwm = new TemporalMatrix<double>(componentCount, pca.SourceDimension);
            ref readonly var whiteningMatrix = ref uwm.Item;

            using var ug = new TemporalVector2<double>(xs.Count);
            ref readonly var gwxs = ref ug.Item1;
            ref readonly var gpwxs = ref ug.Item2;

            using var ue = new TemporalVector<double>(componentCount);
            ref readonly var e1 = ref ue.Item;

            using var utmp = new TemporalVector<double>(pca.SourceDimension);
            ref readonly var tmp = ref utmp.Item;

            var scale = pca.EigenValues[0..componentCount].Map(Math.Sqrt);

            // Do the whitening preprocess.
            foreach (var (x, a) in xs.Zip(whiten.Cols))
            {
                pca.Transform(x, a);
                a.PointwiseDivInplace(scale);
            }

            // Make an initial random W.
            GetInitialW(random != null ? random : Random.Shared, w);

            // Orthogonalize W.
            Orthogonalize(w);

            // Loop until convergence.
            for (var iter = 0; iter < options.MaxIterations; iter++)
            {
                // Save the old W to check convergence later.
                w.CopyTo(prev);

                // For each component.
                for (var c = 0; c < componentCount; c++)
                {
                    var wc = w.Rows[c];
                    var wxs = transformed.Rows[c];

                    // Compute wx = w * x.
                    Mat.Mul(whiten, wc, wxs, true);

                    // Compute g(wx) and g'(wx).
                    Vec.Map(wxs, G, gwxs);
                    Vec.Map(wxs, Gp, gpwxs);

                    // Compute E{ x * g(w * x) }.
                    MathLinq.Sum(whiten.Cols, gwxs, e1);
                    e1.DivInplace(xs.Count);

                    // Compute E{ g'(w * x) }.
                    var e2 = gpwxs.Average();

                    // Update W.
                    Vec.Mul(wc, e2, wc);
                    Vec.Sub(e1, wc, wc);
                }

                // Orthogonalize W.
                Orthogonalize(w);

                // Check the convergence.
                if (GetMaximumAbsoluteChange(w, prev) < options.Tolerance)
                {
                    break;
                }
            }

            // Make the demixing matrix.
            foreach (var (wmRow, evCol, s) in whiteningMatrix.Rows.Zip(pca.EigenVectors.Cols, scale))
            {
                Vec.Div(evCol, s, wmRow);
            }
            var demixingMatrix = w * whiteningMatrix;

            // In the scikit-learn implementation, there is a normalization that makes
            // the sum of squares of each dimension of the transformed xs equal to 1.
            // This replicates it.
            foreach (var (x, y) in xs.Zip(transformed.Cols))
            {
                Vec.Sub(x, pca.Mean, tmp);
                Mat.Mul(demixingMatrix, tmp, y, false);
            }
            foreach (var (dmRow, values) in demixingMatrix.Zip(transformed.Rows))
            {
                dmRow.DivInplace(values.Norm());
            }

            this.sourceDimension = pca.SourceDimension;
            this.mean = pca.Mean;
            this.componentCount = componentCount;
            this.demixingMatrix = demixingMatrix;
            this.mixingMatrix = demixingMatrix.PseudoInverse();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="IndependentComponentAnalysis"/> class from fitted parameters.
        /// </summary>
        /// <param name="mean">
        /// The mean vector of the source vectors.
        /// </param>
        /// <param name="demixingMatrix">
        /// The demixing matrix.
        /// </param>
        /// <param name="mixingMatrix">
        /// The mixing matrix.
        /// </param>
        /// <remarks>
        /// This constructor is intended primarily for deserializers that reconstruct a fitted model from persisted parameters.
        /// The given vector and matrices are stored directly, so they should not be mutated after construction.
        /// </remarks>
        public IndependentComponentAnalysis(in Vec<double> mean, in Mat<double> demixingMatrix, in Mat<double> mixingMatrix)
        {
            ThrowHelper.ThrowIfEmpty(mean, nameof(mean));
            ThrowHelper.ThrowIfEmpty(demixingMatrix, nameof(demixingMatrix));
            ThrowHelper.ThrowIfEmpty(mixingMatrix, nameof(mixingMatrix));

            if (demixingMatrix.ColCount != mean.Count)
            {
                throw new ArgumentException($"The column count of the demixing matrix must be '{mean.Count}', but was '{demixingMatrix.ColCount}'.", nameof(demixingMatrix));
            }

            if (mixingMatrix.RowCount != mean.Count || mixingMatrix.ColCount != demixingMatrix.RowCount)
            {
                throw new ArgumentException($"The mixing matrix must be '{mean.Count} x {demixingMatrix.RowCount}', but was '{mixingMatrix.RowCount} x {mixingMatrix.ColCount}'.", nameof(mixingMatrix));
            }

            this.sourceDimension = mean.Count;
            this.componentCount = demixingMatrix.RowCount;
            this.mean = mean;
            this.demixingMatrix = demixingMatrix;
            this.mixingMatrix = mixingMatrix;
        }

        /// <inheritdoc/>
        public void Transform(in Vec<double> source, in Vec<double> destination)
        {
            ThrowHelper.ThrowIfEmpty(source, nameof(source));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));
            VectorToVectorTransform.ThrowIfInvalidSize(this, source, destination, nameof(source), nameof(destination));

            using var utmp = new TemporalVector<double>(source.Count);
            ref readonly var tmp = ref utmp.Item;

            Vec.Sub(source, mean, tmp);
            Mat.Mul(demixingMatrix, tmp, destination, false);
        }

        /// <inheritdoc/>
        public void InverseTransform(in Vec<double> source, in Vec<double> destination)
        {
            ThrowHelper.ThrowIfEmpty(source, nameof(source));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));
            VectorToVectorInverseTransform.ThrowIfInvalidSize(this, source, destination, nameof(source), nameof(destination));

            Mat.Mul(mixingMatrix, source, destination, false);
            destination.AddInplace(mean);
        }

        private static void GetInitialW(Random random, in Mat<double> destination)
        {
            var span = destination.Memory.Span;
            for (var i = 0; i < span.Length; i++)
            {
                var sum = 0.0;
                for (var j = 0; j < 12; j++)
                {
                    sum += random.NextDouble();
                }
                span[i] = sum - 6;
            }
        }

        private static void Orthogonalize(in Mat<double> w)
        {
            using var us = new TemporalVector<double>(w.RowCount);
            ref readonly var s = ref us.Item;
            var fs = s.GetUnsafeFastIndexer();

            using var utmp = new TemporalMatrix3<double>(w.RowCount, w.ColCount);
            ref readonly var k = ref utmp.Item1;
            ref readonly var u = ref utmp.Item2;
            ref readonly var tmp = ref utmp.Item3;

            SingularValueDecompositionDouble.Decompose(w, s, u);
            for (var col = 0; col < u.ColCount; col++)
            {
                Vec.Div(u.Cols[col], fs[col], tmp.Cols[col]);
            }
            Mat.Mul(tmp, u, k, false, true);
            Mat.Mul(k, w, tmp, false, false);
            tmp.CopyTo(w);
        }

        private static double GetMaximumAbsoluteChange(in Mat<double> w1, in Mat<double> w2)
        {
            using var utmp = new TemporalMatrix<double>(w1.RowCount, w1.ColCount);
            ref readonly var tmp = ref utmp.Item;

            Mat.Mul(w1, w2, tmp, true, false);

            var max = 0.0;
            foreach (var value in tmp.EnumerateDiagonalElements())
            {
                max = Math.Max(Math.Abs(Math.Abs(value) - 1), max);
            }
            return max;
        }

        private double G(double value)
        {
            return Math.Tanh(value);
        }

        private double Gp(double value)
        {
            var tanh = Math.Tanh(value);
            return 1 - tanh * tanh;
        }

        /// <summary>
        /// Gets the mean vector of the source vectors.
        /// </summary>
        public ref readonly Vec<double> Mean => ref mean;

        /// <summary>
        /// Gets the demixing matrix.
        /// </summary>
        public ref readonly Mat<double> DemixingMatrix => ref demixingMatrix;

        /// <summary>
        /// Gets the mixing matrix.
        /// </summary>
        public ref readonly Mat<double> MixingMatrix => ref mixingMatrix;

        /// <inheritdoc/>
        public int SourceDimension => sourceDimension;

        /// <inheritdoc/>
        public int DestinationDimension => componentCount;
    }
}
