using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

namespace NumFlat
{
    public static partial class MathLinq
    {
        /// <summary>
        /// Computes the mean matrix from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="destination">
        /// The destination of the mean matrix.
        /// </param>
        public static void Mean(IEnumerable<Mat<Complex>> xs, in Mat<Complex> destination)
        {
            ThrowHelper.ThrowIfNull(xs, nameof(xs));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));

            destination.Clear();

            var count = 0;
            foreach (var x in xs)
            {
                if (x.RowCount != destination.RowCount || x.ColCount != destination.ColCount)
                {
                    throw new ArgumentException("All source matrices must have the same dimensions as the destination.", nameof(xs));
                }

                destination.AddInplace(x);
                count++;
            }

            if (count == 0)
            {
                throw new ArgumentException("The sequence must contain at least one matrix.", nameof(xs));
            }

            destination.DivInplace(count);
        }

        /// <summary>
        /// Computes the mean matrix from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <returns>
        /// The mean matrix.
        /// </returns>
        public static Mat<Complex> Mean(this IEnumerable<Mat<Complex>> xs)
        {
            ThrowHelper.ThrowIfNull(xs, nameof(xs));

            var destination = new Mat<Complex>();

            var count = 0;
            foreach (var x in xs)
            {
                if (destination.RowCount == 0)
                {
                    if (x.RowCount == 0 || x.ColCount == 0)
                    {
                        throw new ArgumentException("The sequence cannot contain empty matrices.", nameof(xs));
                    }

                    destination = new Mat<Complex>(x.RowCount, x.ColCount);
                }

                if (x.RowCount != destination.RowCount || x.ColCount != destination.ColCount)
                {
                    throw new ArgumentException("All matrices must have the same dimensions.", nameof(xs));
                }

                destination.AddInplace(x);
                count++;
            }

            if (count == 0)
            {
                throw new ArgumentException("The sequence must contain at least one matrix.", nameof(xs));
            }

            destination.DivInplace(count);

            return destination;
        }

        /// <summary>
        /// Computes the pointwise variance from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="mean">
        /// The pre-computed mean matrix of the source matrices.
        /// </param>
        /// <param name="destination">
        /// The destination of the pointwise variance.
        /// </param>
        /// <param name="ddof">
        /// The delta degrees of freedom.
        /// </param>
        public static void Variance(IEnumerable<Mat<Complex>> xs, in Mat<Complex> mean, in Mat<double> destination, int ddof)
        {
            ThrowHelper.ThrowIfNull(xs, nameof(xs));
            ThrowHelper.ThrowIfEmpty(mean, nameof(mean));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));

            if (destination.RowCount != mean.RowCount || destination.ColCount != mean.ColCount)
            {
                throw new ArgumentException($"The destination matrix must have dimensions '{mean.RowCount} x {mean.ColCount}', but it had '{destination.RowCount} x {destination.ColCount}'.", nameof(destination));
            }

            if (ddof < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ddof), $"The delta degrees of freedom must be greater than or equal to zero, but was '{ddof}'.");
            }

            destination.Clear();
            var count = 0;

            foreach (var x in xs)
            {
                if (x.RowCount != mean.RowCount || x.ColCount != mean.ColCount)
                {
                    throw new ArgumentException("All source matrices must have the same dimensions as the mean matrix.", nameof(xs));
                }

                AccumulateVariance(x, mean, destination);
                count++;
            }

            if (count - ddof <= 0)
            {
                throw new ArgumentException("The sequence does not contain enough source matrices.");
            }

            destination.DivInplace(count - ddof);
        }

        /// <summary>
        /// Computes the mean matrix and pointwise variance from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="ddof">
        /// The delta degrees of freedom.
        /// </param>
        /// <returns>
        /// The mean matrix and pointwise variance.
        /// </returns>
        public static (Mat<Complex> Mean, Mat<double> Variance) MeanAndVariance(this IEnumerable<Mat<Complex>> xs, int ddof = 1)
        {
            ThrowHelper.ThrowIfNull(xs, nameof(xs));

            if (ddof < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ddof), $"The delta degrees of freedom must be greater than or equal to zero, but was '{ddof}'.");
            }

            var mean = xs.Mean();
            var variance = new Mat<double>(mean.RowCount, mean.ColCount);
            Variance(xs, mean, variance, ddof);
            return (mean, variance);
        }

        /// <summary>
        /// Computes the mean matrix and pointwise standard deviation from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="ddof">
        /// The delta degrees of freedom.
        /// </param>
        /// <returns>
        /// The mean matrix and pointwise standard deviation.
        /// </returns>
        public static (Mat<Complex> Mean, Mat<double> StandardDeviation) MeanAndStandardDeviation(this IEnumerable<Mat<Complex>> xs, int ddof = 1)
        {
            ThrowHelper.ThrowIfNull(xs, nameof(xs));

            if (ddof < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ddof), $"The delta degrees of freedom must be greater than or equal to zero, but was '{ddof}'.");
            }

            var (mean, tmp) = xs.MeanAndVariance(ddof);
            Debug.Assert(tmp.Stride == tmp.RowCount);
            var span = tmp.Memory.Span;
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = Math.Sqrt(span[i]);
            }
            return (mean, tmp);
        }

        /// <summary>
        /// Computes the pointwise variance from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="ddof">
        /// The delta degrees of freedom.
        /// </param>
        /// <returns>
        /// The pointwise variance.
        /// </returns>
        public static Mat<double> Variance(this IEnumerable<Mat<Complex>> xs, int ddof = 1)
        {
            return MeanAndVariance(xs, ddof).Variance;
        }

        /// <summary>
        /// Computes the pointwise standard deviation from a sequence of matrices.
        /// </summary>
        /// <param name="xs">
        /// The source matrices.
        /// </param>
        /// <param name="ddof">
        /// The delta degrees of freedom.
        /// </param>
        /// <returns>
        /// The pointwise standard deviation.
        /// </returns>
        public static Mat<double> StandardDeviation(this IEnumerable<Mat<Complex>> xs, int ddof = 1)
        {
            return MeanAndStandardDeviation(xs, ddof).StandardDeviation;
        }

        private static void AccumulateVariance(in Mat<Complex> x, in Mat<Complex> mean, in Mat<double> destination)
        {
            var sx = x.Memory.Span;
            var sm = mean.Memory.Span;
            var sd = destination.Memory.Span;
            var ox = 0;
            var om = 0;
            var od = 0;
            while (od < sd.Length)
            {
                var px = ox;
                var pm = om;
                var pd = od;
                var end = od + destination.RowCount;
                while (pd < end)
                {
                    var delta = sx[px] - sm[pm];
                    sd[pd] += delta.MagnitudeSquared();
                    px++;
                    pm++;
                    pd++;
                }
                ox += x.Stride;
                om += mean.Stride;
                od += destination.Stride;
            }
        }
    }
}
