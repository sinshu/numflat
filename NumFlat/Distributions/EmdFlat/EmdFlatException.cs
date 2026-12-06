using System;
using System.Runtime.Serialization;

namespace EmdFlat
{
    /// <summary>
    /// The exception that is thrown when an error occurs in EmdFlat.
    /// </summary>
    public class EmdFlatException : Exception, ISerializable
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EmdFlatException"/> class.
        /// </summary>
        public EmdFlatException() : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmdFlatException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">
        /// The message that describes the error.
        /// </param>
        public EmdFlatException(string message) : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmdFlatException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">
        /// The error message that explains the reason for the exception.
        /// </param>
        /// <param name="inner">
        /// The exception that is the cause of the current exception, or <see langword="null"/> if no inner exception is specified.
        /// </param>
        public EmdFlatException(string message, Exception inner) : base(message, inner)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmdFlatException"/> class with serialized data.
        /// </summary>
        /// <param name="info">
        /// The <see cref="SerializationInfo"/> that holds the serialized object data about the exception being thrown.
        /// </param>
        /// <param name="context">
        /// The <see cref="StreamingContext"/> that contains contextual information about the source or destination.
        /// </param>
        protected EmdFlatException(SerializationInfo info, StreamingContext context)
        {
        }
    }
}
