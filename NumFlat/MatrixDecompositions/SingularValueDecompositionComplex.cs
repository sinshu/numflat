using System;
using System.Numerics;
using MatFlat;

namespace NumFlat
{
    /// <summary>
    /// Provides the singular value decomposition (SVD).
    /// </summary>
    public sealed class SingularValueDecompositionComplex : MatrixDecompositionBase<Complex>
    {
        private readonly Vec<double> s;
        private readonly Mat<Complex> u;
        private readonly Mat<Complex> vt;

        /// <summary>
        /// Initializes a new instance of the <see cref="SingularValueDecompositionComplex"/> class by decomposing the specified matrix using SVD.
        /// </summary>
        /// <param name="a">
        /// The matrix to be decomposed.
        /// </param>
        /// <exception cref="MatrixFactorizationException">
        /// Failed to compute the SVD.
        /// </exception>
        public SingularValueDecompositionComplex(in Mat<Complex> a) : base(a)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));

            var s = new Vec<double>(Math.Min(a.RowCount, a.ColCount));
            var u = new Mat<Complex>(a.RowCount, a.RowCount);
            var vt = new Mat<Complex>(a.ColCount, a.ColCount);
            Decompose(a, s, u, vt);

            this.s = s;
            this.u = u;
            this.vt = vt;
        }

        /// <summary>
        /// Gets the singular values of the matrix.
        /// </summary>
        /// <param name="a">
        /// The source matrix.
        /// </param>
        /// <param name="s">
        /// The destination of the diagonal elements of the matrix S.
        /// </param>
        /// <exception cref="MatrixFactorizationException">
        /// Failed to compute the SVD.
        /// </exception>
        public static unsafe void GetSingularValues(in Mat<Complex> a, in Vec<double> s)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));
            ThrowHelper.ThrowIfEmpty(s, nameof(s));

            if (s.Count != Math.Min(a.RowCount, a.ColCount))
            {
                throw new ArgumentException($"The length of 's' must be 'min(a.RowCount, a.ColCount) = {Math.Min(a.RowCount, a.ColCount)}', but was '{s.Count}'.", nameof(s));
            }

            using var utmp = TemporalMatrix.CopyFrom(a);
            ref readonly var tmp = ref utmp.Item;

            using var ucs = s.EnsureContiguous(false);
            ref readonly var cs = ref ucs.Item;

            fixed (Complex* ptmp = tmp.Memory.Span)
            fixed (double* pcs = cs.Memory.Span)
            {
                Factorization.Svd(tmp.RowCount, tmp.ColCount, ptmp, tmp.Stride, pcs, null, 0, null, 0);
            }
        }

        /// <summary>
        /// Decomposes the matrix using SVD.
        /// </summary>
        /// <param name="a">
        /// The matrix to be decomposed.
        /// </param>
        /// <param name="s">
        /// The destination of the diagonal elements of the matrix S.
        /// </param>
        /// <param name="u">
        /// The destination of the matrix U.
        /// </param>
        /// <param name="vt">
        /// The destination of the matrix V^H (conjugate transpose of V).
        /// </param>
        /// <exception cref="MatrixFactorizationException">
        /// Failed to compute the SVD.
        /// </exception>
        public static unsafe void Decompose(in Mat<Complex> a, in Vec<double> s, in Mat<Complex> u, in Mat<Complex> vt)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));
            ThrowHelper.ThrowIfEmpty(s, nameof(s));
            ThrowHelper.ThrowIfEmpty(u, nameof(u));
            ThrowHelper.ThrowIfEmpty(vt, nameof(vt));

            if (s.Count != Math.Min(a.RowCount, a.ColCount))
            {
                throw new ArgumentException($"The length of 's' must be 'min(a.RowCount, a.ColCount) = {Math.Min(a.RowCount, a.ColCount)}', but was '{s.Count}'.", nameof(s));
            }

            if (u.RowCount != a.RowCount || u.ColCount != a.RowCount)
            {
                throw new ArgumentException($"The dimensions of 'u' must be '{a.RowCount} x {a.RowCount}', but were '{u.RowCount} x {u.ColCount}'.", nameof(u));
            }

            if (vt.RowCount != a.ColCount || vt.ColCount != a.ColCount)
            {
                throw new ArgumentException($"The dimensions of 'vt' must be '{a.ColCount} x {a.ColCount}', but were '{vt.RowCount} x {vt.ColCount}'.", nameof(vt));
            }

            using var utmp = TemporalMatrix.CopyFrom(a);
            ref readonly var tmp = ref utmp.Item;

            using var ucs = s.EnsureContiguous(false);
            ref readonly var cs = ref ucs.Item;

            fixed (Complex* ptmp = tmp.Memory.Span)
            fixed (double* pcs = cs.Memory.Span)
            fixed (Complex* pu = u.Memory.Span)
            fixed (Complex* pvt = vt.Memory.Span)
            {
                Factorization.Svd(tmp.RowCount, tmp.ColCount, ptmp, tmp.Stride, pcs, pu, u.Stride, pvt, vt.Stride);
            }
        }

        /// <summary>
        /// Decomposes the matrix using SVD.
        /// </summary>
        /// <param name="a">
        /// The matrix to be decomposed.
        /// </param>
        /// <param name="s">
        /// The destination of the diagonal elements of the matrix S.
        /// </param>
        /// <param name="u">
        /// The destination of the matrix U.
        /// </param>
        /// <exception cref="MatrixFactorizationException">
        /// Failed to compute the SVD.
        /// </exception>
        public static unsafe void Decompose(in Mat<Complex> a, in Vec<double> s, in Mat<Complex> u)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));
            ThrowHelper.ThrowIfEmpty(s, nameof(s));
            ThrowHelper.ThrowIfEmpty(u, nameof(u));

            if (s.Count != Math.Min(a.RowCount, a.ColCount))
            {
                throw new ArgumentException($"The length of 's' must be 'min(a.RowCount, a.ColCount) = {Math.Min(a.RowCount, a.ColCount)}', but was '{s.Count}'.", nameof(s));
            }

            if (u.RowCount != a.RowCount || u.ColCount != a.RowCount)
            {
                throw new ArgumentException($"The dimensions of 'u' must be '{a.RowCount} x {a.RowCount}', but were '{u.RowCount} x {u.ColCount}'.", nameof(u));
            }

            using var utmp = TemporalMatrix.CopyFrom(a);
            ref readonly var tmp = ref utmp.Item;

            using var ucs = s.EnsureContiguous(false);
            ref readonly var cs = ref ucs.Item;

            fixed (Complex* ptmp = tmp.Memory.Span)
            fixed (double* pcs = cs.Memory.Span)
            fixed (Complex* pu = u.Memory.Span)
            {
                Factorization.Svd(tmp.RowCount, tmp.ColCount, ptmp, tmp.Stride, pcs, pu, u.Stride, null, 0);
            }
        }

        /// <inheritdoc/>
        public unsafe override void Solve(in Vec<Complex> b, in Vec<Complex> destination)
        {
            ThrowHelper.ThrowIfEmpty(b, nameof(b));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));
            ThrowIfInvalidSize(b, destination);

            using var utmp = new TemporalVector<Complex>(vt.RowCount);
            ref readonly var tmp = ref utmp.Item;
            tmp.Clear();

            var ts = tmp.Subvector(0, s.Count);
            Mat.Mul(u.Submatrix(0, 0, u.RowCount, s.Count), b, ts, true, true);
            PointwiseDiv(ts, s, ts);
            Mat.Mul(vt, tmp, destination, true, true);
        }

        /// <summary>
        /// Computes the absolute determinant of the source matrix.
        /// </summary>
        /// <returns>
        /// The absolute determinant of the source matrix.
        /// </returns>
        public double Determinant()
        {
            if (u.RowCount != vt.ColCount)
            {
                throw new InvalidOperationException("This operation requires a square singular value decomposition.");
            }

            var determinant = 1.0;
            foreach (var value in s)
            {
                determinant *= value;
            }
            return determinant;
        }

        /// <summary>
        /// Computes the log absolute determinant of the source matrix.
        /// </summary>
        /// <returns>
        /// The log absolute determinant of the source matrix.
        /// </returns>
        public double LogDeterminant()
        {
            if (u.RowCount != vt.ColCount)
            {
                throw new InvalidOperationException("This operation requires a square singular value decomposition.");
            }

            var logDeterminant = 0.0;
            foreach (var value in s)
            {
                logDeterminant += Math.Log(value);
            }
            return logDeterminant;
        }

        private static void PointwiseDiv(in Vec<Complex> x, in Vec<double> y, in Vec<Complex> destination)
        {
            var sx = x.Memory.Span;
            var sy = y.Memory.Span;
            var sd = destination.Memory.Span;
            var px = 0;
            var py = 0;
            var pd = 0;
            while (pd < sd.Length)
            {
                sd[pd] = sx[px] / sy[py];
                px += x.Stride;
                py += y.Stride;
                pd += destination.Stride;
            }
        }

        /// <summary>
        /// Gets the rank of the matrix.
        /// </summary>
        /// <param name="tolerance">
        /// Singular values below this threshold will be treated as zero.
        /// </param>
        /// <returns>
        /// The rank of the matrix.
        /// </returns>
        public int Rank(double tolerance)
        {
            // If tolerance is NaN, set the tolerance by the Math.NET's method.
            if (double.IsNaN(tolerance))
            {
                tolerance = Special.Eps(s[0]) * Math.Max(u.RowCount, vt.ColCount);
            }

            var rank = 0;
            foreach (var value in s)
            {
                if (value > tolerance)
                {
                    rank++;
                }
            }

            return rank;
        }

        /// <summary>
        /// Gets the rank of the matrix.
        /// </summary>
        /// <returns>
        /// The rank of the matrix.
        /// </returns>
        public int Rank()
        {
            // Set NaN to tolerance to set the tolerance automatically.
            return Rank(double.NaN);
        }

        /// <summary>
        /// Gets the diagonal elements of the matrix S.
        /// </summary>
        public ref readonly Vec<double> S => ref s;

        /// <summary>
        /// Gets the matrix U.
        /// </summary>
        public ref readonly Mat<Complex> U => ref u;

        /// <summary>
        /// Gets the matrix V^H (conjugate transpose of V).
        /// </summary>
        public ref readonly Mat<Complex> VT => ref vt;
    }
}
