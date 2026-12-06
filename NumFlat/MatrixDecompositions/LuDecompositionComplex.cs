using System;
using System.Numerics;
using MatFlat;

namespace NumFlat
{
    /// <summary>
    /// Provides the LU decomposition.
    /// </summary>
    public sealed class LuDecompositionComplex : MatrixDecompositionBase<Complex>
    {
        private readonly Mat<Complex> l;
        private readonly Mat<Complex> u;
        private readonly int[] permutation;
        private readonly int pivotSign;

        /// <summary>
        /// Initializes a new instance of the <see cref="LuDecompositionComplex"/> class by decomposing the specified matrix using LU decomposition.
        /// </summary>
        /// <param name="a">
        /// The matrix to be decomposed.
        /// </param>
        public LuDecompositionComplex(in Mat<Complex> a) : base(a)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));

            var min = Math.Min(a.RowCount, a.ColCount);

            var l = new Mat<Complex>(a.RowCount, min);
            var u = new Mat<Complex>(min, a.ColCount);
            var permutation = new int[a.RowCount];

            var pivotSign = Decompose(a, l, u, permutation);

            this.l = l;
            this.u = u;
            this.permutation = permutation;
            this.pivotSign = pivotSign;
        }

        /// <summary>
        /// Decomposes the matrix using LU decomposition.
        /// </summary>
        /// <param name="a">
        /// The matrix to be decomposed.
        /// </param>
        /// <param name="l">
        /// The destination of the matrix L.
        /// </param>
        /// <param name="u">
        /// The destination of the matrix U.
        /// </param>
        /// <param name="permutation">
        /// The destination of the permutation info.
        /// </param>
        /// <returns>
        /// The pivot sign.
        /// </returns>
        public unsafe static int Decompose(in Mat<Complex> a, in Mat<Complex> l, in Mat<Complex> u, Span<int> permutation)
        {
            ThrowHelper.ThrowIfEmpty(a, nameof(a));
            ThrowHelper.ThrowIfEmpty(l, nameof(l));
            ThrowHelper.ThrowIfEmpty(u, nameof(u));

            var min = Math.Min(a.RowCount, a.ColCount);

            if (l.RowCount != a.RowCount)
            {
                throw new ArgumentException($"The row count of 'l' must be '{a.RowCount}', but was '{l.RowCount}'.", nameof(l));
            }

            if (l.ColCount != min)
            {
                throw new ArgumentException($"The column count of 'l' must be 'min(a.RowCount, a.ColCount) = {min}', but was '{l.ColCount}'.", nameof(l));
            }

            if (u.RowCount != min)
            {
                throw new ArgumentException($"The row count of 'u' must be 'min(a.RowCount, a.ColCount) = {min}', but was '{u.RowCount}'.", nameof(u));
            }

            if (u.ColCount != a.ColCount)
            {
                throw new ArgumentException($"The column count of 'u' must be '{a.ColCount}', but was '{u.ColCount}'.", nameof(u));
            }

            if (permutation.Length != a.RowCount)
            {
                throw new ArgumentException($"The length of 'permutation' must be '{a.RowCount}', but was '{permutation.Length}'.", nameof(permutation));
            }

            using var utmp = TemporalMatrix.CopyFrom(a);
            ref readonly var tmp = ref utmp.Item;

            int pivotSign;
            fixed (Complex* ptmp = tmp.Memory.Span)
            fixed (int* pprm = permutation)
            {
                pivotSign = Factorization.Lu(tmp.RowCount, tmp.ColCount, ptmp, tmp.Stride, pprm);
            }

            ExtractL(tmp, l);
            ExtractU(tmp, u);

            return pivotSign;
        }

        /// <inheritdoc/>
        public unsafe override void Solve(in Vec<Complex> b, in Vec<Complex> destination)
        {
            ThrowHelper.ThrowIfEmpty(b, nameof(b));
            ThrowHelper.ThrowIfEmpty(destination, nameof(destination));
            ThrowIfInvalidSize(b, destination);

            if (l.RowCount != u.ColCount)
            {
                throw new InvalidOperationException("This operation requires a square LU decomposition.");
            }

            var fd = destination.GetUnsafeFastIndexer();
            var fb = b.GetUnsafeFastIndexer();
            for (var i = 0; i < destination.Count; i++)
            {
                fd[i] = fb[permutation[i]];
            }

            fixed (Complex* pl = l.Memory.Span)
            fixed (Complex* pu = u.Memory.Span)
            fixed (Complex* pd = destination.Memory.Span)
            {
                Blas.SolveTriangular(Uplo.Lower, Transpose.NoTrans, l.RowCount, pl, l.Stride, pd, destination.Stride);
                Blas.SolveTriangular(Uplo.Upper, Transpose.NoTrans, u.RowCount, pu, u.Stride, pd, destination.Stride);
            }
        }

        /// <summary>
        /// Gets the permutation matrix.
        /// </summary>
        /// <returns>
        /// The permutation matrix.
        /// </returns>
        /// <remarks>
        /// This method allocates a new matrix.
        /// </remarks>
        public Mat<Complex> GetPermutationMatrix()
        {
            var p = new Mat<Complex>(permutation.Length, permutation.Length);
            var fp = p.GetUnsafeFastIndexer();
            for (var i = 0; i < permutation.Length; i++)
            {
                fp[permutation[i], i] = 1;
            }

            return p;
        }

        /// <summary>
        /// Computes the determinant of the source matrix.
        /// </summary>
        /// <returns>
        /// The determinant of the source matrix.
        /// </returns>
        public Complex Determinant()
        {
            if (l.RowCount != u.ColCount)
            {
                throw new InvalidOperationException("This operation requires a square LU decomposition.");
            }

            var determinant = (Complex)pivotSign;
            foreach(var value in u.EnumerateDiagonalElements())
            {
                determinant *= value;
            }
            return determinant;
        }

        private static void ExtractL(in Mat<Complex> source, in Mat<Complex> l)
        {
            var min = Math.Min(source.RowCount, source.ColCount);

            var sCols = source.Cols;
            var lCols = l.Cols;

            for (var i = 0; i < min; i++)
            {
                var sCol = sCols[i];
                var lCol = lCols[i];

                var zeroLength = i + 1;
                var copyLength = l.RowCount - i - 1;

                if (zeroLength > 0)
                {
                    lCol.Subvector(0, zeroLength).Clear();
                }
                if (copyLength > 0)
                {
                    sCol.Subvector(zeroLength, copyLength).CopyTo(lCol.Subvector(zeroLength, copyLength));
                }

                lCol[i] = 1;
            }
        }

        private static void ExtractU(in Mat<Complex> source, in Mat<Complex> u)
        {
            var min = Math.Min(source.RowCount, source.ColCount);

            var sRows = source.Rows;
            var uRows = u.Rows;

            for (var i = 0; i < min; i++)
            {
                var sRow = sRows[i];
                var uRow = uRows[i];

                var zeroLength = i;
                var copyLength = u.ColCount - i;

                if (zeroLength > 0)
                {
                    uRow.Subvector(0, zeroLength).Clear();
                }
                if (copyLength > 0)
                {
                    sRow.Subvector(zeroLength, copyLength).CopyTo(uRow.Subvector(zeroLength, copyLength));
                }
            }
        }

        /// <summary>
        /// Gets the matrix L.
        /// </summary>
        public ref readonly Mat<Complex> L => ref l;

        /// <summary>
        /// Gets the matrix U.
        /// </summary>
        public ref readonly Mat<Complex> U => ref u;

        /// <summary>
        /// Gets the permutation of rows.
        /// </summary>
        public ReadOnlySpan<int> Permutation => permutation;
    }
}
