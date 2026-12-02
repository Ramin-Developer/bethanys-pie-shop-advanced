using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace BethanysPieShop.UnitTests;

internal sealed class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    private readonly IEnumerable<T> _values;

    public TestAsyncEnumerable(IEnumerable<T> values)
        : base(values)
    {
        _values = values;
    }

    IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(_values);

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        new TestAsyncEnumerator<T>(_values.GetEnumerator(), cancellationToken);
}

internal sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner, CancellationToken cancellationToken)
    : IAsyncEnumerator<T>
{
    public T Current => inner.Current;

    public ValueTask DisposeAsync()
    {
        inner.Dispose();
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> MoveNextAsync()
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(inner.MoveNext());
    }
}

internal sealed class TestAsyncQueryProvider<T>(IEnumerable<T> values) : IAsyncQueryProvider
{
    private readonly IQueryable<T> _queryable = values.AsQueryable();

    public IQueryable CreateQuery(Expression expression) =>
        new TestAsyncEnumerable<T>(_queryable.Provider.CreateQuery<T>(expression));

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
        new TestAsyncEnumerable<TElement>(_queryable.Provider.CreateQuery<TElement>(expression));

    public object? Execute(Expression expression) => _queryable.Provider.Execute(expression);

    public TResult Execute<TResult>(Expression expression) => _queryable.Provider.Execute<TResult>(expression);

    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (expression is MethodCallExpression { Method.Name: "Any", Arguments.Count: 2 } call)
        {
            var predicateExpression = call.Arguments[1];
            if (predicateExpression is UnaryExpression { NodeType: ExpressionType.Quote, Operand: LambdaExpression lambda })
            {
                var compiledPredicate = lambda.Compile();
                var matches = values.Any(item => (bool)compiledPredicate.DynamicInvoke(item)!);

                if (typeof(TResult) == typeof(Task<bool>))
                    return (TResult)(object)Task.FromResult(matches);

                if (typeof(TResult) == typeof(bool))
                    return (TResult)(object)matches;

                throw new InvalidOperationException($"Unsupported async Any result type: {typeof(TResult)}");
            }
        }

        return _queryable.Provider.Execute<TResult>(expression);
    }
}
