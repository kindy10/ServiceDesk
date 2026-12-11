namespace ServiceDesk.Core.Common
{

    /// <summary>
    /// Lightweight result wrapper returned by service methods so controllers
    /// can handle validation failures and concurrency conflicts without throwing exceptions.
    /// </summary>
    public class ServiceResult
    {
        public bool Succeeded { get; protected init; }
        public string? ErrorMessage { get; protected init; }
        public bool IsConcurrencyConflict { get; protected init; }

        public static ServiceResult Ok() => new() { Succeeded = true };

        public static ServiceResult Fail(string errorMessage) =>
            new() { Succeeded = false, ErrorMessage = errorMessage };

        public static ServiceResult ConcurrencyConflict(string? message = null) =>
            new()
            {
                Succeeded = false,
                IsConcurrencyConflict = true,
                ErrorMessage = message ?? "This ticket was modified by another user. Please reload the page and try again."
            };
    }

    /// <summary>
    /// Generic version of ServiceResult that also carries a return value on success.
    /// </summary>
    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; private init; }

        public static ServiceResult<T> Ok(T data) =>
            new() { Succeeded = true, Data = data };

        public new static ServiceResult<T> Fail(string errorMessage) =>
            new() { Succeeded = false, ErrorMessage = errorMessage };

        public new static ServiceResult<T> ConcurrencyConflict(string? message = null) =>
            new()
            {
                Succeeded = false,
                IsConcurrencyConflict = true,
                ErrorMessage = message ?? "This ticket was modified by another user. Please reload the page and try again."
            };
    }
}