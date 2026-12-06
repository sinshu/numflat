using System;
using System.Runtime.Serialization;

namespace NumFlat
{
    /// <summary>
    /// The exception that is thrown when a matrix factorization fails.
    /// </summary>
    public class MatrixFactorizationException : NumFlatException, ISerializable
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixFactorizationException"/> class.
        /// </summary>
        public MatrixFactorizationException() : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixFactorizationException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">
        /// The message that describes the error.
        /// </param>
        public MatrixFactorizationException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixFactorizationException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">
        /// The error message that explains the reason for the exception.
        /// </param>
        /// <param name="inner">
        /// The exception that is the cause of the current exception, or <see langword="null"/> if no inner exception is specified.
        /// </param>
        public MatrixFactorizationException(string message, Exception inner) : base(message, inner)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixFactorizationException"/> class with serialized data.
        /// </summary>
        /// <param name="info">
        /// The <see cref="SerializationInfo"/> that holds the serialized object data about the exception being thrown.
        /// </param>
        /// <param name="context">
        /// The <see cref="StreamingContext"/> that contains contextual information about the source or destination.
        /// </param>
        protected MatrixFactorizationException(SerializationInfo info, StreamingContext context)
        {
        }
    }
}
