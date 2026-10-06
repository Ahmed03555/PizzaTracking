using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Common
{
    public class Result
    {
        protected Result(bool isSuccess, IReadOnlyList<Error> errors)
        {
            if(isSuccess && errors.Count> 0)
            {
                throw new InvalidOperationException("A successful result cannot have errors.");
            }
            if(!isSuccess && errors.Count == 0)
                throw new InvalidOperationException("A failed result must have at least one error.");

            IsSuccess = isSuccess;
            Errors = errors;
        }
        public bool IsSuccess { get; }
        public bool IsFailure => !IsSuccess;
        public IReadOnlyList<Error> Errors { get; }
        public Error? Error => Errors.Count > 0 ? Errors[0] : null;

        public static Result Success() => new Result(true, Array.Empty<Error>());
        public static Result Failuer(Error error) => new Result(false, new List<Error> { error });
        public static Result Failuer(IReadOnlyList<Error> errors) => new Result(false, errors);
    }
    public class Result<T> : Result
    {
        private readonly T? _value;

        private Result(T? value,bool isSuccess, IReadOnlyList<Error> errors)
            : base(isSuccess, errors)
        {
            _value = value;
        }

        public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Cannot access the value of a failed result.");

        public static Result<T> Success(T value) => new Result<T>(value, true, Array.Empty<Error>());
        public static Result<T> Failure(Error error) => new Result<T>(default, false, new List<Error> { error });
        public static Result<T> Failure(IReadOnlyList<Error> errors) => new Result<T>(default, false, errors);  
    }
}
