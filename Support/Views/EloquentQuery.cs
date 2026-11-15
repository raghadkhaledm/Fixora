using System.Linq.Expressions;

namespace Fixora.Support.Views;

public class EloquentQuery<T> where T : class
{
    private IQueryable<T> _query;

    public EloquentQuery(IQueryable<T> query)
    {
        _query = query;
    }

    private static Expression Constant(Type type, object? value)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        object? converted = value == null
            ? null
            : (target.IsEnum ? Enum.Parse(target, value.ToString()!) : Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture));

        return Expression.Constant(converted, type);
    }

    private EloquentQuery<T> Compare(string column, string op, object? value)
    {
        var p = Expression.Parameter(typeof(T), "e");
        var member = Expression.Property(p, column);
        var constant = Constant(member.Type, value);
        Expression body = op switch
        {
            "!=" or "<>" => Expression.NotEqual(member, constant),
            ">" => Expression.GreaterThan(member, constant),
            "<" => Expression.LessThan(member, constant),
            ">=" => Expression.GreaterThanOrEqual(member, constant),
            "<=" => Expression.LessThanOrEqual(member, constant),
            _ => Expression.Equal(member, constant),
        };
        _query = _query.Where(Expression.Lambda<Func<T, bool>>(body, p));

        return this;
    }

    public EloquentQuery<T> Where(string column, object? value)
    {
        return Compare(column, "=", value);
    }

    public EloquentQuery<T> Where(string column, string op, object? value)
    {
        return Compare(column, op, value);
    }

    public EloquentQuery<T> WhereIn(string column, object? values)
    {
        var items = Coll.From(values).ToList();
        var p = Expression.Parameter(typeof(T), "e");
        var member = Expression.Property(p, column);
        Expression? body = null;
        foreach (var item in items)
        {
            var eq = Expression.Equal(member, Constant(member.Type, item));
            body = body == null ? eq : Expression.OrElse(body, eq);
        }
        _query = _query.Where(Expression.Lambda<Func<T, bool>>(body ?? Expression.Constant(false), p));

        return this;
    }

    public EloquentQuery<T> WhereNotNull(string column)
    {
        var p = Expression.Parameter(typeof(T), "e");
        var member = Expression.Property(p, column);
        var body = Expression.NotEqual(member, Expression.Constant(null, member.Type));
        _query = _query.Where(Expression.Lambda<Func<T, bool>>(body, p));

        return this;
    }

    private EloquentQuery<T> Order(string column, bool desc)
    {
        var p = Expression.Parameter(typeof(T), "e");
        var member = Expression.Property(p, column);
        var lambda = Expression.Lambda(member, p);
        var method = desc ? "OrderByDescending" : "OrderBy";
        var call = Expression.Call(typeof(Queryable), method, new[] { typeof(T), member.Type }, _query.Expression, Expression.Quote(lambda));
        _query = _query.Provider.CreateQuery<T>(call);

        return this;
    }

    public EloquentQuery<T> OrderBy(string column) => Order(column, false);

    public EloquentQuery<T> OrderByDesc(string column) => Order(column, true);

    public EloquentQuery<T> Take(int n)
    {
        _query = _query.Take(n);

        return this;
    }

    public T? First() => _query.FirstOrDefault();

    public List<T> Get() => _query.ToList();

    public int Count() => _query.Count();

    public bool Exists() => _query.Any();

    public double Sum(string column)
    {
        var property = typeof(T).GetProperty(column)!;

        return _query.ToList().Sum(e => Convert.ToDouble(property.GetValue(e) ?? 0, System.Globalization.CultureInfo.InvariantCulture));
    }
}
